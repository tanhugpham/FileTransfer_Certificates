using FileTransfer.Client.Networking;

using FileTransfer.Shared.DTOs;
using FileTransfer.Shared.Enums;
using FileTransfer.Shared.Helpers;
using FileTransfer.Shared.Protocols;
using FileTransfer.Shared.Responses;

using Microsoft.Win32;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using FileTransfer.Shared.Security;

namespace FileTransfer.Client
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private TcpClientService _clientService;

        private bool _isDisconnecting = false;

        private string _currentUsername = "";

        private DispatcherTimer _pushPollTimer;
        private List<OfferViewModel> _offerList = new List<OfferViewModel>();

        private List<ServerFileNode> _serverFileNodes = new List<ServerFileNode>();
        private string _serverIp = "";
        private int _serverPort = 0;

        // ── Upload Queue ──
        private List<UploadQueueItem> _uploadQueue = new List<UploadQueueItem>();
        private string _selectedDownloadFileName = null; // from tree view

        // ── Toast auto-dismiss timer ──
        private DispatcherTimer _toastTimer;

        // ── ShareCodeVisible property ──
        private bool _shareCodeVisible = false;
        public bool ShareCodeVisible
        {
            get => _shareCodeVisible;
            set { _shareCodeVisible = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public MainWindow()
        {
            InitializeComponent();

            _clientService = new TcpClientService();

            btnRegister.IsEnabled = false;
            btnLogin.IsEnabled = false;
            btnDisconnect.IsEnabled = false;
            btnRefreshFiles.IsEnabled = false;
            btnDownload.IsEnabled = false;
            btnUploadQueue.IsEnabled = false;

            UpdateConnectionStatus("Disconnected", false);

            LoginPanel.Visibility = Visibility.Visible;
            MainPanel.Visibility = Visibility.Collapsed;
            txtCurrentUser.Text = "User: -";

            // DataContext for binding ShareCodeVisible
            this.DataContext = this;
            ShareCodeVisible = false;

            // Push polling timer
            _pushPollTimer = new DispatcherTimer();
            _pushPollTimer.Interval = TimeSpan.FromSeconds(5);
            _pushPollTimer.Tick += PushPollTimer_Tick;

            // Toast auto-dismiss timer
            _toastTimer = new DispatcherTimer();
            _toastTimer.Interval = TimeSpan.FromSeconds(4);
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                ToastOverlay.Visibility = Visibility.Collapsed;
            };
        }

        private async void PushPollTimer_Tick(object sender, EventArgs e)
        {
            if (!_clientService.IsConnected || _isDisconnecting)
                return;

            try
            {
                string requestJson = JsonHelper.Serialize(
                    new NetworkMessage
                    {
                        Type = MessageType.CheckForPush,
                        JsonBody = "{}"
                    });

                string responseJson =
                    await _clientService.SendMessageAsync(requestJson);

                var response =
                    JsonHelper.Deserialize<BaseResponseDto>(responseJson);

                if (response != null && response.Success)
                {
                    // Try to parse as List<ServerPushOfferDto> (multi-offer)
                    try
                    {
                        var offers = JsonHelper.Deserialize<List<ServerPushOfferDto>>(response.Message);
                        if (offers != null && offers.Count > 0)
                        {
                            int newCount = 0;
                            foreach (var offer in offers)
                            {
                                if (_offerList.Any(o => o.OfferId == offer.OfferId))
                                    continue;

                                var vm = new OfferViewModel
                                {
                                    OfferId = offer.OfferId,
                                    FromUser = offer.FromUser,
                                    FileCount = offer.Files.Count,
                                    SizeDisplay = FormatFileSize(offer.TotalSize),
                                    ReceivedAt = DateTime.Now,
                                    ReceivedAtDisplay = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                    FileNames = offer.Files.Select(f => f.FileName + " (" + FormatFileSize(f.FileSize) + ")").ToList(),
                                    TotalSize = offer.TotalSize,
                                    OriginalOffer = offer
                                };

                                _offerList.Add(vm);
                                newCount++;
                            }

                            if (newCount > 0)
                            {
                                UpdateRequestsButton();
                                AddLog("Received " + newCount + " new offer(s)");
                                ShowToast("New push offer(s) received", "Info");
                            }
                            return;
                        }
                    }
                    catch { }

                    try
                    {
                        var singleOffer = JsonHelper.Deserialize<ServerPushOfferDto>(response.Message);
                        if (singleOffer != null && singleOffer.Files != null && singleOffer.Files.Count > 0)
                        {
                            if (!_offerList.Any(o => o.OfferId == singleOffer.OfferId))
                            {
                                var vm = new OfferViewModel
                                {
                                    OfferId = singleOffer.OfferId,
                                    FromUser = singleOffer.FromUser,
                                    FileCount = singleOffer.Files.Count,
                                    SizeDisplay = FormatFileSize(singleOffer.TotalSize),
                                    ReceivedAt = DateTime.Now,
                                    ReceivedAtDisplay = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                    FileNames = singleOffer.Files.Select(f => f.FileName + " (" + FormatFileSize(f.FileSize) + ")").ToList(),
                                    TotalSize = singleOffer.TotalSize,
                                    OriginalOffer = singleOffer
                                };
                                _offerList.Add(vm);
                                UpdateRequestsButton();
                                AddLog("Push offer received: " + singleOffer.Files.Count + " files");
                                ShowToast("New push offer from " + singleOffer.FromUser, "Info");
                            }
                            return;
                        }
                    }
                    catch { }

                    try
                    {
                        var fileResponse = JsonHelper.Deserialize<DownloadFileResponseDto>(responseJson);
                        if (fileResponse != null && fileResponse.FileData != null)
                        {
                            AddLog("Server pushed file: " + fileResponse.FileName);
                            SaveFileDialog saveDialog = new SaveFileDialog();
                            saveDialog.FileName = fileResponse.FileName;
                            if (saveDialog.ShowDialog() == true)
                            {
                                File.WriteAllBytes(saveDialog.FileName, fileResponse.FileData);
                                AddLog("Saved pushed file: " + saveDialog.FileName);
                                ShowToast("Pushed file saved: " + fileResponse.FileName, "Success");
                            }
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                AddLog("Push poll error: " + ex.Message);
            }
        }

        // ════════════════════════════════════════════════
        //  TOAST NOTIFICATION
        // ════════════════════════════════════════════════
        private void ShowToast(string message, string type = "Info")
        {
            ToastBorder.Tag = type;
            ToastMessage.Text = message;
            ToastOverlay.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void btnToastClose_Click(object sender, RoutedEventArgs e)
        {
            _toastTimer.Stop();
            ToastOverlay.Visibility = Visibility.Collapsed;
        }

        // ════════════════════════════════════════════════
        //  DRAG & DROP
        // ════════════════════════════════════════════════
        private void dropZone_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                dropZone.BorderBrush = System.Windows.Media.Brushes.Gold;
                dropZone.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3A, 0x2C, 0x1A));
                txtDropHint.Text = "📂 Drop files to upload";
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void dropZone_DragLeave(object sender, DragEventArgs e)
        {
            dropZone.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3A, 0x45, 0x60));
            dropZone.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1C, 0x23, 0x33));
            txtDropHint.Text = "Drop files here or click Browse";
            e.Handled = true;
        }

        private void dropZone_Drop(object sender, DragEventArgs e)
        {
            dropZone.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3A, 0x45, 0x60));
            dropZone.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1C, 0x23, 0x33));
            txtDropHint.Text = "Drop files here or click Browse";

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    AddFilesToQueue(files);
                    AddLog("Dropped " + files.Length + " file(s)");
                }
            }
            e.Handled = true;
        }

        // ════════════════════════════════════════════════
        //  UPLOAD QUEUE
        // ════════════════════════════════════════════════
        private void AddFilesToQueue(string[] files)
        {
            foreach (var f in files)
            {
                if (File.Exists(f) && !_uploadQueue.Any(q => q.FilePath == f))
                {
                    _uploadQueue.Add(new UploadQueueItem { FilePath = f });
                }
            }
            RefreshUploadQueue();
        }

        private void RefreshUploadQueue()
        {
            lstUploadQueue.ItemsSource = null;
            lstUploadQueue.ItemsSource = _uploadQueue;

            int count = _uploadQueue.Count;
            txtQueueCount.Text = count + " file(s)";
            txtQueueInfo.Text = count > 0 ? "▲ " + count + " file(s) waiting to upload" : "No files selected";
            btnUploadQueue.Content = "⬆ Upload All (" + count + " files)";
            btnUploadQueue.IsEnabled = count > 0;
        }

        private void btnRemoveFromQueue_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as System.Windows.Controls.Button;
            var item = btn?.Tag as UploadQueueItem;
            if (item != null)
            {
                _uploadQueue.Remove(item);
                RefreshUploadQueue();
            }
        }

        private void lstUploadQueue_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // Nothing special needed
        }

        private async void btnUploadQueue_Click(object sender, RoutedEventArgs e)
        {
            if (_uploadQueue.Count == 0) return;

            btnUploadQueue.IsEnabled = false;

            try
            {
                // Collect all file paths and clear queue immediately
                var filesToUpload = _uploadQueue.Select(q => q.FilePath).ToArray();
                _uploadQueue.Clear();
                RefreshUploadQueue();

                int successCount = 0;
                for (int i = 0; i < filesToUpload.Length; i++)
                {
                    string filePath = filesToUpload[i];
                    if (!File.Exists(filePath))
                    {
                        AddLog("File does not exist: " + filePath);
                        continue;
                    }

                    AddLog("Uploading (" + (i + 1) + "/" + filesToUpload.Length + "): " + Path.GetFileName(filePath));
                    txtUploadFileInfo.Text = "Uploading (" + (i + 1) + "/" + filesToUpload.Length + "): " + Path.GetFileName(filePath);

                    bool success = await UploadSingleFileAsync(filePath);

                    if (success)
                    {
                        successCount++;
                    }
                    else
                    {
                        AddLog("Upload failed: " + Path.GetFileName(filePath));
                        ShowToast("Upload failed: " + Path.GetFileName(filePath), "Error");
                    }
                }

                // Refresh server files tree after upload
                await RefreshServerFilesAsync();

                if (successCount > 0)
                {
                    ShowToast(successCount + " file(s) uploaded successfully", "Success");
                }

                txtUploadFileInfo.Text = "";
                progressUpload.Value = 0;
                txtProgress.Text = "0%";
            }
            catch (Exception ex)
            {
                AddLog("Upload error: " + ex.Message);
                ShowToast("Upload error: " + ex.Message, "Error");
            }
            finally
            {
                btnUploadQueue.IsEnabled = _uploadQueue.Count > 0;
            }
        }

        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Multiselect = true;

            bool? result = dialog.ShowDialog();
            if (result == true)
            {
                AddFilesToQueue(dialog.FileNames);
                AddLog("Selected " + dialog.FileNames.Length + " files");
            }
        }

        // Legacy upload method kept for compatibility
        private void btnUpload_Click(object sender, RoutedEventArgs e)
        {
            // Redirect to queue upload
            btnUploadQueue_Click(sender, e);
        }

        private async System.Threading.Tasks.Task<bool> UploadSingleFileAsync(string filePath)
        {
            try
            {
                progressUpload.Value = 0;
                txtProgress.Text = "0%";

                string fileName = Path.GetFileName(filePath);
                FileInfo fileInfo = new FileInfo(filePath);

                string fileId = CreateStableFileId(filePath);

                int chunkSize = 64 * 1024;

                ResumeCheckResponseDto resumeResponse =
                    await SendResumeCheckAsync(fileId);

                int startChunkIndex = 0;
                long startBytePosition = 0;

                if (resumeResponse.Success && resumeResponse.IsCompleted)
                {
                    AddLog("File already uploaded: " + fileName);
                    progressUpload.Value = 100;
                    txtProgress.Text = "100%";
                    return true;
                }

                if (resumeResponse.Success &&
                    resumeResponse.LastChunkIndex >= 0 &&
                    resumeResponse.BytesReceived > 0)
                {
                    startChunkIndex = resumeResponse.LastChunkIndex + 1;
                    startBytePosition = resumeResponse.BytesReceived;

                    int resumePercent =
                        (int)((startBytePosition * 100) / fileInfo.Length);

                    progressUpload.Value = resumePercent;
                    txtProgress.Text = resumePercent + "%";

                    AddLog("Resume upload " + fileName + " from chunk " + startChunkIndex);
                }
                else
                {
                    FileStartRequestDto startDto =
                        new FileStartRequestDto
                        {
                            FileId = fileId,
                            FileName = fileName,
                            TotalBytes = fileInfo.Length
                        };

                    BaseResponseDto startResponse =
                        await SendRequestAsync(MessageType.FileStart, startDto);

                    if (!startResponse.Success)
                    {
                        AddLog("Start upload failed: " + startResponse.Message);
                        return false;
                    }

                    AddLog("Start new upload: " + fileName);
                }

                byte[] buffer = new byte[chunkSize];
                long totalSent = startBytePosition;
                int chunkIndex = startChunkIndex;

                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    fs.Seek(startBytePosition, SeekOrigin.Begin);

                    int bytesRead;
                    while ((bytesRead = fs.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        byte[] chunkData = new byte[bytesRead];
                        Array.Copy(buffer, chunkData, bytesRead);
                        totalSent += bytesRead;
                        bool isLastChunk = totalSent >= fileInfo.Length;

                        FileChunkDto chunkDto = new FileChunkDto
                        {
                            FileId = fileId,
                            ChunkData = AesEncryptionHelper.Encrypt(chunkData),
                            ChunkIndex = chunkIndex,
                            IsLastChunk = isLastChunk
                        };

                        BaseResponseDto chunkResponse =
                            await SendRequestAsync(MessageType.FileChunk, chunkDto);

                        if (!chunkResponse.Success)
                        {
                            AddLog("Upload error at chunk " + chunkIndex + ": " + chunkResponse.Message);
                            return false;
                        }

                        int percent = (int)((totalSent * 100) / fileInfo.Length);
                        progressUpload.Value = percent;
                        txtProgress.Text = percent + "%";
                        chunkIndex++;
                    }
                }

                FileCompleteDto completeDto = new FileCompleteDto
                {
                    FileId = fileId,
                    FileName = fileName
                };

                BaseResponseDto completeResponse =
                    await SendRequestAsync(MessageType.FileComplete, completeDto);

                if (completeResponse.Success)
                {
                    progressUpload.Value = 100;
                    txtProgress.Text = "100%";
                    AddLog("Upload completed: " + fileName);
                    return true;
                }

                AddLog("Complete failed: " + completeResponse.Message);
                return false;
            }
            catch (Exception ex)
            {
                AddLog("Upload file error: " + ex.Message);
                return false;
            }
        }

        // ════════════════════════════════════════════════
        //  SERVER FILES TREE
        // ════════════════════════════════════════════════
        private async void btnRefreshServerFiles_Click(object sender, RoutedEventArgs e)
        {
            await RefreshServerFilesAsync();
            ShowToast("Server files refreshed", "Info");
        }

        private async System.Threading.Tasks.Task RefreshServerFilesAsync()
        {
            try
            {
                BaseResponseDto response =
                    await SendRequestAsync(MessageType.GetFileList, new { });

                if (!response.Success)
                {
                    AddLog("Get file list failed: " + response.Message);
                    return;
                }

                FileListResponseDto fileListResponse =
                    response as FileListResponseDto;

                if (fileListResponse == null)
                {
                    fileListResponse =
                        JsonHelper.Deserialize<FileListResponseDto>(
                            JsonHelper.Serialize(response));
                }

                var files = fileListResponse.Files ?? new List<FileInfoDto>();

                // Build folder for current user only - NEVER show other users' data
                var folderNodes = new List<ServerFileNode>();

                // Create current user folder with files
                var currentUserFiles = files
                    .Where(f => (f.UserName ?? "unknown") == _currentUsername)
                    .ToList();

                folderNodes.Add(new ServerFileNode
                {
                    Name = _currentUsername + "/",
                    Icon = "📁",
                    IsDirectory = true,
                    IsExpanded = true,
                    DisplaySize = currentUserFiles.Count > 0 ? FormatFileSize(currentUserFiles.Sum(f => f.FileSize)) : "0 B",
                    Children = currentUserFiles.Select(f => new ServerFileNode
                    {
                        Name = f.FileName,
                        FileName = f.FileName,
                        Icon = GetFileIcon(f.FileName),
                        IsDirectory = false,
                        DisplaySize = FormatFileSize(f.FileSize)
                    }).ToList()
                });

                _serverFileNodes = folderNodes;

                // Bind to TreeView
                treeServerFiles.ItemsSource = null;
                treeServerFiles.ItemsSource = _serverFileNodes;

                int totalFiles = files.Count;
                AddLog("Loaded server files: " + totalFiles + " file(s) for " + _currentUsername);
            }
            catch (Exception ex)
            {
                AddLog("Refresh server files error: " + ex.Message);
            }
        }

        private string GetFileIcon(string fileName)
        {
            string ext = Path.GetExtension(fileName)?.ToLowerInvariant();
            switch (ext)
            {
                case ".txt": case ".doc": case ".docx": case ".pdf": case ".md": return "📄";
                case ".jpg": case ".jpeg": case ".png": case ".gif": case ".bmp": return "🖼️";
                case ".mp4": case ".avi": case ".mkv": case ".mov": case ".webm": return "🎬";
                case ".mp3": case ".wav": case ".flac": case ".aac": case ".ogg": return "🎵";
                case ".zip": case ".rar": case ".7z": case ".tar": case ".gz": return "📦";
                case ".exe": case ".msi": case ".dll": case ".bat": return "⚙️";
                case ".cs": case ".js": case ".ts": case ".py": case ".html": case ".css": case ".json": return "📝";
                default: return "📎";
            }
        }

        private void treeServerFiles_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var selectedNode = e.NewValue as ServerFileNode;
            if (selectedNode != null && !selectedNode.IsDirectory)
            {
                _selectedDownloadFileName = selectedNode.FileName;
                btnDownload.IsEnabled = true;
            }
            else
            {
                _selectedDownloadFileName = null;
                btnDownload.IsEnabled = false;
            }
        }

        // ════════════════════════════════════════════════
        //  DOWNLOAD
        // ════════════════════════════════════════════════
        private async void btnDownload_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedDownloadFileName))
            {
                MessageBox.Show("Please select a file from Server Files");
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.FileName = _selectedDownloadFileName;

            bool? result = saveDialog.ShowDialog();
            if (result != true) return;

            try
            {
                progressDownload.Value = 0;
                txtDownloadProgress.Text = "0%";

                DownloadFileRequestDto request =
                    new DownloadFileRequestDto { FileName = _selectedDownloadFileName };

                DownloadFileResponseDto response =
                    await SendDownloadRequestAsync(request);

                if (!response.Success)
                {
                    MessageBox.Show(response.Message);
                    return;
                }

                File.WriteAllBytes(saveDialog.FileName, response.FileData);

                progressDownload.Value = 100;
                txtDownloadProgress.Text = "100%";

                AddLog("Downloaded file: " + saveDialog.FileName);
                ShowToast("Downloaded: " + _selectedDownloadFileName, "Success");
            }
            catch (Exception ex)
            {
                AddLog("Download error: " + ex.Message);
                MessageBox.Show("Download error: " + ex.Message);
                ShowToast("Download error", "Error");
            }
        }

        // ════════════════════════════════════════════════
        //  CONTEXT MENU / SHARE CODE / ETC
        // ════════════════════════════════════════════════
        private void btnCopyCode_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(txtShareCodeResult.Text))
            {
                System.Windows.Clipboard.SetText(txtShareCodeResult.Text);
                ShowToast("Share code copied to clipboard", "Success");
            }
        }

        private void btnClearLog_Click(object sender, RoutedEventArgs e)
        {
            lstLogs.Items.Clear();
            txtLogCount.Text = "0";
        }

        private string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1048576) return (bytes / 1024.0).ToString("F1") + " KB";
            if (bytes < 1073741824) return (bytes / 1048576.0).ToString("F1") + " MB";
            return (bytes / 1073741824.0).ToString("F2") + " GB";
        }

        private string GetFileTypeIcon(string fileName)
        {
            return GetFileIcon(fileName); // reuse same logic
        }

        private void UpdateConnectionStatus(string statusText, bool isConnected)
        {
            txtStatus.Text = statusText;
            txtFooterStatus.Text = statusText;

            if (isConnected)
            {
                statusDot.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0xDE, 0x80));
                borderStatus.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1E, 0x3A, 0x2A));
                borderStatus.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0xDE, 0x80));
                txtStatus.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0xDE, 0x80));
                txtStatusTime.Text = DateTime.Now.ToString("HH:mm:ss");
                footerStatusDot.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0xDE, 0x80));
            }
            else
            {
                statusDot.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF8, 0x71, 0x71));
                borderStatus.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3D, 0x28, 0x28));
                borderStatus.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF8, 0x71, 0x71));
                txtStatus.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF8, 0x71, 0x71));
                txtStatusTime.Text = "";
                footerStatusDot.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF8, 0x71, 0x71));
            }
        }

        public void UpdateRequestsButton()
        {
            btnOpenRequests.Content = "Requests (" + _offerList.Count + ")";
        }

        private void btnOpenRequests_Click(object sender, RoutedEventArgs e)
        {
            StopPushPolling();
            var window = new RequestsWindow(_clientService, _offerList, this, _currentUsername);
            window.Owner = this;
            window.ShowDialog();
            UpdateRequestsButton();
            _offerList.RemoveAll(o => o.OriginalOffer.Status == "Rejected");
            StartPushPolling();
        }

        private void StartPushPolling()
        {
            _pushPollTimer.Start();
            AddLog("Push polling started");
        }

        private void StopPushPolling()
        {
            _pushPollTimer.Stop();
            AddLog("Push polling stopped");
        }

        private async void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            string ip = txtServerIp.Text.Trim();

            int port;
            if (!int.TryParse(txtPort.Text.Trim(), out port))
            {
                MessageBox.Show("Invalid port number");
                return;
            }

            try
            {
                btnConnect.IsEnabled = false;
                btnConnect.Content = "Connecting...";
                UpdateConnectionStatus("Connecting...", false);
                statusDot.Fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFB, 0xBF, 0x24));
                borderStatus.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3A, 0x2C, 0x1A));
                borderStatus.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFB, 0xBF, 0x24));
                txtStatus.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFB, 0xBF, 0x24));

                AddLog("Connecting to " + ip + ":" + port);
                await _clientService.ConnectAsync(ip, port);
                _isDisconnecting = false;

                _serverIp = ip;
                _serverPort = port;

                AddLog("Connected successfully");
                UpdateConnectionStatus("Connected", true);
                btnConnect.Content = "Connect to Server";

                btnRegister.IsEnabled = true;
                btnLogin.IsEnabled = true;
                btnDisconnect.IsEnabled = true;

                badgeConnection.Visibility = Visibility.Visible;
                txtFooterServerInfo.Text = ip + ":" + port;
                ShowToast("Connected to " + ip + ":" + port, "Success");
            }
            catch (Exception ex)
            {
                AddLog("Connect error: " + ex.Message);
                UpdateConnectionStatus("Connection failed", false);
                btnConnect.Content = "Connect to Server";
                btnConnect.IsEnabled = true;
                ShowToast("Connection failed: " + ex.Message, "Error");
            }
        }

        private async void btnRegister_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password.Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Username and password cannot be empty");
                return;
            }

            RegisterRequestDto registerDto = new RegisterRequestDto { Username = username, Password = password };

            BaseResponseDto response = await SendRequestAsync(MessageType.Register, registerDto);
            MessageBox.Show(response.Message);

            if (response.Success)
            {
                UpdateConnectionStatus(response.Message, true);
                ShowToast("Registration successful", "Success");
            }
        }

        private async void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password.Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Username and password cannot be empty");
                return;
            }

            LoginRequestDto loginDto = new LoginRequestDto { Username = username, Password = password };

            BaseResponseDto response = await SendRequestAsync(MessageType.Login, loginDto);

            if (response.Success)
            {
                _currentUsername = txtUsername.Text.Trim();

                AlertTitle.Text = "Login Successful!";
                AlertMessage.Text = "Welcome back, " + _currentUsername;
                AlertOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                MessageBox.Show(response.Message);
            }
        }

        private void btnAlertOk_Click(object sender, RoutedEventArgs e)
        {
            AlertOverlay.Visibility = Visibility.Collapsed;

            txtStatus.Text = "Connected";
            txtCurrentUser.Text = "User: " + _currentUsername;

            LoginPanel.Visibility = Visibility.Collapsed;
            MainPanel.Visibility = Visibility.Visible;

            badgeConnection.Visibility = Visibility.Visible;

            btnRefreshFiles.IsEnabled = true;
            btnDownload.IsEnabled = false;

            StartPushPolling();
            AddLog("User logged in: " + _currentUsername);
            ShowToast("Welcome, " + _currentUsername, "Success");

            // Refresh server files tree on login
            _ = RefreshServerFilesAsync();
        }

        // Legacy refresh handler
        private async void btnRefreshFiles_Click(object sender, RoutedEventArgs e)
        {
            await RefreshServerFilesAsync();
            ShowToast("Server files refreshed", "Info");
        }

        private async void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            StopPushPolling();

            try
            {
                string requestJson = JsonHelper.Serialize(
                    new NetworkMessage { Type = MessageType.Logout, JsonBody = "{}" });
                await _clientService.SendMessageAsync(requestJson);
                AddLog("Logged out from server");
            }
            catch (Exception ex)
            {
                AddLog("Logout error: " + ex.Message);
            }

            _currentUsername = "";
            txtCurrentUser.Text = "User: -";

            MainPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;

            txtPassword.Password = "";

            btnRegister.IsEnabled = true;
            btnLogin.IsEnabled = true;
            btnDisconnect.IsEnabled = true;
            btnRefreshFiles.IsEnabled = false;
            btnDownload.IsEnabled = false;
            btnConnect.IsEnabled = false;

            txtStatus.Text = "Connected";
            txtFooterStatus.Text = "Connected - Ready to login";
            badgeConnection.Visibility = Visibility.Collapsed;

            // Clear server files tree
            treeServerFiles.ItemsSource = null;
            _serverFileNodes.Clear();

            // Clear upload queue
            _uploadQueue.Clear();
            RefreshUploadQueue();

            AddLog("Ready for new login");
        }

        private void btnDisconnect_Click(object sender, RoutedEventArgs e)
        {
            _isDisconnecting = true;
            StopPushPolling();
            _clientService.Disconnect();

            _currentUsername = "";
            txtCurrentUser.Text = "User: -";

            LoginPanel.Visibility = Visibility.Visible;
            MainPanel.Visibility = Visibility.Collapsed;

            AddLog("Disconnected");
            UpdateConnectionStatus("Disconnected", false);

            btnConnect.IsEnabled = true;
            btnRegister.IsEnabled = false;
            btnLogin.IsEnabled = false;
            btnDisconnect.IsEnabled = false;
            btnRefreshFiles.IsEnabled = false;
            btnDownload.IsEnabled = false;

            badgeConnection.Visibility = Visibility.Collapsed;
            txtFooterServerInfo.Text = "";

            treeServerFiles.ItemsSource = null;
            _serverFileNodes.Clear();
            _uploadQueue.Clear();
            RefreshUploadQueue();

            ShareCodeVisible = false;
            ShowToast("Disconnected from server", "Info");
        }

        public void AddLog(string message)
        {
            string log = DateTime.Now.ToString("HH:mm:ss") + " - " + message;
            lstLogs.Items.Add(log);
            lstLogs.ScrollIntoView(log);
            txtLogCount.Text = lstLogs.Items.Count.ToString();
        }

        private async void btnCreateShareCode_Click(object sender, RoutedEventArgs e)
        {
            var selectedNode = treeServerFiles.SelectedItem as ServerFileNode;
            if (selectedNode == null || selectedNode.IsDirectory)
            {
                MessageBox.Show("Please select a file from Server Files");
                return;
            }

            string allowedUsername = txtAllowedUsername.Text.Trim();
            if (string.IsNullOrWhiteSpace(allowedUsername))
            {
                MessageBox.Show("Please enter the recipient's username");
                return;
            }

            try
            {
                CreateShareCodeRequestDto request = new CreateShareCodeRequestDto
                {
                    FileName = selectedNode.FileName,
                    AllowedUsername = allowedUsername
                };

                CreateShareCodeResponseDto response = await SendCreateShareCodeAsync(request);

                if (!response.Success)
                {
                    MessageBox.Show(response.Message);
                    return;
                }

                txtShareCodeResult.Text = response.ShareCode;
                ShareCodeVisible = true;

                AddLog("Created share code for " + selectedNode.FileName + ": " + response.ShareCode);
                ShowToast("Share code generated!", "Success");
                System.Windows.MessageBox.Show("🔑 Share Code Created\n\n**Code:** `" + response.ShareCode +
                    "`\n\nShare this code with the recipient.", "Share Code", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AddLog("Create share code error: " + ex.Message);
                MessageBox.Show("Create share code error: " + ex.Message);
            }
        }

        private async void btnDownloadSharedFile_Click(object sender, RoutedEventArgs e)
        {
            string shareCode = txtInputShareCode.Text.Trim();

            if (string.IsNullOrWhiteSpace(shareCode))
            {
                MessageBox.Show("Please enter a share code");
                return;
            }

            try
            {
                DownloadSharedFileRequestDto request = new DownloadSharedFileRequestDto { ShareCode = shareCode };

                DownloadFileResponseDto response = await SendDownloadSharedFileAsync(request);

                if (!response.Success)
                {
                    MessageBox.Show(response.Message);
                    return;
                }

                SaveFileDialog saveDialog = new SaveFileDialog();
                saveDialog.FileName = response.FileName;

                bool? result = saveDialog.ShowDialog();
                if (result != true) return;

                File.WriteAllBytes(saveDialog.FileName, response.FileData);

                progressDownload.Value = 100;
                txtDownloadProgress.Text = "100%";

                AddLog("Downloaded shared file: " + saveDialog.FileName);
                ShowToast("Shared file downloaded: " + response.FileName, "Success");

                System.Windows.MessageBox.Show("✅ Shared File Downloaded\n\nThe shared file has been saved successfully.",
                    "Download Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AddLog("Download shared file error: " + ex.Message);
                MessageBox.Show("Download shared file error: " + ex.Message);
                ShowToast("Download shared file error", "Error");
            }
        }

        // ════════════════════════════════════════════════
        //  NETWORK HELPERS
        // ════════════════════════════════════════════════
        private async System.Threading.Tasks.Task<ResumeCheckResponseDto> SendResumeCheckAsync(string fileId)
        {
            ResumeCheckRequestDto request = new ResumeCheckRequestDto { FileId = fileId };
            string dtoJson = JsonHelper.Serialize(request);
            NetworkMessage networkMessage = new NetworkMessage { Type = MessageType.ResumeCheck, JsonBody = dtoJson };
            string finalJson = JsonHelper.Serialize(networkMessage);
            AddLog("Sending: ResumeCheck");
            string responseJson = await _clientService.SendMessageAsync(finalJson);
            AddLog("Resume response received");
            return JsonHelper.Deserialize<ResumeCheckResponseDto>(responseJson);
        }

        private async System.Threading.Tasks.Task<DownloadFileResponseDto> SendDownloadRequestAsync(DownloadFileRequestDto request)
        {
            string dtoJson = JsonHelper.Serialize(request);
            NetworkMessage networkMessage = new NetworkMessage { Type = MessageType.DownloadFile, JsonBody = dtoJson };
            string finalJson = JsonHelper.Serialize(networkMessage);
            AddLog("Sending: DownloadFile");
            string responseJson = await _clientService.SendMessageAsync(finalJson);
            AddLog("Download response received");
            return JsonHelper.Deserialize<DownloadFileResponseDto>(responseJson);
        }

        private async System.Threading.Tasks.Task<CreateShareCodeResponseDto> SendCreateShareCodeAsync(CreateShareCodeRequestDto request)
        {
            string dtoJson = JsonHelper.Serialize(request);
            NetworkMessage networkMessage = new NetworkMessage { Type = MessageType.CreateShareCode, JsonBody = dtoJson };
            string finalJson = JsonHelper.Serialize(networkMessage);
            AddLog("Sending: CreateShareCode");
            string responseJson = await _clientService.SendMessageAsync(finalJson);
            AddLog("CreateShareCode response received");
            return JsonHelper.Deserialize<CreateShareCodeResponseDto>(responseJson);
        }

        private async System.Threading.Tasks.Task<DownloadFileResponseDto> SendDownloadSharedFileAsync(DownloadSharedFileRequestDto request)
        {
            string dtoJson = JsonHelper.Serialize(request);
            NetworkMessage networkMessage = new NetworkMessage { Type = MessageType.DownloadSharedFile, JsonBody = dtoJson };
            string finalJson = JsonHelper.Serialize(networkMessage);
            AddLog("Sending: DownloadSharedFile");
            string responseJson = await _clientService.SendMessageAsync(finalJson);
            AddLog("DownloadSharedFile response received");
            return JsonHelper.Deserialize<DownloadFileResponseDto>(responseJson);
        }

        private async System.Threading.Tasks.Task<BaseResponseDto> SendRequestAsync(MessageType messageType, object dto)
        {
            string dtoJson = JsonHelper.Serialize(dto);
            NetworkMessage networkMessage = new NetworkMessage { Type = messageType, JsonBody = dtoJson };
            string finalJson = JsonHelper.Serialize(networkMessage);
            AddLog("Sending: " + messageType);
            string responseJson = await _clientService.SendMessageAsync(finalJson);
            AddLog("Response: " + responseJson);

            if (messageType == MessageType.GetFileList)
            {
                return JsonHelper.Deserialize<FileListResponseDto>(responseJson);
            }

            return JsonHelper.Deserialize<BaseResponseDto>(responseJson);
        }

        private string CreateStableFileId(string filePath)
        {
            FileInfo info = new FileInfo(filePath);
            string raw = info.Name + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;

            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(raw);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                    sb.Append(hashBytes[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}