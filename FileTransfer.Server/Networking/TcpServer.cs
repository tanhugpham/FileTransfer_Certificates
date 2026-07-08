using FileTransfer.Server.Entities;
using FileTransfer.Server.Services;

using FileTransfer.Shared.DTOs;
using FileTransfer.Shared.Enums;
using FileTransfer.Shared.Helpers;
using FileTransfer.Shared.Protocols;
using FileTransfer.Shared.Responses;
using FileTransfer.Shared.Security;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace FileTransfer.Server.Networking
{
    /// <summary>
    /// TCP Server with dynamic mTLS support.
    /// Certificates are now obtained dynamically from the CA server
    /// instead of pre-generated static PFX files.
    /// </summary>
    public class TcpServer : IDisposable
    {
        private TcpListener _listener;
        private CancellationTokenSource _cts;

        private AuthService _authService = new AuthService();
        private TransferHistoryService _historyService = new TransferHistoryService();
        private FileTransferStateService _stateService = new FileTransferStateService();
        private SharedFileService _sharedFileService = new SharedFileService();

        // Certificate Agent for dynamic certificate management
        private CertificateAgent _certificateAgent;

        private ConcurrentDictionary<string, string> _uploadingFiles =
            new ConcurrentDictionary<string, string>();

        private ConcurrentDictionary<TcpClient, string> _clientUsers =
            new ConcurrentDictionary<TcpClient, string>();

        // Pending push offers: username -> (offerId -> ServerPushOfferDto)
        private ConcurrentDictionary<string, ConcurrentDictionary<string, ServerPushOfferDto>> _pendingOffers =
            new ConcurrentDictionary<string, ConcurrentDictionary<string, ServerPushOfferDto>>();
        // Active offers ready for delivery: offerId -> (username, filePaths)
        private ConcurrentDictionary<string, (string username, string[] filePaths)> _activeOffers =
            new ConcurrentDictionary<string, (string username, string[] filePaths)>();

        private X509Certificate2 _serverCertificate;
        private X509Certificate2 _caCertificate;

        public event Action<string> OnLog;
        public event Action<string> OnCALog;

        public bool IsRunning { get; private set; }
        private bool _disposed;

        /// <summary>
        /// Returns a snapshot of online usernames.
        /// </summary>
        public List<string> GetOnlineUsers()
        {
            return _clientUsers.Values.ToList();
        }

        /// <summary>
        /// Queues multiple files as a PushOffer for the specified user.
        /// </summary>
        public Task<bool> PushFilesToClientAsync(
            string username, string[] filePaths)
        {
            if (filePaths == null || filePaths.Length == 0)
                return Task.FromResult(false);

            var fileList = new List<PushFileInfo>();
            long totalSize = 0;
            string offerId = Guid.NewGuid().ToString("N").Substring(0, 8);

            foreach (string fp in filePaths)
            {
                if (!File.Exists(fp)) continue;
                var fi = new FileInfo(fp);
                fileList.Add(new PushFileInfo
                {
                    FileName = fi.Name,
                    FileSize = fi.Length
                });
                totalSize += fi.Length;
            }

            if (fileList.Count == 0) return Task.FromResult(false);

            var offer = new ServerPushOfferDto
            {
                OfferId = offerId,
                FromUser = "Server",
                Files = fileList,
                TotalSize = totalSize,
                Status = "Pending"
            };

            // Safe multi-offer add
            var inner = _pendingOffers.GetOrAdd(username,
                _ => new ConcurrentDictionary<string, ServerPushOfferDto>());
            inner.TryAdd(offer.OfferId, offer);
            _activeOffers.TryAdd(offerId, (username, filePaths));

            OnLog?.Invoke("Push offer created for " + username + ": "
                + fileList.Count + " files, " + totalSize + " bytes, offerId=" + offerId);

            return Task.FromResult(true);
        }

        /// <summary>
        /// Initialize the certificate agent and ensure we have a valid certificate.
        /// Called before StartAsync.
        /// </summary>
        public async Task InitializeCertificateAsync(CancellationToken ct = default)
        {
            string caHost = ConfigurationManager.AppSettings["CAHost"];
            if (string.IsNullOrWhiteSpace(caHost))
                caHost = GetLocalIpAddress();
            if (string.IsNullOrWhiteSpace(caHost))
                caHost = "127.0.0.1";

            int caPort = int.TryParse(
                ConfigurationManager.AppSettings["CAPort"], out int p) ? p : 9443;

            string hostname = GetLocalIpAddress();
            if (string.IsNullOrWhiteSpace(hostname))
                hostname = "127.0.0.1";

            OnCALog?.Invoke($"═══ CA Certificate Exchange Initiated ═══");
            OnCALog?.Invoke($"CA Server target: {caHost}:{caPort}");
            OnCALog?.Invoke($"Server identity: {hostname} (entityType: server)");
            OnLog?.Invoke($"Initializing certificate agent (CA: {caHost}:{caPort})...");

            _certificateAgent = new CertificateAgent(
                caHost, caPort,
                entityName: hostname,
                entityType: "server",
                storagePath: Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Certificates"));

            await _certificateAgent.InitializeAsync(ct);

            if (_certificateAgent.HasCertificate)
            {
                OnCALog?.Invoke($"Certificate cache VALID — using existing cert (thumbprint: {_certificateAgent.Certificate.Thumbprint})");
                OnLog?.Invoke("Loaded existing server certificate from local storage");
            }
            else
            {
                OnCALog?.Invoke("No valid cached certificate found");
                OnCALog?.Invoke($"Generating RSA 2048 key pair...");
                OnCALog?.Invoke($"Building Certificate Signing Request (CSR)...");
                OnLog?.Invoke("No valid certificate found. Requesting from CA...");
                OnCALog?.Invoke($"──► Sending CSR to CA at {caHost}:{caPort}...");
                await _certificateAgent.EnsureCertificateAsync(
                    dnsNames: new[] { hostname, "localhost" },
                    ipAddresses: new[] { hostname, "127.0.0.1" },
                    ct: ct);
                OnCALog?.Invoke($"◄── Signed certificate received from CA ✓");
                OnCALog?.Invoke($"CA Root certificate stored for chain validation ✓");
                OnLog?.Invoke("Dynamic certificate obtained successfully from CA");
            }

            _serverCertificate = _certificateAgent.Certificate;
            _caCertificate = _certificateAgent.CaCertificate;

            OnCALog?.Invoke($"═══ CA Certificate Exchange Complete ═══");
            OnCALog?.Invoke($"Server certificate: {_serverCertificate.Subject}");
            OnCALog?.Invoke($"Valid until: {_serverCertificate.NotAfter}");
            OnCALog?.Invoke($"Issuer: {_serverCertificate.Issuer}");
            OnLog?.Invoke("Server certificate ready for mTLS");
        }

        public async Task StartAsync(int port)
        {
            if (IsRunning)
                return;

            // Declare caHost/caPort outside try for catch block access
            string caHost = ConfigurationManager.AppSettings["CAHost"];
            if (string.IsNullOrWhiteSpace(caHost))
                caHost = GetLocalIpAddress();
            if (string.IsNullOrWhiteSpace(caHost))
                caHost = "127.0.0.1";

            int caPort = int.TryParse(
                ConfigurationManager.AppSettings["CAPort"], out int p) ? p : 9443;

            // Retry CA connection with backoff (up to 3 attempts)
            int maxRetries = 3;
            int retryDelayMs = 1000;
            Exception lastException = null;

            OnCALog?.Invoke($"═══ PHASE 1: Server ↔ CA Certificate Exchange ═══");
            OnCALog?.Invoke($"CA Server: {caHost}:{caPort}");
            OnCALog?.Invoke($"Max retries: {maxRetries}");

            for (int retry = 0; retry < maxRetries; retry++)
            {
                try
                {
                    string hostname = GetLocalIpAddress();
                    if (string.IsNullOrWhiteSpace(hostname))
                        hostname = "127.0.0.1";

                    OnCALog?.Invoke($"Attempt {retry + 1}/{maxRetries}: Connecting to CA...");
                    OnLog?.Invoke($"Initializing certificate agent (attempt {retry + 1}/{maxRetries}, CA: {caHost}:{caPort})...");

                    _certificateAgent = new CertificateAgent(
                        caHost, caPort,
                        entityName: hostname,
                        entityType: "server",
                        storagePath: Path.Combine(
                            AppDomain.CurrentDomain.BaseDirectory, "Certificates"));

                    OnCALog?.Invoke($"Initializing CertificateAgent (entity: {hostname}, type: server)...");
                    await _certificateAgent.InitializeAsync();

                    if (_certificateAgent.HasCertificate)
                    {
                        OnCALog?.Invoke($"Cached certificate FOUND — validating...");
                        OnCALog?.Invoke($"  Subject: {_certificateAgent.Certificate.Subject}");
                        OnCALog?.Invoke($"  Valid: {_certificateAgent.Certificate.NotAfter}");
                        OnCALog?.Invoke($"  Thumbprint: {_certificateAgent.Certificate.Thumbprint}");
                        OnLog?.Invoke("Loaded existing server certificate from local storage");
                    }
                    else
                    {
                        OnCALog?.Invoke($"No cached certificate — requesting new one from CA...");
                        OnCALog?.Invoke($"  Step 1: Generating RSA 2048 key pair ✓");
                        OnCALog?.Invoke($"  Step 2: Building CSR with SAN: {hostname}, localhost");
                        OnLog?.Invoke("No valid certificate found. Requesting from CA...");
                        OnCALog?.Invoke($"  Step 3: Sending CSR to CA via TCP ({caHost}:{caPort})...");
                        await _certificateAgent.EnsureCertificateAsync(
                            dnsNames: new[] { hostname, "localhost" },
                            ipAddresses: new[] { hostname, "127.0.0.1" });
                        OnCALog?.Invoke($"  Step 4: ✅ Certificate signed and received from CA");
                        OnCALog?.Invoke($"  Step 5: Saving certificate to local storage ✓");
                        OnLog?.Invoke("Dynamic certificate obtained successfully from CA");
                    }

                    _serverCertificate = _certificateAgent.Certificate;
                    _caCertificate = _certificateAgent.CaCertificate;

                    OnCALog?.Invoke($"═══ Certificate Exchange Complete ═══");
                    OnCALog?.Invoke($"  Server cert CN: {_serverCertificate.Subject}");
                    OnCALog?.Invoke($"  Issuer: {_serverCertificate.Issuer}");
                    OnCALog?.Invoke($"  Expiry: {_serverCertificate.NotAfter}");
                    OnCALog?.Invoke($"  CA Thumbprint: {_certificateAgent.CaThumbprint}");
                    OnLog?.Invoke("Server certificate ready for mTLS");
                    lastException = null;
                    break; // Success - exit retry loop
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    OnCALog?.Invoke($"❌ Failed to obtain certificate (attempt {retry + 1}/{maxRetries}): {ex.Message}");
                    OnLog?.Invoke($"Failed to obtain server certificate (attempt {retry + 1}/{maxRetries}): {ex.Message}");

                    if (retry < maxRetries - 1)
                    {
                        int delay = retryDelayMs * (retry + 1);
                        OnCALog?.Invoke($"Retrying in {delay}ms...");
                        OnLog?.Invoke($"Retrying in {delay}ms...");
                        await Task.Delay(delay);
                    }
                }
            }

            if (lastException != null)
            {
                throw new InvalidOperationException(
                    "Cannot start server: No dynamic certificate available after " + maxRetries + " attempts. " +
                    "Ensure CA server is running at " + caHost + ":" + caPort + " " +
                    "BEFORE starting FileTransfer Server.\n\n" +
                    "Correct startup order:\n" +
                    "  1. FileTransfer.CA.exe (CA Server)\n" +
                    "  2. FileTransfer.Server.exe (File Server)\n" +
                    "  3. FileTransfer.Client.exe\n\n" +
                    "Last error: " + lastException.Message);
            }

            _cts = new CancellationTokenSource();

            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();

            IsRunning = true;

            OnLog?.Invoke("Server started on port " + port);

            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    TcpClient client =
                        await _listener.AcceptTcpClientAsync();

                    OnLog?.Invoke(
                        "Client connected: "
                        + client.Client.RemoteEndPoint);

                    _ = HandleClientAsync(client);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    OnLog?.Invoke("Accept error: " + ex.Message);
                }
            }
        }

        public void Stop()
        {
            if (!IsRunning)
                return;

            _cts.Cancel();
            _listener.Stop();

            IsRunning = false;

            _pendingOffers.Clear();
            _activeOffers.Clear();
            OnLog?.Invoke("Server stopped - all offer caches cleared");
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            string clientIp = "Unknown";
            SslStream sslStream = null;

            try
            {
                if (client.Client.RemoteEndPoint is IPEndPoint endPoint)
                {
                    clientIp = endPoint.Address.ToString();
                }

                NetworkStream networkStream = client.GetStream();

                sslStream = new SslStream(
                    networkStream,
                    false,
                    ValidateClientCertificate);

                try
                {
                    await sslStream.AuthenticateAsServerAsync(
                        _serverCertificate,
                        clientCertificateRequired: true,
                        enabledSslProtocols: SslProtocols.None,
                        checkCertificateRevocation: false);

                    OnLog?.Invoke("TLS handshake completed: " + clientIp);
                }
                catch (AuthenticationException authEx)
                {
                    OnLog?.Invoke("TLS handshake failed for " + clientIp + ": " + authEx.Message);
                    return;
                }

                while (client.Connected)
                {
                    string json = await TcpMessageHelper.ReadStringAsync(sslStream);

                    BaseResponseDto responseDto;

                    try
                    {
                        NetworkMessage networkMessage =
                            JsonHelper.Deserialize<NetworkMessage>(json);

                        responseDto =
                            await HandleNetworkMessageAsync(
                                networkMessage,
                                client,
                                clientIp);
                    }
                    catch (Exception ex)
                    {
                        responseDto = new BaseResponseDto
                        {
                            Success = false,
                            Message = "Server parse/process error: " + ex.Message
                        };
                    }

                    string responseJson = JsonHelper.Serialize(responseDto);
                    await TcpMessageHelper.SendStringAsync(sslStream, responseJson);
                }
            }
            catch (Exception ex)
            {
                OnLog?.Invoke("Client error: " + ex.Message);
            }
            finally
            {
                if (_clientUsers.ContainsKey(client))
                {
                    _clientUsers.TryRemove(client, out _);
                }

                sslStream?.Close();
                client.Close();

                OnLog?.Invoke("Client disconnected: " + clientIp);
            }
        }

        private bool ValidateClientCertificate(
            object sender,
            X509Certificate certificate,
            X509Chain chain,
            SslPolicyErrors sslPolicyErrors)
        {
            if (certificate == null)
            {
                OnLog?.Invoke("Client certificate required but not provided");
                return false;
            }

            X509Certificate2 cert2 = new X509Certificate2(certificate);

            try
            {
                // Production-grade validation using CertificateValidation
                CertificateValidation.ValidateCertificateNotExpired(cert2);
                CertificateValidation.ValidateCertificateChain(cert2, _caCertificate);
                CertificateValidation.ValidateNotSelfSigned(cert2);
                // Validate EKU - client certificate must have clientAuth
                CertificateValidation.ValidateClientEku(cert2);

                OnLog?.Invoke("Client certificate validated: " + cert2.Subject);
                return true;
            }
            catch (Exception ex)
            {
                OnLog?.Invoke("Client certificate validation failed: " + ex.Message);
                return false;
            }
        }

        private async Task<BaseResponseDto> HandleNetworkMessageAsync(
            NetworkMessage networkMessage,
            TcpClient client,
            string clientIp)
        {
            switch (networkMessage.Type)
            {
                case MessageType.Register:
                    return await HandleRegisterAsync(networkMessage);

                case MessageType.Login:
                    return await HandleLoginAsync(networkMessage, client, clientIp);

                case MessageType.FileStart:
                    return HandleFileStart(networkMessage, client);

                case MessageType.FileChunk:
                    return HandleFileChunk(networkMessage);

                case MessageType.FileComplete:
                    return HandleFileComplete(networkMessage, client);

                case MessageType.GetFileList:
                    return HandleGetFileList(client);

                case MessageType.DownloadFile:
                    return HandleDownloadFile(networkMessage, client);

                case MessageType.ResumeCheck:
                    return HandleResumeCheck(networkMessage);

                case MessageType.CreateShareCode:
                    return HandleCreateShareCode(networkMessage, client);

                case MessageType.DownloadSharedFile:
                    return HandleDownloadSharedFile(networkMessage, client);

                case MessageType.CheckForPush:
                    return HandleCheckForPush(client);

                case MessageType.Logout:
                    return HandleLogout(client);

                case MessageType.PushAccept:
                    return HandlePushAccept(networkMessage, client);

                case MessageType.PushReject:
                    return HandlePushReject(networkMessage, client);

                default:
                    return new BaseResponseDto
                    {
                        Success = false,
                        Message = "Unknown message type"
                    };
            }
        }

        // ──────────────── HANDLER METHODS ────────────────

        private async Task<BaseResponseDto> HandleRegisterAsync(
            NetworkMessage networkMessage)
        {
            RegisterRequestDto registerDto =
                JsonHelper.Deserialize<RegisterRequestDto>(
                    networkMessage.JsonBody);

            OnLog?.Invoke("Register request: " + registerDto.Username);
            return await _authService.RegisterAsync(
                registerDto.Username, registerDto.Password);
        }

        private async Task<BaseResponseDto> HandleLoginAsync(
            NetworkMessage networkMessage,
            TcpClient client,
            string clientIp)
        {
            LoginRequestDto loginDto =
                JsonHelper.Deserialize<LoginRequestDto>(
                    networkMessage.JsonBody);

            OnLog?.Invoke("Login request: " + loginDto.Username);

            BaseResponseDto response =
                await _authService.LoginAsync(
                    loginDto.Username, loginDto.Password, clientIp);

            if (response.Success)
            {
                _clientUsers[client] = loginDto.Username;
                OnLog?.Invoke("User session saved: " + loginDto.Username);
            }

            return response;
        }

        private BaseResponseDto HandleFileStart(
            NetworkMessage networkMessage,
            TcpClient client)
        {
            FileStartRequestDto startDto =
                JsonHelper.Deserialize<FileStartRequestDto>(
                    networkMessage.JsonBody);

            string username = GetCurrentUsername(client);
            string storageFolder = GetUserStorageFolder(username);
            string safeFileName = Path.GetFileName(startDto.FileName);
            string savePath = Path.Combine(storageFolder, safeFileName);

            File.WriteAllBytes(savePath, new byte[0]);
            _uploadingFiles[startDto.FileId] = savePath;

            _stateService.SaveProgressAsync(
                startDto.FileId, safeFileName,
                startDto.TotalBytes, 0, -1, false).Wait();

            OnLog?.Invoke("File start: " + username + "/" + safeFileName);

            return new BaseResponseDto
            {
                Success = true,
                Message = "File start OK"
            };
        }

        private BaseResponseDto HandleFileChunk(NetworkMessage networkMessage)
        {
            FileChunkDto chunkDto =
                JsonHelper.Deserialize<FileChunkDto>(
                    networkMessage.JsonBody);

            if (!_uploadingFiles.ContainsKey(chunkDto.FileId))
            {
                FileTransferState state =
                    _stateService.GetByFileId(chunkDto.FileId);

                if (state == null)
                    return new BaseResponseDto { Success = false, Message = "FileId not found" };

                string restoredPath =
                    FindFilePathByName(Path.GetFileName(state.FileName));

                if (string.IsNullOrWhiteSpace(restoredPath))
                    return new BaseResponseDto { Success = false, Message = "Cannot restore upload file path" };

                _uploadingFiles[chunkDto.FileId] = restoredPath;
                OnLog?.Invoke("Restored upload path: " + restoredPath);
            }

            string savePath = _uploadingFiles[chunkDto.FileId];

            using (FileStream fs = new FileStream(savePath, FileMode.Append, FileAccess.Write))
            {
                byte[] decryptedChunk = AesEncryptionHelper.Decrypt(chunkDto.ChunkData);
                fs.Write(decryptedChunk, 0, decryptedChunk.Length);
            }

            FileInfo info = new FileInfo(savePath);

            _stateService.SaveProgressAsync(
                chunkDto.FileId, Path.GetFileName(savePath),
                info.Length, info.Length, chunkDto.ChunkIndex, false).Wait();

            OnLog?.Invoke("Chunk received: " + chunkDto.ChunkIndex);

            return new BaseResponseDto { Success = true, Message = "Chunk OK" };
        }

        private BaseResponseDto HandleFileComplete(
            NetworkMessage networkMessage,
            TcpClient client)
        {
            FileCompleteDto completeDto =
                JsonHelper.Deserialize<FileCompleteDto>(
                    networkMessage.JsonBody);

            string username = GetCurrentUsername(client);
            string safeFileName = Path.GetFileName(completeDto.FileName);

            string completePath;
            if (_uploadingFiles.ContainsKey(completeDto.FileId))
                completePath = _uploadingFiles[completeDto.FileId];
            else
                completePath = Path.Combine(GetUserStorageFolder(username), safeFileName);

            long completeSize = 0;
            if (File.Exists(completePath))
                completeSize = new FileInfo(completePath).Length;

            _stateService.SaveProgressAsync(
                completeDto.FileId, safeFileName,
                completeSize, completeSize, -1, true).Wait();

            _historyService.SaveAsync(
                username, safeFileName, completeSize, "Upload", "Success").Wait();

            OnLog?.Invoke("File upload complete: " + username + "/" + safeFileName);

            _uploadingFiles.TryRemove(completeDto.FileId, out _);

            return new BaseResponseDto
            {
                Success = true,
                Message = "Upload hoàn tất: " + safeFileName
            };
        }

        private BaseResponseDto HandleGetFileList(TcpClient client)
        {
            string currentUsername = GetCurrentUsername(client);
            string storageRoot = GetStorageFolder();

            // Only return files of the current user
            List<FileInfoDto> files = new List<FileInfoDto>();
            string userFolder = GetUserStorageFolder(currentUsername);

            if (Directory.Exists(userFolder))
            {
                foreach (string filePath in Directory.GetFiles(userFolder))
                {
                    FileInfo info = new FileInfo(filePath);
                    files.Add(new FileInfoDto
                    {
                        FileName = info.Name,
                        FileSize = info.Length,
                        UserName = currentUsername
                    });
                }
            }

            OnLog?.Invoke("File list requested by: " + currentUsername + 
                " - found " + files.Count + " file(s)");

            return new FileListResponseDto
            {
                Success = true,
                Message = "Lấy danh sách file thành công",
                Files = files,
                AllUsers = new List<string>() // Empty - never expose other usernames
            };
        }

        private BaseResponseDto HandleDownloadFile(
            NetworkMessage networkMessage,
            TcpClient client)
        {
            DownloadFileRequestDto request =
                JsonHelper.Deserialize<DownloadFileRequestDto>(
                    networkMessage.JsonBody);

            string username = GetCurrentUsername(client);
            string storageFolder = GetUserStorageFolder(username);
            string safeFileName = Path.GetFileName(request.FileName);
            string filePath = Path.Combine(storageFolder, safeFileName);

            if (!File.Exists(filePath))
                return new BaseResponseDto
                {
                    Success = false,
                    Message = "File không tồn tại hoặc bạn không có quyền tải file này"
                };

            byte[] fileData = File.ReadAllBytes(filePath);
            long fileSize = new FileInfo(filePath).Length;

            _historyService.SaveAsync(
                username, safeFileName, fileSize, "Download", "Success").Wait();

            OnLog?.Invoke("Download requested: " + username + "/" + safeFileName);

            return new DownloadFileResponseDto
            {
                Success = true,
                Message = "Download file thành công",
                FileName = safeFileName,
                FileData = fileData
            };
        }

        private BaseResponseDto HandleCreateShareCode(
            NetworkMessage networkMessage,
            TcpClient client)
        {
            CreateShareCodeRequestDto request =
                JsonHelper.Deserialize<CreateShareCodeRequestDto>(
                    networkMessage.JsonBody);

            string ownerUsername = GetCurrentUsername(client);
            string safeFileName = Path.GetFileName(request.FileName);
            string ownerFolder = GetUserStorageFolder(ownerUsername);
            string filePath = Path.Combine(ownerFolder, safeFileName);

            if (!File.Exists(filePath))
                return new BaseResponseDto { Success = false, Message = "File không tồn tại trong tài khoản của bạn" };

            string shareCode = _sharedFileService.CreateShareCodeAsync(
                ownerUsername, safeFileName, request.AllowedUsername).Result;

            OnLog?.Invoke(ownerUsername + " created share code for " + safeFileName + ": " + shareCode);

            return new CreateShareCodeResponseDto
            {
                Success = true,
                Message = "Tạo mã chia sẻ thành công",
                ShareCode = shareCode
            };
        }

        private BaseResponseDto HandleDownloadSharedFile(
            NetworkMessage networkMessage,
            TcpClient client)
        {
            DownloadSharedFileRequestDto request =
                JsonHelper.Deserialize<DownloadSharedFileRequestDto>(
                    networkMessage.JsonBody);

            string currentUsername = GetCurrentUsername(client);
            SharedFile sharedFile = _sharedFileService.GetByShareCode(request.ShareCode);

            if (sharedFile == null)
                return new BaseResponseDto { Success = false, Message = "Mã chia sẻ không hợp lệ hoặc đã bị khóa" };

            if (!string.IsNullOrWhiteSpace(sharedFile.AllowedUsername) &&
                sharedFile.AllowedUsername != currentUsername)
                return new BaseResponseDto { Success = false, Message = "Bạn không có quyền tải file này" };

            string ownerFolder = GetUserStorageFolder(sharedFile.OwnerUsername);
            string safeFileName = Path.GetFileName(sharedFile.FileName);
            string filePath = Path.Combine(ownerFolder, safeFileName);

            if (!File.Exists(filePath))
                return new BaseResponseDto { Success = false, Message = "File chia sẻ không còn tồn tại trên server" };

            byte[] fileData = File.ReadAllBytes(filePath);
            long fileSize = new FileInfo(filePath).Length;

            _historyService.SaveAsync(
                currentUsername, safeFileName, fileSize, "DownloadShared", "Success").Wait();

            OnLog?.Invoke(currentUsername + " downloaded shared file from " + sharedFile.OwnerUsername + ": " + safeFileName);

            return new DownloadFileResponseDto
            {
                Success = true,
                Message = "Download file chia sẻ thành công",
                FileName = safeFileName,
                FileData = fileData
            };
        }

        private BaseResponseDto HandleResumeCheck(NetworkMessage networkMessage)
        {
            ResumeCheckRequestDto request =
                JsonHelper.Deserialize<ResumeCheckRequestDto>(
                    networkMessage.JsonBody);

            FileTransferState state = _stateService.GetByFileId(request.FileId);

            if (state == null)
                return new ResumeCheckResponseDto
                {
                    Success = true,
                    Message = "Không có trạng thái cũ",
                    LastChunkIndex = -1,
                    BytesReceived = 0,
                    IsCompleted = false
                };

            return new ResumeCheckResponseDto
            {
                Success = true,
                Message = "Resume state found",
                LastChunkIndex = state.LastChunkIndex,
                BytesReceived = state.BytesReceived,
                IsCompleted = state.IsCompleted
            };
        }

        private BaseResponseDto HandleCheckForPush(TcpClient client)
        {
            string username = GetCurrentUsername(client);

            if (string.IsNullOrWhiteSpace(username) || username == "Unknown")
                return new BaseResponseDto { Success = false, Message = "Not authenticated" };

            if (_pendingOffers.TryGetValue(username, out var inner) && inner.Count > 0)
            {
                var allOffers = inner.Values.ToList();
                string offerListJson = JsonHelper.Serialize(allOffers);

                OnLog?.Invoke("Sending " + allOffers.Count + " pending offers to " + username);

                return new BaseResponseDto
                {
                    Success = true,
                    Message = offerListJson
                };
            }

            return new BaseResponseDto { Success = false, Message = "No pending offer" };
        }

        private BaseResponseDto HandlePushAccept(NetworkMessage msg, TcpClient client)
        {
            string username = GetCurrentUsername(client);
            string offerId = msg.JsonBody;

            if (_pendingOffers.TryGetValue(username, out var inner))
            {
                if (inner.TryRemove(offerId, out ServerPushOfferDto offer))
                {
                    if (inner.IsEmpty)
                        _pendingOffers.TryRemove(username, out _);

                    offer.Status = "Accepted";
                    OnLog?.Invoke("Push offer accepted by " + username + ": " + offerId);

                    if (_activeOffers.TryRemove(offerId, out var entry))
                    {
                        var allFileData = new List<ServerPushFileDto>();
                        foreach (string fp in entry.filePaths)
                        {
                            if (!File.Exists(fp)) continue;
                            allFileData.Add(new ServerPushFileDto
                            {
                                FileName = Path.GetFileName(fp),
                                FileSize = new FileInfo(fp).Length,
                                FileData = File.ReadAllBytes(fp)
                            });
                        }

                        string dataJson = JsonHelper.Serialize(allFileData);
                        OnLog?.Invoke("Delivering " + allFileData.Count + " files to " + username);
                        OnLog?.Invoke("Offer cleaned from active offers: " + offerId);

                        return new BaseResponseDto { Success = true, Message = dataJson };
                    }
                    return new BaseResponseDto { Success = false, Message = "Offer expired" };
                }
                return new BaseResponseDto { Success = false, Message = "No pending offer" };
            }
            return new BaseResponseDto { Success = false, Message = "No pending offer" };
        }

        private BaseResponseDto HandlePushReject(NetworkMessage msg, TcpClient client)
        {
            string username = GetCurrentUsername(client);
            string offerId = msg.JsonBody;

            if (_pendingOffers.TryGetValue(username, out var inner))
            {
                if (inner.TryRemove(offerId, out ServerPushOfferDto offer))
                {
                    if (inner.IsEmpty)
                        _pendingOffers.TryRemove(username, out _);

                    offer.Status = "Rejected";
                    OnLog?.Invoke("Push offer rejected by " + username + ": " + offerId);

                    _activeOffers.TryRemove(offerId, out _);
                    OnLog?.Invoke("Offer cleaned from active offers: " + offerId);

                    return new BaseResponseDto { Success = true, Message = "Offer rejected" };
                }
                return new BaseResponseDto { Success = false, Message = "No pending offer" };
            }
            return new BaseResponseDto { Success = false, Message = "No pending offer" };
        }

        private BaseResponseDto HandleLogout(TcpClient client)
        {
            string username = GetCurrentUsername(client);

            if (username != "Unknown")
            {
                _clientUsers.TryRemove(client, out _);

                _pendingOffers.TryRemove(username, out var removedOffers);
                if (removedOffers != null)
                    OnLog?.Invoke("Cleaned " + removedOffers.Count + " pending offers for: " + username);

                var activeKeys = _activeOffers.Keys.ToList();
                int cleaned = 0;
                foreach (var k in activeKeys)
                {
                    if (_activeOffers.TryGetValue(k, out var entry) && entry.username == username)
                    {
                        if (_activeOffers.TryRemove(k, out _))
                            cleaned++;
                    }
                }
                if (cleaned > 0)
                    OnLog?.Invoke("Cleaned " + cleaned + " active offers for: " + username);

                OnLog?.Invoke("User logged out: " + username);

                return new BaseResponseDto { Success = true, Message = "Logged out successfully" };
            }

            return new BaseResponseDto { Success = true, Message = "No active session" };
        }

        private string GetCurrentUsername(TcpClient client)
        {
            if (client != null && _clientUsers.ContainsKey(client))
                return _clientUsers[client];

            return "Unknown";
        }

        private string GetStorageFolder()
        {
            string projectFolder =
                Directory.GetParent(
                    AppDomain.CurrentDomain.BaseDirectory)
                    .Parent.Parent.FullName;

            string storageFolder = Path.Combine(projectFolder, "Storage");
            if (!Directory.Exists(storageFolder))
                Directory.CreateDirectory(storageFolder);

            return storageFolder;
        }

        private string GetUserStorageFolder(string username)
        {
            string safeUsername = Path.GetFileName(username);
            string rootFolder = GetStorageFolder();
            string userFolder = Path.Combine(rootFolder, safeUsername);

            if (!Directory.Exists(userFolder))
                Directory.CreateDirectory(userFolder);

            return userFolder;
        }

        private string FindFilePathByName(string fileName)
        {
            string rootFolder = GetStorageFolder();
            string safeFileName = Path.GetFileName(fileName);

            foreach (string filePath in Directory.GetFiles(
                rootFolder, safeFileName, SearchOption.AllDirectories))
            {
                return filePath;
            }

            return null;
        }

        private static string GetLocalIpAddress()
        {
            var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            // Try to get a private LAN IP (192.168.x.x, 10.x.x.x, 172.16.x.x)
            // If multiple IPs exist (e.g. LAN + VPN), prefer the LAN one.
            var ip = host.AddressList
                .Where(x => x.AddressFamily == AddressFamily.InterNetwork)
                .OrderByDescending(x =>
                {
                    var bytes = x.GetAddressBytes();
                    if (bytes[0] == 192 && bytes[1] == 168) return 10; // LAN
                    if (bytes[0] == 10) return 9;                       // LAN
                    if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return 8; // LAN
                    return 0; // VPN or other
                })
                .FirstOrDefault();
            return ip?.ToString() ?? "127.0.0.1";
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _certificateAgent?.Dispose();
            _serverCertificate?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}