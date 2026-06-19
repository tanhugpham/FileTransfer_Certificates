using System;
using System.Collections.Generic;

namespace FileTransfer.CA.Models
{
    /// <summary>
    /// Certificate signing request using XML RSA public key format.
    /// Compatible with RSACryptoServiceProvider.ToXmlString/FromXmlString
    /// in .NET Framework 4.7.2.
    /// </summary>
    public class CertificateSigningRequestDto
    {
        /// <summary>
        /// Entity type: "server" or "client"
        /// </summary>
        public string EntityType { get; set; }

        /// <summary>
        /// Common Name (CN) for the certificate
        /// </summary>
        public string CommonName { get; set; }

        /// <summary>
        /// Organization name
        /// </summary>
        public string Organization { get; set; } = "FileTransfer";

        /// <summary>
        /// Subject Alternative Names (DNS names)
        /// </summary>
        public List<string> DnsNames { get; set; } = new List<string>();

        /// <summary>
        /// Subject Alternative Names (IP addresses)
        /// </summary>
        public List<string> IpAddresses { get; set; } = new List<string>();

        /// <summary>
        /// RSA public key in XML format (from RSACryptoServiceProvider.ToXmlString(false)).
        /// Compatible natively with .NET Framework 4.7.2 via FromXmlString().
        /// </summary>
        public string XmlPublicKey { get; set; }

        /// <summary>
        /// Unique identifier for deduplication / idempotency
        /// </summary>
        public string RequestId { get; set; }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(CommonName))
                throw new InvalidOperationException("CommonName is required");

            if (string.IsNullOrWhiteSpace(XmlPublicKey))
                throw new InvalidOperationException("XmlPublicKey is required");

            if (EntityType != "server" && EntityType != "client")
                throw new InvalidOperationException("EntityType must be 'server' or 'client'");
        }
    }
}