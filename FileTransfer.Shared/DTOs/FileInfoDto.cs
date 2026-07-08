using System;

namespace FileTransfer.Shared.DTOs
{
    public class FileInfoDto
    {
        public string FileName { get; set; }

        public long FileSize { get; set; }

        public string UploadedAt { get; set; } = "";

        public string UserName { get; set; } = "";
    }
}
