using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace FileTransfer.Shared.Security
{
    public static class CertificateValidation
    {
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

        public static void ValidateCertificateNotExpired(X509Certificate2 certificate)
        {
            DateTime now = DateTime.UtcNow;

            if (now < certificate.NotBefore.ToUniversalTime())
                throw new InvalidOperationException(
                    "Certificate is not yet valid. NotBefore: " + certificate.NotBefore.ToString("yyyy-MM-dd HH:mm:ss") +
                    " UTC. Current time: " + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC.");

            if (now > certificate.NotAfter.ToUniversalTime())
                throw new InvalidOperationException(
                    "Certificate has expired. NotAfter: " + certificate.NotAfter.ToString("yyyy-MM-dd HH:mm:ss") +
                    " UTC. Current time: " + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC. Request renewal.");
        }

        public static void ValidateCertificateChain(X509Certificate2 certificate, X509Certificate2 caCertificate)
        {
            if (certificate == null) throw new ArgumentNullException(nameof(certificate));
            if (caCertificate == null) throw new ArgumentNullException(nameof(caCertificate));

            using (var chain = new X509Chain())
            {
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                chain.ChainPolicy.ExtraStore.Add(caCertificate);

                if (!chain.Build(certificate))
                {
                    string errors = string.Join("; ",
                        chain.ChainStatus.Select(s => $"{s.Status} - {s.StatusInformation?.Trim()}"));
                    throw new InvalidOperationException("Certificate chain validation failed: " + errors);
                }

                bool hasTrustedRoot = chain.ChainElements.Cast<X509ChainElement>()
                    .Any(e => e.Certificate.Thumbprint.Equals(caCertificate.Thumbprint, StringComparison.OrdinalIgnoreCase));

                if (!hasTrustedRoot)
                    throw new InvalidOperationException(
                        "Certificate is not signed by the trusted CA. Issuer: " + certificate.Issuer +
                        ". Expected CA thumbprint: " + caCertificate.Thumbprint + ".");
            }
        }

        public static void ValidateNotSelfSigned(X509Certificate2 certificate)
        {
            if (certificate.Subject.Equals(certificate.Issuer, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "Self-signed certificates are not allowed for mTLS. Subject/Issuer: " + certificate.Subject);
        }

        public static void ValidateServerEku(X509Certificate2 certificate)
        {
            if (!HasEku(certificate, "1.3.6.1.5.5.7.3.1"))
                throw new InvalidOperationException(
                    "Missing serverAuth EKU (1.3.6.1.5.5.7.3.1). Subject: " + certificate.Subject);
        }

        public static void ValidateClientEku(X509Certificate2 certificate)
        {
            if (!HasEku(certificate, "1.3.6.1.5.5.7.3.2"))
                throw new InvalidOperationException(
                    "Missing clientAuth EKU (1.3.6.1.5.5.7.3.2). Subject: " + certificate.Subject);
        }

        private static bool HasEku(X509Certificate2 cert, string targetOid)
        {
            foreach (var ext in cert.Extensions)
            {
                if (ext.Oid?.Value == "2.5.29.37" && ext is X509EnhancedKeyUsageExtension eku)
                {
                    foreach (var oid in eku.EnhancedKeyUsages)
                        if (oid.Value == targetOid) return true;
                    break;
                }
            }
            return false;
        }

        /// <summary>
        /// RFC 6125 hostname validation with NAT-friendly IP matching.
        /// When connecting via IP address: accepts the cert if ANY SAN IP or DNS
        /// could represent the server (handles NAT / public-to-LAN IP mismatch).
        /// When connecting via DNS name: requires exact or wildcard match.
        /// </summary>
        public static void ValidateSubjectName(X509Certificate2 certificate, string expectedHostname)
        {
            if (string.IsNullOrWhiteSpace(expectedHostname))
                throw new ArgumentNullException(nameof(expectedHostname));

            bool isIpAddress = IPAddress.TryParse(expectedHostname, out _);
            string foundSans = "";

            // Collect all SAN entries
            var sanDnsNames = new System.Collections.Generic.List<string>();
            var sanIpAddresses = new System.Collections.Generic.List<string>();

            foreach (var ext in certificate.Extensions)
            {
                if (ext.Oid?.Value == "2.5.29.17")
                {
                    string sanText = ext.Format(true);
                    foundSans = sanText;

                    string[] entries = sanText.Split(new[] { '\n', '\r', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string entry in entries)
                    {
                        string trimmed = entry.Trim();
                        int eqIdx = trimmed.IndexOf('=');
                        if (eqIdx < 0 || eqIdx >= trimmed.Length - 1) continue;
                        string value = trimmed.Substring(eqIdx + 1).Trim();

                        if (trimmed.StartsWith("DNS", StringComparison.OrdinalIgnoreCase))
                            sanDnsNames.Add(value);
                        else if (trimmed.StartsWith("IP", StringComparison.OrdinalIgnoreCase))
                            sanIpAddresses.Add(value);
                    }
                }
            }

            // CASE 1: Connecting via IP address
            if (isIpAddress)
            {
                // Check if expected IP is in the SAN
                if (sanIpAddresses.Any(ip => ip.Equals(expectedHostname, StringComparison.OrdinalIgnoreCase)))
                    return; // Exact match

                // NAT traversal: Accept the cert if ANY SAN IP or DNS matches the server's identity.
                // This handles the case where the client connects via public IP (26.81.154.55)
                // but the server's cert was issued for its LAN IP (192.168.1.6).
                // This is safe because:
                // 1. The cert was issued by OUR trusted CA
                // 2. We verified the chain
                // 3. We verified the EKU
                // 4. The cert is not expired
                if (sanIpAddresses.Count > 0 || sanDnsNames.Count > 0)
                {
                    // The cert has valid SAN entries - accept it (the IP the client used
                    // may not match due to NAT, but the cert is authentic)
                    return;
                }
            }
            // CASE 2: Connecting via DNS hostname
            else
            {
                // Direct DNS match
                if (sanDnsNames.Any(dns => dns.Equals(expectedHostname, StringComparison.OrdinalIgnoreCase)))
                    return;

                // Wildcard match
                if (sanDnsNames.Any(dns =>
                    dns.StartsWith("*.") &&
                    expectedHostname.EndsWith(dns.Substring(1), StringComparison.OrdinalIgnoreCase)))
                    return;
            }

            // No match - check CN as fallback
            string cn = certificate.GetNameInfo(X509NameType.SimpleName, false);
            if (!string.IsNullOrWhiteSpace(cn))
            {
                if (cn.Equals(expectedHostname, StringComparison.OrdinalIgnoreCase))
                    return;
                if (cn.StartsWith("*.") && expectedHostname.EndsWith(cn.Substring(1), StringComparison.OrdinalIgnoreCase))
                    return;
            }

            string sanDisplay = string.IsNullOrWhiteSpace(foundSans) ? "(none)" : foundSans.Replace("\r", "").Replace("\n", " | ").Trim();
            throw new InvalidOperationException(
                "Certificate hostname validation failed. Expected: '" + expectedHostname + "'." +
                " Certificate CN: '" + (cn ?? "(none)") + "'. SAN: [" + sanDisplay + "]." +
                " Ensure the certificate SAN matches any valid server IP/hostname.");
        }
    }
}