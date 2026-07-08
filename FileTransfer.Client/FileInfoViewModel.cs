using FileTransfer.Shared.DTOs;
using System;
using System.IO;

namespace FileTransfer.Client
{
    public class FileInfoViewModel
    {
        private readonly FileInfoDto _dto;

        public FileInfoViewModel(FileInfoDto dto)
        {
            _dto = dto;
        }

        public string FileName => _dto.FileName;

        public string FileSize
        {
            get
            {
                if (_dto.FileSize < 1024) return _dto.FileSize + " B";
                if (_dto.FileSize < 1048576) return (_dto.FileSize / 1024.0).ToString("F1") + " KB";
                if (_dto.FileSize < 1073741824) return (_dto.FileSize / 1048576.0).ToString("F1") + " MB";
                return (_dto.FileSize / 1073741824.0).ToString("F2") + " GB";
            }
        }

        public long RawFileSize => _dto.FileSize;

        public string UploadedAt
        {
            get
            {
                // The original DTO might not have it - try to use available data
                return _dto.UploadedAt ?? "";
            }
        }

        public string FileTypeIcon
        {
            get
            {
                string ext = Path.GetExtension(FileName)?.ToLowerInvariant();
                switch (ext)
                {
                    case ".txt":
                    case ".doc":
                    case ".docx":
                    case ".pdf":
                    case ".xls":
                    case ".xlsx":
                    case ".ppt":
                    case ".pptx":
                    case ".md":
                        return "📄";

                    case ".jpg":
                    case ".jpeg":
                    case ".png":
                    case ".gif":
                    case ".bmp":
                    case ".svg":
                    case ".webp":
                    case ".ico":
                        return "🖼️";

                    case ".mp4":
                    case ".avi":
                    case ".mkv":
                    case ".mov":
                    case ".wmv":
                    case ".flv":
                    case ".webm":
                        return "🎬";

                    case ".mp3":
                    case ".wav":
                    case ".flac":
                    case ".aac":
                    case ".wma":
                    case ".ogg":
                        return "🎵";

                    case ".zip":
                    case ".rar":
                    case ".7z":
                    case ".tar":
                    case ".gz":
                    case ".bz2":
                        return "📦";

                    case ".exe":
                    case ".msi":
                    case ".dll":
                    case ".bat":
                    case ".sh":
                        return "⚙️";

                    case ".cs":
                    case ".js":
                    case ".ts":
                    case ".py":
                    case ".html":
                    case ".css":
                    case ".json":
                    case ".xml":
                    case ".sql":
                        return "📝";

                    default:
                        return "📎";
                }
            }
        }

        public FileInfoDto GetDto() => _dto;
    }
}