using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using FileTransfer.CA.Models;

namespace FileTransfer.CA.Services
{
    /// <summary>
    /// Core Certificate Authority service using native .NET 8 APIs.
    /// - RSA 4096 Root CA (self-signed, 10-year validity)
    /// - RSA 2048+ leaf certificates (1-year validity)
    /// - SHA256 signing
    /// </summary>
    public sealed class CertificateAuthorityService : IDisposable
    {
        private readonly string _caStoragePath;
        private readonly string _caCertificatePath;
        private readonly string _caPrivateKeyPath;
        private readonly object _caLock = new();
        private readonly ConcurrentDictionary<string, DateTime> _issuedCertificates = new();
        private readonly ILogService _log;

        private X509Certificate2 _caCertificate;
        private RSA _caKey;
        private bool _initialized;
        private bool _disposed;

        private static readonly TimeSpan LeafValidity = TimeSpan.FromDays(365);
        private static readonly TimeSpan CaValidity = TimeSpan.FromDays(3650);

        public CertificateAuthorityService(string caStoragePath = null, ILogService log = null)
        {
            _caStoragePath = caStoragePath ?? Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "CA_Storage");
            _caCertificatePath = Path.Combine(_caStoragePath, "ca_certificate.cer");
            _caPrivateKeyPath = Path.Combine(_caStoragePath, "ca_private_key.pem");
            _log = log;
        }

        public X509Certificate2 CaCertificate => _caCertificate;

        public async Task InitializeAsync(CancellationToken ct = default)
        {
            await Task.Run(() =>
            {
                lock (_caLock)
                {
                    if (_initialized) return;
                    Directory.CreateDirectory(_caStoragePath);
                    if (File.Exists(_caCertificatePath) && File.Exists(_caPrivateKeyPath))
                    {
                        LoadExistingCa();
                        _log?.Log("CA: Loaded existing Root CA");
                    }
                    else
                    {
                        GenerateRootCa();
                        _log?.Log("CA: Generated new Root CA (RSA 4096, 10 years)");
                    }
                    _initialized = true;
                }
            }, ct);
        }

        public async Task<CertificateResponseDto> SignCertificateAsync(
            CertificateSigningRequestDto request, CancellationToken ct = default)
        {
            if (!_initialized) throw new InvalidOperationException("CA not initialized");

            return await Task.Run(() =>
            {
                lock (_caLock)
                {
                    try
                    {
                        request.Validate();

                        if (!string.IsNullOrWhiteSpace(request.RequestId) &&
                            _issuedCertificates.ContainsKey(request.RequestId))
                        {
                            return CertificateResponseDto.CreateError("Duplicate request", request.RequestId);
                        }

                        // Import subject's RSA public key from SubjectPublicKeyInfo DER
                        RSA subjectKey = RSA.Create();
                        try
                        {
                            byte[] pubKeyDer = Convert.FromBase64String(request.XmlPublicKey);
                            subjectKey.ImportSubjectPublicKeyInfo(pubKeyDer, out _);
                        }
                        catch
                        {
                            subjectKey.Dispose();
                            return CertificateResponseDto.CreateError("Invalid public key", request.RequestId);
                        }

                        // Build certificate using native .NET 8 CertificateRequest
                        var subject = new X500DistinguishedName(
                            $"CN={request.CommonName}, O={request.Organization}");

                        var certReq = new CertificateRequest(
                            subject,
                            subjectKey,
                            HashAlgorithmName.SHA256,
                            RSASignaturePadding.Pkcs1);

                        // SAN extension
                        var sanBuilder = new SubjectAlternativeNameBuilder();
                        foreach (var dns in request.DnsNames)
                            sanBuilder.AddDnsName(dns);
                        foreach (var ip in request.IpAddresses)
                            sanBuilder.AddIpAddress(System.Net.IPAddress.Parse(ip));
                        if (request.DnsNames.Count == 0 && request.IpAddresses.Count == 0)
                            sanBuilder.AddDnsName(request.CommonName);
                        certReq.CertificateExtensions.Add(sanBuilder.Build());

                        // EKU
                        var eku = new OidCollection();
                        eku.Add(new Oid(request.EntityType == "server"
                            ? "1.3.6.1.5.5.7.3.1"
                            : "1.3.6.1.5.5.7.3.2"));
                        certReq.CertificateExtensions.Add(
                            new X509EnhancedKeyUsageExtension(eku, critical: true));

                        // Key Usage
                        certReq.CertificateExtensions.Add(
                            new X509KeyUsageExtension(
                                X509KeyUsageFlags.DigitalSignature |
                                X509KeyUsageFlags.KeyEncipherment |
                                X509KeyUsageFlags.NonRepudiation,
                                critical: true));

                        // Basic Constraints (not a CA)
                        certReq.CertificateExtensions.Add(
                            new X509BasicConstraintsExtension(
                                certificateAuthority: false,
                                hasPathLengthConstraint: false,
                                pathLengthConstraint: 0,
                                critical: true));

                        // Sign with CA
                        DateTimeOffset notBefore = DateTimeOffset.UtcNow;
                        DateTimeOffset notAfter = notBefore.Add(LeafValidity);

                        byte[] serialBytes = new byte[8];
                        RandomNumberGenerator.Fill(serialBytes);
                        serialBytes[0] &= 0x7F;

                        using X509Certificate2 signedCert = certReq.Create(
                            _caCertificate, notBefore, notAfter, serialBytes);

                        // Return DER certificate + CA certificate
                        byte[] certDer = signedCert.Export(X509ContentType.Cert);
                        byte[] caDer = _caCertificate.Export(X509ContentType.Cert);

                        string serialHex = Convert.ToHexString(serialBytes);

                        if (!string.IsNullOrWhiteSpace(request.RequestId))
                            _issuedCertificates.TryAdd(request.RequestId, notAfter.UtcDateTime);

                        _log?.Log($"CA: Signed cert for {request.CommonName} ({request.EntityType})");

                        return CertificateResponseDto.CreateSuccess(
                            certDer, caDer, serialHex,
                            notAfter.UtcDateTime.ToString("o"), request.RequestId);
                    }
                    catch (Exception ex)
                    {
                        _log?.Log($"CA: Signing failed: {ex.Message}");
                        return CertificateResponseDto.CreateError($"Signing failed: {ex.Message}", request.RequestId);
                    }
                }
            }, ct);
        }

        public byte[] GetCaCertificateDer()
        {
            if (_caCertificate == null) throw new InvalidOperationException("CA not initialized");
            return _caCertificate.Export(X509ContentType.Cert);
        }

        private void LoadExistingCa()
        {
            _caCertificate = new X509Certificate2(_caCertificatePath);

            // The private key is stored DPAPI-encrypted (binary), not plain text PEM
            byte[] encryptedBytes = File.ReadAllBytes(_caPrivateKeyPath);
            byte[] decryptedBytes = System.Security.Cryptography.ProtectedData.Unprotect(
                encryptedBytes, null, DataProtectionScope.CurrentUser);
            string keyPem = System.Text.Encoding.UTF8.GetString(decryptedBytes);
            Array.Clear(decryptedBytes, 0, decryptedBytes.Length);

            _caKey = RSA.Create();
            _caKey.ImportFromPem(keyPem);

            // Re-create CA cert with private key attached
            var certWithKey = _caCertificate.CopyWithPrivateKey(_caKey);
            _caCertificate.Dispose();
            _caCertificate = certWithKey;
        }

        private void GenerateRootCa()
        {
            _caKey = RSA.Create(4096);

            var subject = new X500DistinguishedName("CN=FileTransfer Root CA, O=FileTransfer, C=VN");

            var certReq = new CertificateRequest(
                subject, _caKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

            certReq.CertificateExtensions.Add(
                new X509BasicConstraintsExtension(true, true, 1, true));

            certReq.CertificateExtensions.Add(
                new X509KeyUsageExtension(
                    X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign | X509KeyUsageFlags.DigitalSignature,
                    critical: true));

            certReq.CertificateExtensions.Add(
                new X509SubjectKeyIdentifierExtension(certReq.PublicKey, false));

            DateTimeOffset notBefore = DateTimeOffset.UtcNow;
            DateTimeOffset notAfter = notBefore.Add(CaValidity);

            _caCertificate = certReq.CreateSelfSigned(notBefore, notAfter);

            // Save
            byte[] certDer = _caCertificate.Export(X509ContentType.Cert);
            File.WriteAllBytes(_caCertificatePath, certDer);

            string keyPem = _caKey.ExportRSAPrivateKeyPem();
            byte[] encrypted = System.Security.Cryptography.ProtectedData.Protect(
                System.Text.Encoding.UTF8.GetBytes(keyPem), null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_caPrivateKeyPath, encrypted);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _caKey?.Dispose();
            _caCertificate?.Dispose();
        }
    }

    public interface ILogService
    {
        void Log(string message);
        void LogError(string message);
    }
}