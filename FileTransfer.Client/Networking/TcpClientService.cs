using FileTransfer.Shared.DTOs;
using FileTransfer.Shared.Enums;
using FileTransfer.Shared.Helpers;
using FileTransfer.Shared.Protocols;
using FileTransfer.Shared.Security;

using System;
using System.Configuration;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace FileTransfer.Client.Networking
{
    /// <summary>
    /// TCP Client with dynamic mTLS certificate support.
    /// Certificates are obtained dynamically from the CA server
    /// instead of pre-generated static PFX files.
    /// 
    /// On first run, the client will automatically request a certificate
    /// from the CA server. On subsequent runs, the cached certificate
    /// is loaded from secure local storage.
    /// </summary>
    public class TcpClientService : IDisposable
    {
        private TcpClient _client;
        private SslStream _sslStream;

        // Certificate Agent for dynamic certificate management
        private CertificateAgent _certificateAgent;

        private string _targetHostname;
        private bool _disposed;
        private bool _certInitialized;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

        public bool IsConnected
        {
            get
            {
                return _client != null && _client.Connected;
            }
        }

        public async Task ConnectAsync(string ip, int port)
        {
            _disposed = false;
            _targetHostname = ip;

            _client = new TcpClient();
            await _client.ConnectAsync(ip, port);

            try
            {
                // Initialize certificate agent if not already done
                if (!_certInitialized)
                {
                    await InitializeCertificateAgentAsync(ip);
                }

                // Ensure we have a valid certificate
                if (!_certificateAgent.HasCertificate)
                {
                    await _certificateAgent.EnsureCertificateAsync(
                        dnsNames: new[] { ip, "localhost" },
                        ipAddresses: new[] { ip, "127.0.0.1" });
                }
            }
            catch (Exception ex)
            {
                Disconnect();
                throw new InvalidOperationException(
                    "Failed to load/obtain client certificate: " + ex.Message);
            }

            NetworkStream networkStream = _client.GetStream();

            _sslStream = new SslStream(
                networkStream,
                false,
                ValidateServerCertificate);

            try
            {
                await _sslStream.AuthenticateAsClientAsync(
                    ip,
                    new X509CertificateCollection {
                        _certificateAgent.Certificate
                    },
                    SslProtocols.None,
                    checkCertificateRevocation: false);
            }
            catch (AuthenticationException authEx)
            {
                Disconnect();
                throw new AuthenticationException(
                    "TLS handshake failed: " + authEx.Message);
            }
            catch (Exception ex)
            {
                Disconnect();
                throw new InvalidOperationException(
                    "TLS connection failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Initialize the CertificateAgent for dynamic certificate management.
        /// </summary>
        private async Task InitializeCertificateAgentAsync(string serverIp)
        {
            // CA always runs on the same machine as the FileTransfer Server.
            // So CA host = Server IP (auto-detected, no config needed).
            // CA port can be overridden via App.config, defaults to 9443.
            string caHost = serverIp;
            int caPort = int.TryParse(
                ConfigurationManager.AppSettings["CAPort"], out int p) ? p : 9443;

            string entityName = Environment.MachineName;
            if (string.IsNullOrWhiteSpace(entityName))
                entityName = "client-" + Guid.NewGuid().ToString("N").Substring(0, 8);

            string certStoragePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "Certificates");

            _certificateAgent = new CertificateAgent(
                caHost, caPort,
                entityName: entityName,
                entityType: "client",
                storagePath: certStoragePath);

            await _certificateAgent.InitializeAsync();
            _certInitialized = true;
        }

        /// <summary>
        /// Sends a JSON message and returns the response JSON.
        /// Thread-safe via SemaphoreSlim.
        /// </summary>
        public async Task<string> SendMessageAsync(string message)
        {
            await _sendLock.WaitAsync();
            try
            {
                if (_disposed || _sslStream == null)
                    throw new InvalidOperationException("Not connected");

                await TcpMessageHelper.SendStringAsync(_sslStream, message);

                string response =
                    await TcpMessageHelper.ReadStringAsync(_sslStream);

                return response;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public void Disconnect()
        {
            _disposed = true;

            if (_sslStream != null)
            {
                try { _sslStream.Close(); } catch { }
                _sslStream = null;
            }

            if (_client != null)
            {
                try { _client.Close(); } catch { }
                _client = null;
            }

            // DO NOT dispose certificate agent here - it may be reused
            // CertificateAgent disposal happens in Dispose()
        }

        /// <summary>
        /// Resets the disposed flag so the connection can be reused
        /// after a re-connect. Call this before ConnectAsync if reusing
        /// the same TcpClientService instance.
        /// </summary>
        public void ResetForReconnect()
        {
            _disposed = false;
        }

        private bool ValidateServerCertificate(
            object sender,
            X509Certificate certificate,
            X509Chain chain,
            SslPolicyErrors sslPolicyErrors)
        {
            if (certificate == null)
            {
                throw new AuthenticationException(
                    "Server certificate not provided");
            }

            X509Certificate2 cert2 = new X509Certificate2(certificate);

            // Use the CA certificate from the certificate agent
            X509Certificate2 caCert = _certificateAgent?.CaCertificate;

            if (caCert == null)
            {
                // Fallback: try loading from the original CA certificate path
                try
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string caCertPath = Path.Combine(
                        baseDir,
                        ConfigurationManager.AppSettings["CACertificatePath"]);

                    if (File.Exists(caCertPath))
                    {
                        caCert = CertificateHelper.LoadCACertificate(caCertPath);
                    }
                }
                catch { }

                if (caCert == null)
                {
                    throw new AuthenticationException(
                        "No CA certificate available for validation. " +
                        "Ensure CA server is running.");
                }
            }

            CertificateValidation.ValidateCertificateNotExpired(cert2);
            CertificateValidation.ValidateCertificateChain(cert2, caCert);
            CertificateValidation.ValidateNotSelfSigned(cert2);
            CertificateValidation.ValidateServerEku(cert2);
            CertificateValidation.ValidateSubjectName(cert2, _targetHostname);

            return true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _sslStream?.Close();
            _sslStream = null;

            _client?.Close();
            _client = null;

            _certificateAgent?.Dispose();
            _sendLock.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}