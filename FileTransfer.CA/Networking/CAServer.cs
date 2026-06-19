using FileTransfer.CA.Models;
using FileTransfer.CA.Services;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FileTransfer.CA.Networking
{
    /// <summary>
    /// CA Server TCP listener for processing certificate signing requests.
    /// 
    /// Protocol:
    /// - Client connects to CA TCP port
    /// - CA sends CA certificate (DER base64)
    /// - Client sends CertificateSigningRequestDto (JSON)
    /// - CA validates and signs
    /// - CA sends CertificateResponseDto (JSON)
    /// - Connection closes
    /// </summary>
    public class CAServer : IDisposable
    {
        private readonly CertificateAuthorityService _caService;
        private readonly CertificateRepository _repository;
        private readonly ILogService _log;
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private bool _disposed;
        private bool _isRunning;

        public event Action<string> OnLog;

        public bool IsRunning => _isRunning;
        public int Port { get; private set; }

        public CAServer(
            CertificateAuthorityService caService,
            CertificateRepository repository,
            ILogService log = null)
        {
            _caService = caService ?? throw new ArgumentNullException(nameof(caService));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _log = log;
        }

        /// <summary>
        /// Start the CA TCP listener on the specified port.
        /// </summary>
        public async Task StartAsync(int port, CancellationToken ct = default)
        {
            if (_isRunning)
                return;

            Port = port;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            // Ensure CA is initialized
            await _caService.InitializeAsync(_cts.Token);

            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _isRunning = true;

            Log($"CA Server listening on port {port}");

            try
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    TcpClient client = await _listener.AcceptTcpClientAsync();
                    Log($"CA: Connection from {client.Client.RemoteEndPoint}");

                    // Handle each client in a fire-and-forget task
                    _ = HandleClientAsync(client, _cts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                // Normal shutdown
            }
            catch (ObjectDisposedException)
            {
                // Listener stopped
            }
            catch (Exception ex)
            {
                Log($"CA Server error: {ex.Message}");
            }
        }

        /// <summary>
        /// Stop the CA server.
        /// </summary>
        public void Stop()
        {
            if (!_isRunning)
                return;

            _isRunning = false;
            _cts?.Cancel();

            try
            {
                _listener?.Stop();
            }
            catch { }

            Log("CA Server stopped");
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
        {
            string clientEndpoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
            NetworkStream stream = null;

            try
            {
                stream = client.GetStream();
                using (var reader = new StreamReader(stream, Encoding.UTF8, false, 8192, true))
                using (var writer = new StreamWriter(stream, Encoding.UTF8, 8192, true)
                {
                    AutoFlush = true
                })
                {
                    // Step 1: Send CA certificate to client
                    byte[] caCertDer = _caService.GetCaCertificateDer();
                    string caCertBase64 = Convert.ToBase64String(caCertDer);
                    await writer.WriteLineAsync(caCertBase64);
                    await writer.FlushAsync();

                    // Step 2: Read the CSR from client (JSON)
                    string requestJson = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(requestJson))
                    {
                        Log($"CA: Empty request from {clientEndpoint}");
                        return;
                    }

                    // Step 3: Deserialize and sign
                    CertificateSigningRequestDto csr;
                    try
                    {
                        csr = JsonConvert.DeserializeObject<CertificateSigningRequestDto>(requestJson);
                    }
                    catch (JsonException ex)
                    {
                        Log($"CA: Invalid JSON from {clientEndpoint}: {ex.Message}");
                        var errorResponse = CertificateResponseDto.CreateError("Invalid request format");
                        string errorJson = JsonConvert.SerializeObject(errorResponse);
                        await writer.WriteLineAsync(errorJson);
                        await writer.FlushAsync();
                        return;
                    }

                    Log($"CA: Processing request from {csr.CommonName} ({csr.EntityType})");

                    // Step 4: Sign the certificate
                    CertificateResponseDto response = await _caService.SignCertificateAsync(csr, ct);

                    // Step 5: Store in repository
                    if (response.Success)
                    {
                        byte[] certDer = Convert.FromBase64String(response.CertificateBase64);
                        await _repository.StoreAsync(
                            response.RequestId,
                            csr.CommonName,
                            csr.EntityType,
                            response.SerialNumber,
                            certDer,
                            DateTime.Parse(response.NotAfter),
                            ct);

                        // Include CA cert in response as well (already included)
                        response.CaCertificateBase64 = Convert.ToBase64String(caCertDer);
                    }

                    // Step 6: Send response back
                    string responseJson = JsonConvert.SerializeObject(response);
                    await writer.WriteLineAsync(responseJson);
                    await writer.FlushAsync();

                    Log($"CA: Response sent to {clientEndpoint} - Success: {response.Success}");
                }
            }
            catch (Exception ex)
            {
                Log($"CA: Error handling {clientEndpoint}: {ex.Message}");
            }
            finally
            {
                stream?.Close();
                client.Close();
            }
        }

        private void Log(string message)
        {
            _log?.Log(message);
            OnLog?.Invoke(message);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            _cts?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}