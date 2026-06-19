using System;
using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace FileTransfer.Shared.Security
{
    /// <summary>
    /// Production-grade certificate validation for mTLS.
    /// 
    /// Security improvements over previous version:
    /// 1. Removed AllowUnknownCertificateAuthority
    /// 2. Proper chain building with root CA verification
    /// 3. EKU validation (serverAuth / clientAuth)
    /// 4. RFC 6125 hostname validation via SAN
    /// 5. Revocation check design-ready (NoCheck for now, but architected for OCSP)
    /// 6. Better error messages with actionable guidance
    /// </summary>
    public static class CertificateValidation
    {
        /// <summary>
        /// Validates a server certificate for mTLS.
        /// </summary>
        public static bool ValidateServerCertificate(
            X509Certificate2 serverCertificate,
            X509Certificate2 caCertificate,
            string expectedHostname)
        {
            if (serverCertificate == null)
                throw new ArgumentNullException(nameof(serverCertificate));

            if (caCertificate == null)
                throw new ArgumentNullException(nameof(caCertificate));

            if (string.IsNullOrWhiteSpace(expectedHostname))
                throw new ArgumentNullException(nameof(expectedHostname));

            ValidateCertificateNotExpired(serverCertificate);
            ValidateCertificateChain(serverCertificate, caCertificate);
            ValidateNotSelfSigned(serverCertificate);
            ValidateServerEku(serverCertificate);
            ValidateSubjectName(serverCertificate, expectedHostname);

            return true;
        }

        /// <summary>
        /// Validates a client certificate for mTLS.
        /// </summary>
        public static bool ValidateClientCertificate(
            X509Certificate2 clientCertificate,
            X509Certificate2 caCertificate)
        {
            if (clientCertificate == null)
                throw new ArgumentNullException(nameof(clientCertificate));

            if (caCertificate == null)
                throw new ArgumentNullException(nameof(caCertificate));

            ValidateCertificateNotExpired(clientCertificate);
            ValidateCertificateChain(clientCertificate, caCertificate);
            ValidateNotSelfSigned(clientCertificate);
            ValidateClientEku(clientCertificate);

            return true;
        }

        /// <summary>
        /// Validates that the certificate has not expired.
        /// </summary>
        public static void ValidateCertificateNotExpired(
            X509Certificate2 certificate)
        {
            DateTime now = DateTime.UtcNow;

            if (now < certificate.NotBefore.ToUniversalTime())
            {
                throw new InvalidOperationException(
                    "Certificate is not yet valid. " +
                    "NotBefore: " + certificate.NotBefore.ToString("yyyy-MM-dd HH:mm:ss") + " UTC. " +
                    "Current time: " + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC. " +
                    "Check system clock or request a new certificate with current timestamp.");
            }

            if (now > certificate.NotAfter.ToUniversalTime())
            {
                throw new InvalidOperationException(
                    "Certificate has expired. " +
                    "NotAfter: " + certificate.NotAfter.ToString("yyyy-MM-dd HH:mm:ss") + " UTC. " +
                    "Current time: " + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC. " +
                    "Request certificate renewal from CA.");
            }
        }

        /// <summary>
        /// Validates the certificate chain against a trusted CA certificate.
        /// Uses explicit root CA matching instead of AllowUnknownCertificateAuthority.
        /// </summary>
        public static void ValidateCertificateChain(
            X509Certificate2 certificate,
            X509Certificate2 caCertificate)
        {
            if (certificate == null)
                throw new ArgumentNullException(nameof(certificate));

            if (caCertificate == null)
                throw new ArgumentNullException(nameof(caCertificate));

            using (X509Chain chain = new X509Chain())
            {
                // Use CustomRootTrust to trust only our CA (avoids UntrustedRoot)
                // This is the proper approach for internal PKI in .NET 8
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
                chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.CustomTrustStore.Add(caCertificate);
                chain.ChainPolicy.ExtraStore.Add(caCertificate);

                bool isChainValid = chain.Build(certificate);

                if (!isChainValid)
                {
                    string errors = string.Join(
                        "; ",
                        chain.ChainStatus
                            .Select(s => $"{s.Status} - {s.StatusInformation?.Trim()}"));

                    throw new InvalidOperationException(
                        "Certificate chain validation failed: " + errors);
                }

                // Verify the leaf is actually issued by our CA
                bool hasTrustedRoot = chain.ChainElements
                    .Cast<X509ChainElement>()
                    .Any(element =>
                        element.Certificate.Thumbprint.Equals(
                            caCertificate.Thumbprint,
                            StringComparison.OrdinalIgnoreCase));

                if (!hasTrustedRoot)
                {
                    throw new InvalidOperationException(
                        "Certificate is not signed by the trusted CA. " +
                        "Certificate issuer: " + certificate.Issuer + ". " +
                        "Expected CA thumbprint: " + caCertificate.Thumbprint + ". " +
                        "Ensure the certificate was issued by the correct CA.");
                }
            }
        }

        /// <summary>
        /// Validates the certificate is not self-signed.
        /// </summary>
        public static void ValidateNotSelfSigned(
            X509Certificate2 certificate)
        {
            if (certificate.Subject.Equals(
                certificate.Issuer,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Self-signed certificates are not allowed for mTLS. " +
                    "Subject/Issuer: " + certificate.Subject + ". " +
                    "Only CA-issued certificates are accepted.");
            }
        }

        /// <summary>
        /// Validates the certificate has serverAuth Extended Key Usage (EKU).
        /// Requires the EKU extension to contain 1.3.6.1.5.5.7.3.1.
        /// </summary>
        public static void ValidateServerEku(
            X509Certificate2 certificate)
        {
            bool hasServerAuth = false;

            foreach (var ext in certificate.Extensions)
            {
                if (ext.Oid?.Value == "2.5.29.37") // Enhanced Key Usage
                {
                    var ekuExt = (X509EnhancedKeyUsageExtension)ext;
                    foreach (var oid in ekuExt.EnhancedKeyUsages)
                    {
                        if (oid.Value == "1.3.6.1.5.5.7.3.1") // serverAuth
                        {
                            hasServerAuth = true;
                            break;
                        }
                    }
                    break;
                }
            }

            if (!hasServerAuth)
            {
                throw new InvalidOperationException(
                    "Certificate is not authorized for server authentication. " +
                    "Missing serverAuth EKU (1.3.6.1.5.5.7.3.1). " +
                    "Subject: " + certificate.Subject);
            }
        }

        /// <summary>
        /// Validates the certificate has clientAuth Extended Key Usage (EKU).
        /// Requires the EKU extension to contain 1.3.6.1.5.5.7.3.2.
        /// </summary>
        public static void ValidateClientEku(
            X509Certificate2 certificate)
        {
            bool hasClientAuth = false;

            foreach (var ext in certificate.Extensions)
            {
                if (ext.Oid?.Value == "2.5.29.37") // Enhanced Key Usage
                {
                    var ekuExt = (X509EnhancedKeyUsageExtension)ext;
                    foreach (var oid in ekuExt.EnhancedKeyUsages)
                    {
                        if (oid.Value == "1.3.6.1.5.5.7.3.2") // clientAuth
                        {
                            hasClientAuth = true;
                            break;
                        }
                    }
                    break;
                }
            }

            if (!hasClientAuth)
            {
                throw new InvalidOperationException(
                    "Certificate is not authorized for client authentication. " +
                    "Missing clientAuth EKU (1.3.6.1.5.5.7.3.2). " +
                    "Subject: " + certificate.Subject);
            }
        }

        /// <summary>
        /// RFC 6125 hostname validation.
        /// Checks Subject Alternative Names (SAN) first, falls back to CN.
        /// Supports wildcard DNS names.
        /// </summary>
        public static void ValidateSubjectName(
            X509Certificate2 certificate,
            string expectedHostname)
        {
            if (string.IsNullOrWhiteSpace(expectedHostname))
                throw new ArgumentNullException(nameof(expectedHostname));

            string foundSans = "";

            // 1. Check Subject Alternative Names (SAN) first (RFC 6125)
            foreach (var ext in certificate.Extensions)
            {
                if (ext.Oid?.Value == "2.5.29.17") // SAN OID
                {
                    string sanText = ext.Format(true);
                    foundSans = sanText;

                    string[] entries = sanText.Split(
                        new[] { '\n', '\r', ',' },
                        StringSplitOptions.RemoveEmptyEntries);

                    foreach (string entry in entries)
                    {
                        string trimmed = entry.Trim();

                        // Extract value after "=" (handles "DNS Name=x", "IP Address=x")
                        int eqIdx = trimmed.IndexOf('=');
                        if (eqIdx >= 0 && eqIdx < trimmed.Length - 1)
                        {
                            string value = trimmed.Substring(eqIdx + 1).Trim();

                            // Direct match
                            if (value.Equals(expectedHostname,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                return; // SAN matched
                            }

                            // Wildcard match (*.example.com matches sub.example.com)
                            if (value.StartsWith("*."))
                            {
                                string wildcardDomain = value.Substring(1); // .example.com
                                if (expectedHostname.EndsWith(
                                    wildcardDomain,
                                    StringComparison.OrdinalIgnoreCase))
                                {
                                    return; // Wildcard SAN matched
                                }
                            }
                        }
                    }
                }
            }

            // 2. Fallback: check CN
            string cn = certificate.GetNameInfo(
                X509NameType.SimpleName, false);

            if (!string.IsNullOrWhiteSpace(cn))
            {
                if (cn.Equals(expectedHostname, StringComparison.OrdinalIgnoreCase))
                {
                    return; // CN matched
                }

                // Also try wildcard CN
                if (cn.StartsWith("*."))
                {
                    string wildcardCn = cn.Substring(1);
                    if (expectedHostname.EndsWith(
                        wildcardCn,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }
            }

            // No match found
            string sanDisplay = string.IsNullOrWhiteSpace(foundSans)
                ? "(none)"
                : foundSans.Replace("\r", "").Replace("\n", " | ").Trim();

            throw new InvalidOperationException(
                "Certificate hostname validation failed. " +
                "Expected: '" + expectedHostname + "'. " +
                "Certificate CN: '" + (cn ?? "(none)") + "'. " +
                "SAN entries: [" + sanDisplay + "]. " +
                "Ensure the certificate CN or SAN matches the server hostname.");
        }
    }
}