# 🏗 Kiến Trúc Hệ Thống

## Tổng Quan

Hệ thống được chia thành 3 project:

```
FileTransferSolution.sln
├── FileTransfer.Client     (WPF - Giao diện người dùng)
├── FileTransfer.Server     (WinForms - Quản trị)
└── FileTransfer.Shared     (Class Library - Dùng chung)
```

## FileTransfer.Shared

Đây là thư viện dùng chung cho cả Client và Server. Không chứa logic nghiệp vụ, chỉ chứa các contract.

### Cấu trúc

```
FileTransfer.Shared/
├── DTOs/           # Data Transfer Objects
│   ├── LoginRequestDto.cs
│   ├── FileChunkDto.cs
│   ├── ServerPushOfferDto.cs
│   └── ...
├── Enums/
│   └── MessageType.cs       # Các loại message
├── Helpers/
│   ├── JsonHelper.cs        # Serialize/Deserialize JSON
│   └── TcpMessageHelper.cs  # Gửi/nhận qua TCP
├── Protocols/
│   └── NetworkMessage.cs    # Định dạng message
├── Responses/
│   ├── BaseResponseDto.cs   # Response cơ bản
│   └── FileListResponseDto.cs
└── Security/
    ├── AesEncryptionHelper.cs
    ├── CertificateHelper.cs
    └── CertificateValidation.cs
```

## FileTransfer.Server

Server xử lý tất cả request từ Client. Mỗi Client kết nối được xử lý bởi một thread riêng.

### Cấu trúc

```
FileTransfer.Server/
├── Form1.cs / Form1.Designer.cs    # Giao diện WinForms
├── Program.cs                       # Entry point
├── Networking/
│   └── TcpServer.cs                 # Xử lý tất cả message
├── Services/
│   ├── AuthService.cs               # Xác thực
│   ├── FileTransferStateService.cs   # Trạng thái upload
│   ├── TransferHistoryService.cs     # Lịch sử
│   ├── SharedFileService.cs          # Chia sẻ file
│   └── AdminCleanupService.cs        # Dọn database
├── Database/
│   └── AppDbContext.cs               # EF Core Context
└── Entities/
    ├── User.cs
    ├── ClientSession.cs
    ├── FileTransferState.cs
    ├── TransferHistory.cs
    └── SharedFile.cs
```

## FileTransfer.Client

Client cung cấp giao diện cho người dùng cuối.

### Cấu trúc

```
FileTransfer.Client/
├── MainWindow.xaml / MainWindow.xaml.cs    # Cửa sổ chính
├── RequestsWindow.xaml / .cs               # Push Requests
├── App.xaml / App.xaml.cs                   # Application
├── OfferViewModel.cs                        # ViewModel cho offer
└── Networking/
    └── TcpClientService.cs                  # Kết nối TCP
```

## Luồng Xử Lý Message (Server)

Khi một message đến Server:

```
TcpListener.AcceptTcpClientAsync()
        │
        ▼
HandleClientAsync(client)
        │
        ├── TLS Handshake
        │
        ├── while (client.Connected)
        │       │
        │       ├── Read JSON message
        │       │
        │       ├── HandleNetworkMessageAsync()
        │       │       │
        │       │       ├── MessageType.Login → HandleLoginAsync()
        │       │       ├── MessageType.FileStart → HandleFileStart()
        │       │       ├── MessageType.FileChunk → HandleFileChunk()
        │       │       ├── MessageType.CheckForPush → HandleCheckForPush()
        │       │       ├── MessageType.PushAccept → HandlePushAccept()
        │       │       └── ...
        │       │
        │       └── Gửi response
        │
        └── finally: Đóng kết nối, dọn dẹp
```

## Luồng Xử Lý Message (Client)

```
User click Login
        │
        ▼
btnLogin_Click()
        │
        ├── Tạo LoginRequestDto
        ├── Tạo NetworkMessage { Type: Login, JsonBody }
        ├── Serialize → JSON
        ├── _clientService.SendMessageAsync(json)
        │       │
        │       ├── SemaphoreSlim.WaitAsync()
        │       ├── TcpMessageHelper.SendStringAsync (SSL)
        │       ├── TcpMessageHelper.ReadStringAsync (SSL)
        │       └── SemaphoreSlim.Release()
        │
        └── Deserialize response
            → Hiển thị kết quả
```

## Các Design Pattern

### 1. DTO Pattern
Tách biệt dữ liệu truyền qua mạng khỏi entity trong database.

### 2. Message-based Communication
Mọi tương tác đều thông qua message với MessageType xác định.

### 3. Length-Prefix Protocol
Độ dài message được gửi trước để đảm bảo đọc đúng.

### 4. Polling
Client chủ động poll server để kiểm tra push offer.

## File liên quan

| File | Vai trò |
|------|---------|
| `Server/Networking/TcpServer.cs` | Xử lý message chính |
| `Client/Networking/TcpClientService.cs` | Gửi/nhận message |
| `Shared/Helpers/TcpMessageHelper.cs` | Length-prefix protocol |
| `Shared/Protocols/NetworkMessage.cs` | Định dạng message |