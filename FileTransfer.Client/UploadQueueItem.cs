using System.IO;

namespace FileTransfer.Client
{
    public class UploadQueueItem
    {
        public string FilePath { get; set; }
        public string Name => Path.GetFileName(FilePath);

        public string Size
        {
            get
            {
                try
                {
                    var info = new FileInfo(FilePath);
                    long bytes = info.Length;
                    if (bytes < 1024) return bytes + " B";
                    if (bytes < 1048576) return (bytes / 1024.0).ToString("F1") + " KB";
                    if (bytes < 1073741824) return (bytes / 1048576.0).ToString("F1") + " MB";
                    return (bytes / 1073741824.0).ToString("F2") + " GB";
                }
                catch
                {
                    return "?";
                }
            }
        }

        public string Icon
        {
            get
            {
                string ext = Path.GetExtension(FilePath)?.ToLowerInvariant();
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
        }
    }
}