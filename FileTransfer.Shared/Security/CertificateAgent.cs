using Newtonsoft.Json;
using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FileTransfer.Shared.Security
{
    public sealed class CertificateAgent : IDisposable
    {
        private readonly string _caHost;
        private readonly int _caPort;
        private readonly string _entityName;
        private readonly string _entityType;
        private readonly string _storagePath;
        private readonly string _organization;
        private readonly SemaphoreSlim _certLock = new(1, 1);

        private X509Certificate2 _currentCertificate;
        private X509Certificate2 _caCertificate;
        private RSA _rsaKey;
        private bool _initialized;
        private bool _disposed;

        private static readonly int KeySize = 2048;

        public X509Certificate2 Certificate => _currentCertificate;
        public X509Certificate2 CaCertificate => _caCertificate;
        public bool HasCertificate => _currentCertificate != null &&
                                       DateTime.UtcNow < _currentCertificate.NotAfter.ToUniversalTime() &&
                                       _caCertificate != null;
        /// <summary>
        /// Thumbprint of the CA cert used to sign our current certificate.
        /// </summary>
        public string CaThumbprint => _caCertificate?.Thumbprint;

        public CertificateAgent(
            string caHost, int caPort, string entityName, string entityType,
            string organization = "FileTransfer", string storagePath = null)
        {
            _caHost = caHost ?? throw new ArgumentNullException(nameof(caHost));
            _caPort = caPort;
            _entityName = entityName ?? throw new ArgumentNullException(nameof(entityName));
            if (entityType != "server" && entityType != "client")
                throw new ArgumentException("EntityType must be 'server' or 'client'", nameof(entityType));
            _entityType = entityType;
            _organization = organization;
            _storagePath = storagePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Certificates");
            Directory.CreateDirectory(_storagePath);
        }

        public async Task InitializeAsync(CancellationToken ct = default)
        {
            await _certLock.WaitAsync(ct);
            try
            {
                if (_initialized) return;
                _rsaKey = RSA.Create(KeySize);
                _initialized = true;

                // Load cached certs. If they fail chain validation against their own CA,
                // delete them and we'll request fresh ones.
                bool cacheLoaded = await LoadFromLocalStorageAsync(ct);
                if (cacheLoaded && _currentCertificate != null && _caCertificate != null)
                {
                    // Validate the cached cert is validly signed by the cached CA
                    try
                    {
                        using var chain = new X509Chain();
                        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                        chain.ChainPolicy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
                        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                        chain.ChainPolicy.ExtraStore.Add(_caCertificate);

                        if (!chain.Build(_currentCertificate))
                        {
                            System.Diagnostics.Debug.WriteLine(
                                $"CA: Cached cert failed chain validation. Deleting cache.");
                            DeleteLocalStorage();
                            _currentCertificate?.Dispose();
                            _currentCertificate = null;
                            _caCertificate?.Dispose();
                            _caCertificate = null;
                        }
                        else
                        {
                            // Verify the issuer thumbprint matches our cached CA
                            bool hasTrustedRoot = false;
                            foreach (X509ChainElement element in chain.ChainElements)
                            {
                                if (element.Certificate.Thumbprint.Equals(
                                    _caCertificate.Thumbprint, StringComparison.OrdinalIgnoreCase))
                                {
                                    hasTrustedRoot = true;
                                    break;
                                }
                            }
                            if (!hasTrustedRoot)
                            {
                                DeleteLocalStorage();
                                _currentCertificate?.Dispose();
                                _currentCertificate = null;
                                _caCertificate?.Dispose();
                                _caCertificate = null;
                            }
                        }
                    }
                    catch
                    {
                        DeleteLocalStorage();
                        _currentCertificate?.Dispose();
                        _currentCertificate = null;
                        _caCertificate?.Dispose();
                        _caCertificate = null;
                    }
                }
            }
            finally { _certLock.Release(); }
        }

        /// <summary>
        /// Fetch the current CA Root certificate from the running CA server.
        /// Returns null on failure.
        /// </summary>
        private async Task<byte[]> FetchCurrentCaRootDerAsync()
        {
            try
            {
                using var tcp = new TcpClient();
                await tcp.ConnectAsync(_caHost, _caPort);
                using var stream = tcp.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, false, 8192, true);
                string caB64 = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(caB64)) return null;
                return Convert.FromBase64String(caB64);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Check if the cached CA root matches the currently running CA.
        /// </summary>
        private bool IsCachedCaStillValid(byte[] currentCaDer)
        {
            string caPath = GetCaCertPath();
            if (!File.Exists(caPath)) return false;
            try
            {
                byte[] cachedDer = File.ReadAllBytes(caPath);
                if (currentCaDer.Length != cachedDer.Length) return false;
                for (int i = 0; i < currentCaDer.Length; i++)
                    if (currentCaDer[i] != cachedDer[i]) return false;
                return true;
            }
            catch { return false; }
        }

        public async Task EnsureCertificateAsync(
            string[] dnsNames = null, string[] ipAddresses = null, CancellationToken ct = default)
        {
            if (HasCertificate)
            {
                // Verify the cached CA root still matches the currently running CA
                byte[] liveCaDer = await FetchCurrentCaRootDerAsync();
                if (liveCaDer != null && liveCaDer.Length > 0 && IsCachedCaStillValid(liveCaDer))
                    return; // Good → reuse

                // CA root changed → delete cache and re-enroll
                System.Diagnostics.Debug.WriteLine("CA root changed, re-enrolling...");
                DeleteLocalStorage();
                _currentCertificate?.Dispose();
                _currentCertificate = null;
                _caCertificate?.Dispose();
                _caCertificate = null;
            }
            await RequestCertificateFromCAAsync(dnsNames, ipAddresses, ct);
        }

        public async Task RequestCertificateFromCAAsync(
            string[] dnsNames = null, string[] ipAddresses = null, CancellationToken ct = default)
        {
            if (!_initialized) throw new InvalidOperationException("Agent not initialized");
            await _certLock.WaitAsync(ct);
            try
            {
                byte[] pubKeyDer = _rsaKey.ExportSubjectPublicKeyInfo();
                string pubKeyBase64 = Convert.ToBase64String(pubKeyDer);

                var csr = new CertificateRequestDto
                {
                    EntityType = _entityType,
                    CommonName = _entityName,
                    Organization = _organization,
                    XmlPublicKey = pubKeyBase64,
                    RequestId = Guid.NewGuid().ToString("N"),
                    DnsNames = dnsNames != null ? new System.Collections.Generic.List<string>(dnsNames) : null,
                    IpAddresses = ipAddresses != null ? new System.Collections.Generic.List<string>(ipAddresses) : null
                };

                var response = await SendRequestToCAAsync(csr, ct);
                if (!response.Success)
                    throw new InvalidOperationException("CA rejected: " + response.ErrorMessage);

                byte[] certDer = Convert.FromBase64String(response.CertificateBase64);
                byte[] caCertDer = Convert.FromBase64String(response.CaCertificateBase64);
                var signedCert = new X509Certificate2(certDer);

                // Persist the private key via PFX export/import
                using var certWithKey = signedCert.CopyWithPrivateKey(_rsaKey);
                string tempPw = Guid.NewGuid().ToString("N");
                byte[] pfxBytes = certWithKey.Export(X509ContentType.Pkcs12, tempPw);
                _currentCertificate = new X509Certificate2(pfxBytes, tempPw,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);
                Array.Clear(pfxBytes, 0, pfxBytes.Length);

                // CA certificate from the CA response
                _caCertificate?.Dispose();
                _caCertificate = new X509Certificate2(caCertDer);

                // Save to local storage
                await SaveToLocalStorageAsync(_currentCertificate, _caCertificate, ct);
                signedCert.Dispose();
            }
            finally { _certLock.Release(); }
        }

        public bool NeedsRenewal(int daysBeforeExpiry = 30)
        {
            if (!HasCertificate) return true;
            return _currentCertificate.NotAfter.ToUniversalTime().Subtract(DateTime.UtcNow).TotalDays < daysBeforeExpiry;
        }

        public async Task RenewCertificateAsync(CancellationToken ct = default)
        {
            _rsaKey?.Dispose();
            _rsaKey = RSA.Create(KeySize);
            await RequestCertificateFromCAAsync(null, null, ct);
        }

        private async Task<CertificateResponseDto> SendRequestToCAAsync(CertificateRequestDto csr, CancellationToken ct)
        {
            using var tcpClient = new TcpClient();
            await tcpClient.ConnectAsync(_caHost, _caPort);

            using var stream = tcpClient.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, false, 8192, true);
            using var writer = new StreamWriter(stream, Encoding.UTF8, 8192, true) { AutoFlush = true };

            // Step 1: Receive CA certificate from CA server (ALWAYS the LIVE CA cert)
            string caCertBase64 = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(caCertBase64))
                throw new InvalidOperationException("CA did not send a certificate");
            byte[] caCertDer = Convert.FromBase64String(caCertBase64);
            _caCertificate?.Dispose();
            _caCertificate = new X509Certificate2(caCertDer);

            // Step 2: Send CSR
            string csrJson = JsonConvert.SerializeObject(csr);
            await writer.WriteLineAsync(csrJson);
            await writer.FlushAsync();

            // Step 3: Receive signed certificate
            string responseJson = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(responseJson))
                throw new InvalidOperationException("CA did not return a response");
            return JsonConvert.DeserializeObject<CertificateResponseDto>(responseJson);
        }

        private async Task SaveToLocalStorageAsync(X509Certificate2 cert, X509Certificate2 caCert, CancellationToken ct)
        {
            string pfxPassword = GenerateStrongPassword(32);
            byte[] pfxBytes = cert.Export(X509ContentType.Pkcs12, pfxPassword);
            await File.WriteAllBytesAsync(GetPfxPath(), pfxBytes, ct);

            byte[] pwBytes = Encoding.UTF8.GetBytes(pfxPassword);
            byte[] encPw = System.Security.Cryptography.ProtectedData.Protect(
                pwBytes, GetEntropy(), System.Security.Cryptography.DataProtectionScope.CurrentUser);
            await File.WriteAllBytesAsync(GetPasswordPath(), encPw, ct);

            byte[] caDer = caCert.Export(X509ContentType.Cert);
            await File.WriteAllBytesAsync(GetCaCertPath(), caDer, ct);

            Array.Clear(pfxBytes, 0, pfxBytes.Length);
            Array.Clear(pwBytes, 0, pwBytes.Length);
        }

        /// <summary>
        /// Load cached certificates from local storage.
        /// Returns true if cache existed, false otherwise.
        /// </summary>
        private async Task<bool> LoadFromLocalStorageAsync(CancellationToken ct)
        {
            string pfxPath = GetPfxPath();
            string pwPath = GetPasswordPath();
            string caPath = GetCaCertPath();
            if (!File.Exists(pfxPath) || !File.Exists(pwPath) || !File.Exists(caPath))
                return false;

            try
            {
                byte[] encPw = await File.ReadAllBytesAsync(pwPath, ct);
                byte[] pwBytes = System.Security.Cryptography.ProtectedData.Unprotect(
                    encPw, GetEntropy(), System.Security.Cryptography.DataProtectionScope.CurrentUser);
                string pfxPw = Encoding.UTF8.GetString(pwBytes);
                Array.Clear(pwBytes, 0, pwBytes.Length);

                _currentCertificate = new X509Certificate2(pfxPath, pfxPw,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);

                byte[] caDer = await File.ReadAllBytesAsync(caPath, ct);
                _caCertificate = new X509Certificate2(caDer);

                Array.Clear(encPw, 0, encPw.Length);
                return true;
            }
            catch
            {
                DeleteLocalStorage();
                return false;
            }
        }

        private void DeleteLocalStorage()
        {
            TryDelete(GetPfxPath()); TryDelete(GetPasswordPath()); TryDelete(GetCaCertPath());
        }
        private static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }

        private string GetPfxPath() => Path.Combine(_storagePath, $"{_entityType}_{_entityName.Replace(".", "_")}.pfx");
        private string GetPasswordPath() => Path.Combine(_storagePath, $"{_entityType}_{_entityName.Replace(".", "_")}.pwd");
        private string GetCaCertPath() => Path.Combine(_storagePath, "ca.cer");
        private byte[] GetEntropy() => Encoding.UTF8.GetBytes($"FileTransfer_CA_{_entityName}_{_entityType}");

        private static string GenerateStrongPassword(int len)
        {
            const string c = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
            byte[] b = new byte[len];
            RandomNumberGenerator.Fill(b);
            char[] p = new char[len];
            for (int i = 0; i < len; i++) p[i] = c[b[i] % c.Length];
            string r = new(p); Array.Clear(b, 0, b.Length); return r;
        }

        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            _rsaKey?.Dispose(); _currentCertificate?.Dispose(); _caCertificate?.Dispose(); _certLock.Dispose();
        }

        public class CertificateRequestDto
        {
            public string EntityType { get; set; }
            public string CommonName { get; set; }
            public string Organization { get; set; }
            public string XmlPublicKey { get; set; }
            public string RequestId { get; set; }
            public System.Collections.Generic.List<string> DnsNames { get; set; }
            public System.Collections.Generic.List<string> IpAddresses { get; set; }
        }

        public class CertificateResponseDto
        {
            public bool Success { get; set; }
            public string ErrorMessage { get; set; }
            public string CertificateBase64 { get; set; }
            public string CaCertificateBase64 { get; set; }
            public string SerialNumber { get; set; }
            public string NotAfter { get; set; }
            public string RequestId { get; set; }
        }
    }
}