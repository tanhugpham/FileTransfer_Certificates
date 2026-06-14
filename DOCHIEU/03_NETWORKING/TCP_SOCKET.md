# 🌐 TCP Socket và Message Flow

## TCP là gì?

TCP (Transmission Control Protocol) là giao thức truyền dữ liệu tin cậy. Nó đảm bảo:
- **Dữ liệu đến đúng thứ tự** (Ordering)
- **Không mất gói tin** (Reliability)
- **Kiểm soát luồng** (Flow Control)

## Kiến trúc Client-Server

```
┌──────────────┐          ┌──────────────┐
│   Client     │          │   Server     │
│              │          │              │
│ TcpClient    │◄──TCP──► │ TcpListener  │
│ Service     │   Socket  │ + TcpServer  │
│              │          │              │
└──────────────┘          └──────────────┘
```

### Cách hoạt động:

1. **Server** tạo `TcpListener` và lắng nghe trên một cổng (port)
2. **Client** tạo `TcpClient` và kết nối đến server
3. **Server** chấp nhận kết nối → tạo một `TcpClient` riêng
4. Cả hai truyền dữ liệu qua `SslStream` (TLS)

## Message Protocol

Dự án sử dụng **Length-Prefix Protocol** để truyền message.

### Cấu trúc message

```
┌─────────────────────────────────────────────┐
│  Độ dài (4 bytes - Int32)  │  JSON Data     │
│                             │                │
│  Ví dụ: 152                │  {"type":...}  │
└─────────────────────────────────────────────┘
```

### Chi tiết

File: `FileTransfer.Shared/Helpers/TcpMessageHelper.cs`

```csharp
// Gửi message
public static async Task SendStringAsync(SslStream stream, string message)
{
    byte[] data = Encoding.UTF8.GetBytes(message);
    byte[] length = BitConverter.GetBytes(data.Length);
    
    await stream.WriteAsync(length, 0, 4);   // Gửi độ dài trước
    await stream.WriteAsync(data, 0, data.Length);  // Gửi dữ liệu
}

// Đọc message
public static async Task<string> ReadStringAsync(SslStream stream)
{
    byte[] lengthBuffer = new byte[4];
    await stream.ReadAsync(lengthBuffer, 0, 4);  // Đọc độ dài
    int length = BitConverter.ToInt32(lengthBuffer, 0);
    
    byte[] data = new byte[length];
    await stream.ReadAsync(data, 0, length);  // Đọc dữ liệu
    return Encoding.UTF8.GetString(data);
}
```

## NetworkMessage

Mọi message đều được đóng gói trong `NetworkMessage`:

```csharp
public class NetworkMessage
{
    public MessageType Type { get; set; }  // Loại message
    public string JsonBody { get; set; }   // Dữ liệu JSON
}
```

## MessageType

```csharp
public enum MessageType
{
    Register,           // Đăng ký
    Login,              // Đăng nhập
    FileStart,          // Bắt đầu upload file
    FileChunk,          // Gửi chunk file
    FileComplete,       // Upload hoàn tất
    GetFileList,        // Lấy danh sách file
    DownloadFile,       // Download file
    ResumeCheck,        // Kiểm tra trạng thái upload
    CreateShareCode,    // Tạo mã chia sẻ
    DownloadSharedFile,  // Download file chia sẻ
    CheckForPush,       // Kiểm tra push offer
    PushAccept,         // Chấp nhận offer
    PushReject,         // Từ chối offer
    Logout              // Đăng xuất
}
```

## Luồng Message Điển Hình

### Login Flow

```
Client                              Server
  │                                   │
  │── NetworkMessage ───────────────►│
  │   {                                │
  │     Type: Login,                  │
  │     JsonBody: {                  │
  │       Username: "luat",          │
  │       Password: "***"            │
  │     }                             │
  │   }                                │
  │                                   │── AuthService.LoginAsync()
  │                                   │
  │◄── BaseResponseDto ──────────────│
  │   {                                │
  │     Success: true,                │
  │     Message: "Login OK"          │
  │   }                                │
```

### Upload Flow

```
Client                              Server
  │                                   │
  │── Register (FileStart) ─────────►│
  │── Chunk 1 (FileChunk) ──────────►│
  │── Chunk 2 (FileChunk) ──────────►│
  │── ...                             │
  │── Chunk N (FileChunk) ──────────►│
  │── Complete (FileComplete) ──────►│
```

## DTO Pattern

DTO (Data Transfer Object) là các class dùng để đóng gói dữ liệu gửi qua mạng.

Ví dụ:
```csharp
// Request
public class LoginRequestDto
{
    public string Username { get; set; }
    public string Password { get; set; }
}

// Response
public class BaseResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; }
}

public class FileListResponseDto : BaseResponseDto
{
    public List<FileInfoDto> Files { get; set; }
}
```

## File liên quan

| File | Vai trò |
|------|---------|
| `Shared/Protocols/NetworkMessage.cs` | Định nghĩa NetworkMessage |
| `Shared/Enums/MessageType.cs` | Các loại message |
| `Shared/Helpers/TcpMessageHelper.cs` | Gửi/nhận message qua SSL |
| `Shared/DTOs/*.cs` | Các DTO cho từng chức năng |
| `Shared/Responses/*.cs` | Các Response DTO |