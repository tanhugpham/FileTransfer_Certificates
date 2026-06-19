namespace FileTransfer.CA.Models
{
    /// <summary>
    /// Response from CA server after processing a certificate request.
    /// Contains the signed certificate or error information.
    /// </summary>
    public class CertificateResponseDto
    {
        /// <summary>
        /// Whether the request was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Error message if Success is false
        /// </summary>
        public string ErrorMessage { get; set; }

        /// <summary>
        /// Base64-encoded signed certificate (DER format)
        /// </summary>
        public string CertificateBase64 { get; set; }

        /// <summary>
        /// Base64-encoded CA certificate (DER format)
        /// </summary>
        public string CaCertificateBase64 { get; set; }

        /// <summary>
        /// Certificate serial number (hex string)
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// Certificate expiry date (UTC ISO 8601)
        /// </summary>
        public string NotAfter { get; set; }

        /// <summary>
        /// Request ID for correlation
        /// </summary>
        public string RequestId { get; set; }

        public static CertificateResponseDto CreateSuccess(
            byte[] certificateDer,
            byte[] caCertificateDer,
            string serialNumber,
            string notAfter,
            string requestId)
        {
            return new CertificateResponseDto
            {
                Success = true,
                CertificateBase64 = System.Convert.ToBase64String(certificateDer),
                CaCertificateBase64 = System.Convert.ToBase64String(caCertificateDer),
                SerialNumber = serialNumber,
                NotAfter = notAfter,
                RequestId = requestId
            };
        }

        public static CertificateResponseDto CreateError(string message, string requestId = null)
        {
            return new CertificateResponseDto
            {
                Success = false,
                ErrorMessage = message,
                RequestId = requestId
            };
        }
    }
}