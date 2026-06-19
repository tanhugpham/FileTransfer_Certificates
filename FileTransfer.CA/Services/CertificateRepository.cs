using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace FileTransfer.CA.Services
{
    /// <summary>
    /// Repository for storing and managing issued certificates.
    /// Fully compatible with .NET Framework 4.7.2.
    /// </summary>
    public class CertificateRepository : IDisposable
    {
        private readonly string _storagePath;
        private readonly ConcurrentDictionary<string, IssuedCertificateInfo> _certificates;
        private readonly ILogService _log;
        private readonly SemaphoreSlim _saveLock = new SemaphoreSlim(1, 1);
        private readonly string _indexFilePath;
        private bool _disposed;

        public CertificateRepository(string storagePath, ILogService log = null)
        {
            _storagePath = storagePath ?? Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "CA_Storage", "issued");

            _indexFilePath = Path.Combine(_storagePath, "index.json");
            _certificates = new ConcurrentDictionary<string, IssuedCertificateInfo>();
            _log = log;

            Directory.CreateDirectory(_storagePath);
        }

        public async Task StoreAsync(
            string requestId,
            string commonName,
            string entityType,
            string serialNumber,
            byte[] certificateDer,
            DateTime notAfter,
            CancellationToken ct = default)
        {
            var info = new IssuedCertificateInfo
            {
                RequestId = requestId,
                CommonName = commonName,
                EntityType = entityType,
                SerialNumber = serialNumber,
                IssuedAt = DateTime.UtcNow,
                NotAfter = notAfter,
                CertificateFilePath = Path.Combine(_storagePath, $"{serialNumber}.cer")
            };

            // Use Task.Run wrapper for synchronous File.WriteAllBytes to support CancellationToken
            await Task.Run(() => File.WriteAllBytes(info.CertificateFilePath, certificateDer), ct);

            _certificates[requestId ?? serialNumber] = info;

            await SaveIndexAsync(ct);

            _log?.Log($"REPO: Stored certificate for {commonName} ({serialNumber})");
        }

        public IssuedCertificateInfo GetInfo(string requestIdOrSerial)
        {
            if (string.IsNullOrWhiteSpace(requestIdOrSerial))
                return null;

            _certificates.TryGetValue(requestIdOrSerial, out var info);
            return info;
        }

        public X509Certificate2 LoadCertificate(string serialNumber)
        {
            if (_certificates.TryGetValue(serialNumber, out var info))
            {
                if (File.Exists(info.CertificateFilePath))
                {
                    return new X509Certificate2(info.CertificateFilePath);
                }
            }

            string certPath = Path.Combine(_storagePath, $"{serialNumber}.cer");
            if (File.Exists(certPath))
            {
                return new X509Certificate2(certPath);
            }

            return null;
        }

        public List<IssuedCertificateInfo> GetAllCertificates()
        {
            return new List<IssuedCertificateInfo>(_certificates.Values);
        }

        public List<IssuedCertificateInfo> GetExpiringCertificates(TimeSpan within)
        {
            var cutoff = DateTime.UtcNow.Add(within);
            var result = new List<IssuedCertificateInfo>();

            foreach (var info in _certificates.Values)
            {
                if (info.NotAfter <= cutoff && info.NotAfter > DateTime.UtcNow)
                {
                    result.Add(info);
                }
            }

            return result;
        }

        public async Task RemoveAsync(string requestId, CancellationToken ct = default)
        {
            if (_certificates.TryRemove(requestId, out var info))
            {
                try
                {
                    if (File.Exists(info.CertificateFilePath))
                        File.Delete(info.CertificateFilePath);
                }
                catch (Exception ex)
                {
                    _log?.LogError($"REPO: Failed to delete certificate file: {ex.Message}");
                }

                await SaveIndexAsync(ct);
                _log?.Log($"REPO: Removed certificate {requestId}");
            }
        }

        public async Task LoadIndexAsync(CancellationToken ct = default)
        {
            if (File.Exists(_indexFilePath))
            {
                try
                {
                    string json = await Task.Run(() => File.ReadAllText(_indexFilePath), ct);
                    var items = Newtonsoft.Json.JsonConvert.DeserializeObject<
                        List<IssuedCertificateInfo>>(json);

                    if (items != null)
                    {
                        foreach (var item in items)
                        {
                            _certificates[item.RequestId ?? item.SerialNumber] = item;
                        }

                        _log?.Log($"REPO: Loaded {items.Count} certificate records from index");
                    }
                }
                catch (Exception ex)
                {
                    _log?.LogError($"REPO: Failed to load index: {ex.Message}");
                }
            }
        }

        private async Task SaveIndexAsync(CancellationToken ct = default)
        {
            await _saveLock.WaitAsync(ct);
            try
            {
                var items = new List<IssuedCertificateInfo>(_certificates.Values);
                string json = Newtonsoft.Json.JsonConvert.SerializeObject(
                    items, Newtonsoft.Json.Formatting.Indented);

                await Task.Run(() => File.WriteAllText(_indexFilePath, json), ct);
            }
            catch (Exception ex)
            {
                _log?.LogError($"REPO: Failed to save index: {ex.Message}");
            }
            finally
            {
                _saveLock.Release();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _saveLock.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public class IssuedCertificateInfo
    {
        public string RequestId { get; set; }
        public string CommonName { get; set; }
        public string EntityType { get; set; }
        public string SerialNumber { get; set; }
        public DateTime IssuedAt { get; set; }
        public DateTime NotAfter { get; set; }
        public string CertificateFilePath { get; set; }
    }
}