# 📁 Upload, Download và Resume Upload

## Upload File

Upload là quá trình Client gửi file lên Server.

### Luồng Upload

```
Client                              Server
  │                                   │
  │  1. Chọn file(s)                  │
  │                                   │
  │  2. Tính FileId (MD5 hash)       │
  │                                   │
  │  3. ResumeCheck ────────────────►│
  │     FileId: "abc123..."          │
  │                                   │── Kiểm tra trong Database
  │◄── Resume Response ──────────────│
  │     - Đã upload hoàn toàn?       │
  │     - Chưa? Chunk tiếp theo?     │
  │                                   │
  │  4. FileStart (nếu mới) ────────►│
  │     FileName: "report.pdf"       │
  │     TotalBytes: 5,242,880         │
  │                                   │
  │  5. FileChunk 0 ────────────────►│
  │     - Đọc 64KB từ file           │
  │     - AES.Encrypt(chunk)         │
  │     - Gửi qua TLS                │
  │                                   │── AES.Decrypt
  │                                   │── Ghi vào ổ cứng
  │◄── Chunk OK ─────────────────────│
  │                                   │
  │  6. FileChunk 1, 2, ..., N ─────►│
  │     (Lặp lại bước 5)             │
  │                                   │
  │  7. FileComplete ───────────────►│
  │                                   │── Lưu lịch sử
  │                                   │── Đánh dấu hoàn tất
```

### Chia nhỏ file (Chunking)

File được chia thành các chunk nhỏ (64KB mỗi chunk) để:
1. **Resume được**: Nếu mất kết nối, chỉ cần upload lại từ chunk bị đứt
2. **Mã hóa dễ dàng**: Mỗi chunk được mã hóa riêng
3. **Giảm bộ nhớ**: Không cần đọc cả file vào RAM

```
File: 5MB
  │
  ├── Chunk 0: 0-64KB     → AES → Gửi
  ├── Chunk 1: 64-128KB   → AES → Gửi
  ├── Chunk 2: 128-192KB  → AES → Gửi
  └── ... (80 chunks)
```

## Resume Upload

Resume Upload cho phép tiếp tục upload file khi bị gián đoạn.

### Cách hoạt động

```
Lần 1: Upload 50% thì mất kết nối
  ├── Chunk 0 → OK
  ├── Chunk 1 → OK
  ├── ...
  ├── Chunk 39 → OK
  └── Chunk 40 → MẤT KẾT NỐI ❌

Lần 2: Upload lại
  │
  ├── ResumeCheck(FileId)
  │
  ├── Server: "Bạn đã upload đến chunk 39"
  │
  └── Bắt đầu từ chunk 40
      ├── Chunk 40 → OK
      ├── Chunk 41 → OK
      └── ... → Hoàn tất
```

### Code

```csharp
// Tính FileId (giống nhau cho cùng một file)
private string CreateStableFileId(string filePath)
{
    FileInfo info = new FileInfo(filePath);
    string raw = info.Name + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
    
    using (MD5 md5 = MD5.Create())
    {
        byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(raw));
        return BitConverter.ToString(hash).Replace("-", "").ToLower();
    }
}

// Kiểm tra trạng thái
ResumeCheckResponseDto resume = await SendResumeCheckAsync(fileId);
if (resume.Success && resume.IsCompleted)
{
    // File đã upload hoàn toàn
    return true;
}

// Tiếp tục từ chunk chưa upload
int startChunk = resume.LastChunkIndex + 1;
fs.Seek(resume.BytesReceived, SeekOrigin.Begin);
```

## Download File

### Luồng Download

```
Client                              Server
  │                                   │
  │  1. Chọn file từ danh sách       │
  │                                   │
  │  2. DownloadFile ───────────────►│
  │     FileName: "report.pdf"       │
  │                                   │── Kiểm tra quyền
  │                                   │── Đọc file từ ổ cứng
  │◄── File Data ────────────────────│
  │     FileName, FileSize, FileData │
  │                                   │
  │  3. SaveFileDialog               │
  │  4. File.WriteAllBytes(path,     │
  │       response.FileData)          │
```

### So sánh Upload và Download

| Tiêu chí | Upload | Download |
|----------|--------|----------|
| **Hướng** | Client → Server | Server → Client |
| **Chunk** | ✅ Có (từng phần) | ❌ Không (cả file) |
| **Resume** | ✅ Có | ❌ Không |
| **Mã hóa** | AES trước khi gửi | File đã giải mã |
| **Progress** | ✅ Progress bar | ✅ Progress bar |
| **Multi-file** | ✅ Có | ❌ Từng file |

## File liên quan

| File | Vai trò |
|------|---------|
| `Client/MainWindow.xaml.cs` | UploadSingleFileAsync, Download |
| `Server/Networking/TcpServer.cs` | HandleFileStart, Chunk, Complete |
| `Server/Services/FileTransferStateService.cs` | Lưu trạng thái upload |
| `Server/Services/TransferHistoryService.cs` | Lưu lịch sử |
| `Shared/DTOs/FileChunkDto.cs` | DTO cho chunk |
| `Shared/DTOs/ResumeCheckRequestDto.cs` | DTO kiểm tra resume |