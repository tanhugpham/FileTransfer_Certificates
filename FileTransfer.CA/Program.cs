using FileTransfer.CA.Networking;
using FileTransfer.CA.Services;
using System;
using System.Configuration;
using System.Threading;
using System.Threading.Tasks;

namespace FileTransfer.CA
{
    class Program
    {
        private static CAServer _caServer;
        private static CertificateAuthorityService _caService;
        private static CertificateRepository _repository;
        private static ILogService _log;

        static async Task Main(string[] args)
        {
            Console.WriteLine("═══════════════════════════════════════════");
            Console.WriteLine("  FileTransfer Dynamic Certificate Authority");
            Console.WriteLine("  Internal PKI - mTLS Certificate Issuance");
            Console.WriteLine("═══════════════════════════════════════════");
            Console.WriteLine();

            // Parse port from args or config
            int port = 9443; // Default CA port
            if (args.Length > 0 && int.TryParse(args[0], out int parsedPort))
            {
                port = parsedPort;
            }
            else
            {
                string configPort = ConfigurationManager.AppSettings["CAPort"];
                if (!string.IsNullOrWhiteSpace(configPort))
                {
                    int.TryParse(configPort, out port);
                }
            }

            string caStoragePath = ConfigurationManager.AppSettings["CAStoragePath"];
            if (string.IsNullOrWhiteSpace(caStoragePath))
            {
                caStoragePath = AppDomain.CurrentDomain.BaseDirectory + @"CA_Storage";
            }

            // Create logging service
            _log = new ConsoleLogService();

            // Initialize CA services
            _caService = new CertificateAuthorityService(caStoragePath, _log);
            _repository = new CertificateRepository(
                System.IO.Path.Combine(caStoragePath, "issued"), _log);

            // Load repository index
            await _repository.LoadIndexAsync();

            // Create and start CA server
            _caServer = new CAServer(_caService, _repository, _log);
            _caServer.OnLog += (msg) => Console.WriteLine($"[CA] {msg}");

            Console.WriteLine($"Starting CA Server on port {port}...");
            Console.WriteLine($"Storage path: {caStoragePath}");
            Console.WriteLine();

            var cts = new CancellationTokenSource();

            // Handle Ctrl+C gracefully
            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                Console.WriteLine("\nShutting down CA Server...");
                cts.Cancel();
            };

            try
            {
                await _caServer.StartAsync(port, cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Normal shutdown
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FATAL: CA Server failed: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }
            finally
            {
                _caServer?.Dispose();
                _caService?.Dispose();
                _repository?.Dispose();
            }

            Console.WriteLine("CA Server stopped. Press any key to exit...");
            Console.ReadKey();
        }
    }

    /// <summary>
    /// Simple console logger for the CA server.
    /// </summary>
    internal class ConsoleLogService : ILogService
    {
        private readonly object _lock = new object();

        public void Log(string message)
        {
            lock (_lock)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
            }
        }

        public void LogError(string message)
        {
            lock (_lock)
            {
                var originalColor = Console.ForegroundColor;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ERROR: {message}");
                Console.ForegroundColor = originalColor;
            }
        }
    }
}