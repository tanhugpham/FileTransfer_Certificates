# 📦 08 - DTO Communication

## Data Transfer Object - Phong bì an toàn cho dữ liệu

---

## 📋 MỤC LỤC

- [1. DTO là gì?](#1-dto-là-gì)
- [2. Ví dụ đời thường](#2-ví-dụ-đời-thường)
- [3. Tại sao DTO an toàn hơn query trực tiếp?](#3-tại-sao-dto-an-toàn-hơn-query-trực-tiếp)
- [4. Các DTO trong FileTransfer](#4-các-dto-trong-filetransfer)
- [5. NetworkMessage - Cách đóng gói DTO](#5-networkmessage---cách-đóng-gói-dto)
- [6. Luồng gửi/nhận DTO](#6-luồng-gửinhận-dto)
- [7. Code mẫu - Gửi và nhận DTO](#7-code-mẫu---gửi-và-nhận-dto)
- [8. Nếu không dùng DTO thì sao?](#8-nếu-không-dùng-dto-thì-sao)
- [9. Common Mistakes](#9-common-mistakes)
- [10. Tổng kết](#10-tổng-kết)

---

## 1. DTO là gì?

### 📦 Định nghĩa

**DTO (Data Transfer Object)** = **"Vật chứa dữ liệu được thiết kế để truyền qua mạng"**

Giống như:
- Một cái **phong bì** có quy định rõ: ghi gì, ghi thế nào
- Một **biểu mẫu** điền thông tin: chỉ có các ô cần thiết
- Một **container** chuyên dụng: chỉ chứa đúng loại hàng được phép

### 🎯 Đặc điểm

```text
DTO:
  ✅ Chỉ chứa DỮ LIỆU (không có logic, không có hàm)
  ✅ Được serialize thành JSON (hoặc XML, Binary)
  ✅ Có cấu trúc cố định (các property)
  ✅ Không chứa password, connection string
  ✅ Được validate trước khi xử lý
```

---

## 2. Ví dụ đời thường

### 📮 Ví dụ: Bưu điện

```text
DTO giống như MẪU ĐƠN GỬI HÀNG của bưu điện:

┌─────────────────────────────────────┐
│        ĐƠN GỬI HÀNG                 │
├─────────────────────────────────────┤
│  Người gửi: [_______________]      │
│  Người nhận: [_______________]      │
│  Địa chỉ: [__________________]      │
│  Cân nặng: [________] kg           │
│  Loại hàng: [ ] Thường [ ] Nhanh   │
│  Giá trị: [________] VND           │
│                                     │
│  (KHÔNG có ô: "Mật khẩu bưu điện") │
│  (KHÔNG có ô: "Xóa toàn bộ thư")   │
└─────────────────────────────────────┘

Bạn CHỈ được điền vào các ô có sẵn.
Bạn KHÔNG thể tự ý thêm ô "Cho tôi xem thư người khác".
```

### 🏢 Ví dụ: Lễ tân công ty

```text
KHÔNG có DTO:
  Khách: "Mở cửa cho tôi vào" 
  → Vào thẳng server room, xóa database

CÓ DTO (Lễ tân):
  Khách: Điền form "Tên, Công ty, Gặp ai, Mục đích"
  Lễ tân: Kiểm tra form, gọi điện xác nhận
  Lễ tân: "Mời anh/chị vào phòng chờ"
  
  Khách KHÔNG thể:
  - Tự ý vào phòng server
  - Xóa dữ liệu
  - Gặp người không có trong form
```

---

## 3. Tại sao DTO an toàn hơn query trực tiếp?

### 🤔 So sánh trực tiếp

| Tiêu chí | Query DB trực tiếp | DTO + Server |
|----------|-------------------|--------------|
| **Client gửi gì** | SQL query: "SELECT * FROM Users" | JSON DTO: {"Type":"LOGIN"} |
| **Server làm gì** | Chạy SQL y hệt | Kiểm tra, validate, xử lý |
| **Có thể gửi query độc hại?** | ✅ Dễ dàng | ❌ Không thể |
| **Có thể xem dữ liệu người khác?** | ✅ Có | ❌ Server kiểm tra quyền |
| **Có thể xóa database?** | ✅ "DROP DATABASE" | ❌ Không có chức năng đó |

### 🔐 DTO là "lớp bảo vệ thứ 3"

```text
LỚP 1: mTLS (xác thực thiết bị)
LỚP 2: AES/RSA (mã hóa dữ liệu)
LỚP 3: DTO + Server (kiểm soát client được làm gì)
```

### 🛡️ DTO hạn chế gì client được gửi?

```csharp
// Đây là DTO - client CHỈ gửi được những thứ này:
public class LoginRequestDto
{
    public string Username { get; set; }  // Tên đăng nhập
    public string Password { get; set; }  // Mật khẩu
}

// Client KHÔNG thể gửi:
// - "DELETE FROM Users"
// - "SELECT * FROM Files"
// - "User.Password = 'abc123'"
// Vì những thứ này KHÔNG CÓ trong DTO!
```

---

## 4. Các DTO trong FileTransfer

### 📋 Danh sách DTO đầy đủ

```text
DTOs trong FileTransfer.Shared/DTOs/:

1. AUTHENTICATION:
   ┌─ RegisterRequestDto    { Username, Password }
   ├─ LoginRequestDto       { Username, Password }
   └─ BaseResponseDto       { Success, Message }

2. FILE UPLOAD:
   ┌─ FileStartRequestDto   { FileName, FileSize, TotalChunks }
   ├─ FileChunkDto          { FileId, ChunkIndex, ChunkData, IsLastChunk }
   └─ FileCompleteDto       { FileId, Status }

3. FILE DOWNLOAD:
   ┌─ DownloadFileRequestDto    { FileId }
   ├─ DownloadFileResponseDto   { FileName, FileSize, FileId }
   └─ FileListResponseDto       { Files[] }

4. RESUME:
   ┌─ ResumeCheckRequestDto     { FileName, FileSize }
   └─ ResumeCheckResponseDto    { CanResume, FileId, ReceivedChunks }

5. SHARING:
   ├─ CreateShareCodeRequestDto  { FileId, TargetUser }
   ├─ CreateShareCodeResponseDto { ShareCode }
   └─ DownloadSharedFileRequestDto { ShareCode }

6. NETWORK:
   ├─ NetworkMessage            { Type, Payload }
   └─ MessageType               (enum: LOGIN, UPLOAD, DOWNLOAD, ...)
```

### 📄 Ví dụ DTO cụ thể

```csharp
// 1. Đăng nhập
public class LoginRequestDto
{
    public string Username { get; set; }  // Tên đăng nhập
    public string Password { get; set; }  // Mật khẩu plaintext (qua TLS)
}

// 2. Kết quả trả về
public class BaseResponseDto
{
    public bool Success { get; set; }     // Thành công?
    public string Message { get; set; }   // Thông báo
}

// 3. Upload file (chunk)
public class FileChunkDto
{
    public string FileId { get; set; }        // ID của file
    public int ChunkIndex { get; set; }       // Chunk thứ mấy
    public byte[] ChunkData { get; set; }     // Dữ liệu chunk (đã AES)
    public bool IsLastChunk { get; set; }     // Chunk cuối?
}

// 4. Resume
public class ResumeCheckRequestDto
{
    public string FileName { get; set; }   // Tên file
    public long FileSize { get; set; }     // Kích thước
}

public class ResumeCheckResponseDto
{
    public bool CanResume { get; set; }        // Có thể resume?
    public string FileId { get; set; }         // FileId để gửi tiếp
    public int ReceivedChunks { get; set; }   // Đã nhận được bao nhiêu
}
```

---

## 5. NetworkMessage - Cách đóng gói DTO

### 📦 Đóng gói

Khi gửi qua mạng, DTO được đóng gói vào **NetworkMessage**:

```text
┌─────────────────────────────────────────────────────┐
│                 NETWORK MESSAGE                      │
├─────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────────────────────┐   │
│  │  MessageType │  │  Payload (JSON string)       │   │
│  │  (Enum)      │  │  {                            │   │
│  │              │  │    "Username": "User123",    │   │
│  │  LOGIN       │  │    "Password": "abc123"      │   │
│  │  UPLOAD      │  │  }                           │   │
│  │  DOWNLOAD    │  │                              │   │
│  └─────────────┘  └─────────────────────────────┘   │
└─────────────────────────────────────────────────────┘
```

### 📄 NetworkMessage class

```csharp
// File: FileTransfer.Shared/Protocols/NetworkMessage.cs

public class NetworkMessage
{
    public MessageType Type { get; set; }     // Loại message: LOGIN, UPLOAD...
    public string Payload { get; set; }       // DTO dạng JSON string
    
    // Hàm tạo để dễ dàng tạo message
    public static NetworkMessage Create<T>(MessageType type, T dto)
    {
        return new NetworkMessage
        {
            Type = type,
            Payload = JsonConvert.SerializeObject(dto)
        };
    }
    
    // Hàm lấy DTO từ payload
    public T GetPayload<T>()
    {
        return JsonConvert.DeserializeObject<T>(Payload);
    }
}

// Enum các loại message
public enum MessageType
{
    // Authentication
    REGISTER,
    LOGIN,
    LOGOUT,
    
    // File Operations
    FILE_UPLOAD_START,
    FILE_CHUNK,
    FILE_UPLOAD_COMPLETE,
    FILE_DOWNLOAD_REQUEST,
    FILE_DOWNLOAD_CHUNK,
    
    // Resume
    RESUME_CHECK,
    RESUME_DATA,
    
    // File Listing
    FILE_LIST_REQUEST,
    FILE_LIST_RESPONSE,
    
    // Sharing
    CREATE_SHARE_CODE,
    DOWNLOAD_SHARED_FILE,
    
    // Connection
    DISCONNECT,
    KEEP_ALIVE
}
```

---

## 6. Luồng gửi/nhận DTO

### 📤 Gửi DTO từ Client

```text
CLIENT                                         SERVER
  │                                              │
  │ 1. Tạo DTO:                                  │
  │    LoginRequestDto dto = new()               │
  │    { Username = "User123",                   │
  │      Password = "abc123" };                  │
  │                                              │
  │ 2. Tạo NetworkMessage:                      │
  │    var msg = NetworkMessage.Create(          │
  │        MessageType.LOGIN, dto);              │
  │                                              │
  │ 3. Serialize thành JSON:                    │
  │    string json = JsonConvert                │
  │        .SerializeObject(msg);               │
  │                                              │
  │ 4. Đóng gói Length-Prefix:                  │
  │    [4 bytes: length][JSON string]            │
  │                                              │
  │ 5. Gửi qua SslStream (TLS):                  │
  │    sslStream.Write(lengthPrefix + json)      │
  │══════════════════════════════════════════════►│
  │                                              │
  │                              6. Nhận raw bytes│
  │                              7. Đọc length   │
  │                              8. Đọc JSON     │
  │                              9. Deserialize  │
  │                                 NetworkMessage│
  │                                              │
  │                              10. Xác định type│
  │                                  Type = LOGIN│
  │                                              │
  │                              11. Lấy DTO:   │
  │                                  var loginDto│
  │                                  = msg       │
  │                                  .GetPayload<│
  │                                   LoginReqDto│
  │                                   >()        │
  │                                              │
  │                              12. Xử lý login │
  │                                  AuthService.│
  │                                  Login(dto)  │
  │                                              │
```

### 📥 Nhận và xử lý ở Server

```csharp
// Server xử lý message
private async Task ProcessMessageAsync(NetworkMessage msg)
{
    switch (msg.Type)
    {
        case MessageType.LOGIN:
            var loginDto = msg.GetPayload<LoginRequestDto>();
            var result = await _authService.LoginAsync(
                loginDto.Username, 
                loginDto.Password);
            await SendResponse(result);
            break;
            
        case MessageType.FILE_CHUNK:
            var chunkDto = msg.GetPayload<FileChunkDto>();
            // Giải mã AES chunk
            byte[] decrypted = AesEncryptionHelper.Decrypt(
                chunkDto.ChunkData, _sessionKey, _iv);
            // Ghi vào file
            await _fileService.WriteChunkAsync(chunkDto, decrypted);
            break;
            
        case MessageType.RESUME_CHECK:
            var resumeDto = msg.GetPayload<ResumeCheckRequestDto>();
            var state = await _db.CheckResumeAsync(
                currentUser, resumeDto.FileName);
            var response = new ResumeCheckResponseDto
            {
                CanResume = state != null,
                ReceivedChunks = state?.ReceivedChunks ?? 0
            };
            await SendResponse(response);
            break;
    }
}
```

---

## 7. Code mẫu - Gửi và nhận DTO

### 📤 Client gửi Login request

```csharp
// File: FileTransfer.Client/Networking/TcpClientService.cs

public async Task<bool> LoginAsync(string username, string password)
{
    try
    {
        // 1. Tạo DTO
        var loginDto = new LoginRequestDto
        {
            Username = username,
            Password = password
        };
        
        // 2. Tạo NetworkMessage
        var msg = NetworkMessage.Create(MessageType.LOGIN, loginDto);
        
        // 3. Gửi qua sslStream (mTLS)
        await _sslStream.WriteMessageAsync(msg);
        
        // 4. Nhận response
        var response = await _sslStream.ReadMessageAsync();
        var result = response.GetPayload<BaseResponseDto>();
        
        return result.Success;
    }
    catch (Exception ex)
    {
        Log($"Login failed: {ex.Message}");
        return false;
    }
}
```

### 📥 Server nhận và xử lý

```csharp
// File: FileTransfer.Server/Networking/TcpServer.cs

private async Task HandleClientCommandsAsync(SslStream sslStream)
{
    while (_isConnected)
    {
        // 1. Đọc message
        var msg = await sslStream.ReadMessageAsync();
        
        // 2. Xác định loại
        switch (msg.Type)
        {
            case MessageType.LOGIN:
                var login = msg.GetPayload<LoginRequestDto>();
                
                // 3. Validate input
                if (string.IsNullOrWhiteSpace(login.Username))
                {
                    await SendError("Username required");
                    break;
                }
                
                // 4. Xử lý business logic
                var user = await _authService.LoginAsync(
                    login.Username, login.Password);
                
                // 5. Trả response
                var response = new BaseResponseDto
                {
                    Success = user != null,
                    Message = user != null ? "OK" : "Sai mật khẩu"
                };
                
                var responseMsg = NetworkMessage.Create(
                    MessageType.LOGIN_RESPONSE, response);
                await sslStream.WriteMessageAsync(responseMsg);
                break;
        }
    }
}
```

---

## 8. Nếu không dùng DTO thì sao?

### 🚫 Kịch bản 1: Gửi dữ liệu không cấu trúc

```text
Client gửi: "login User123 abc123"
Server: Parse string → Có thể sai format → Lỗi

Client gửi: "login User123"
Server: Thiếu password → Không biết xử lý thế nào
```

### 🚫 Kịch bản 2: Gửi object trực tiếp từ DB

```csharp
// SAI - Gửi thẳng Entity (đối tượng DB) qua mạng
public class User  // Entity từ EF Core
{
    public int UserId { get; set; }
    public string Username { get; set; }
    public string PasswordHash { get; set; }  // Lộ BCrypt hash!
    public DateTime CreatedAt { get; set; }
    public List<File> Files { get; set; }     // Cả files của user!
}

// Gửi User object qua mạng → Lộ password hash, lộ files!
```

### 🚫 Kịch bản 3: Gửi query SQL trực tiếp

```text
Client gửi: "SELECT * FROM Users"
Server chạy: OK, trả về toàn bộ users (kể cả password hash)

Client gửi: "DROP TABLE Users"
Server chạy: Bye bye database!
```

### ✅ DTO giải quyết tất cả:

```csharp
// ĐÚNG - DTO chỉ chứa những gì cần thiết
public class LoginRequestDto
{
    public string Username { get; set; }  // Chỉ tên đăng nhập
    public string Password { get; set; }  // Chỉ mật khẩu
    // KHÔNG có: UserId, PasswordHash, CreatedAt, Files
    // KHÔNG có: "DROP TABLE", "SELECT *"
}
```

---

## 9. Common Mistakes

### ❌ Lỗi 1: DTO chứa quá nhiều thông tin

```csharp
// SAI - DTO chứa cả password hash!
public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; }
    public string PasswordHash { get; set; }  // ❌ KHÔNG!!!
}

// ĐÚNG - Chỉ chứa thông tin cần thiết
public class UserInfoDto
{
    public string Username { get; set; }  // ✅ Chỉ tên
    public DateTime CreatedAt { get; set; } // ✅ Ngày tạo
}
```

### ❌ Lỗi 2: Không validate DTO trước khi xử lý

```csharp
// SAI - Không kiểm tra
public async Task HandleLogin(LoginRequestDto dto)
{
    // DTO có thể null! Username có thể rỗng!
    var user = await _db.Users.FindAsync(dto.Username); // Crash!
}

// ĐÚNG - Validate trước
public async Task HandleLogin(LoginRequestDto dto)
{
    if (dto == null || string.IsNullOrWhiteSpace(dto.Username))
    {
        await SendError("Invalid request");
        return;
    }
    // Xử lý tiếp...
}
```

### ❌ Lỗi 3: Gửi Entity thay vì DTO

```csharp
// SAI - Gửi entity trực tiếp
public class FileTransferState  // Entity
{
    public int Id { get; set; }
    public int UserId { get; set; }  // Client biết UserId của người khác!
    public string FileName { get; set; }
    public string FilePath { get; set; }  // Lộ đường dẫn server!
}

// ĐÚNG - Tạo DTO riêng
public class FileInfoDto  // DTO
{
    public string FileId { get; set; }
    public string FileName { get; set; }
    public long FileSize { get; set; }
    // KHÔNG có: Id, UserId, FilePath
}
```

### ❌ Lỗi 4: Không dùng MessageType

```csharp
// SAI - Dùng string cho type
public class NetworkMessage
{
    public string Type { get; set; }  // "login", "LOGIN", "Login" → Dễ sai!
    public string Payload { get; set; }
}

// ĐÚNG - Dùng enum
public class NetworkMessage
{
    public MessageType Type { get; set; }  // Chỉ được chọn từ enum
    public string Payload { get; set; }
}

// Lợi ích:
// - Không sai chính tả
// - IDE gợi ý
// - Dễ dàng switch-case
// - Compiler kiểm tra
```

---

## 10. Tổng kết

### ✅ Bạn đã học được:

1. **DTO là gì**: Vật chứa dữ liệu có cấu trúc
2. **Tại sao DTO an toàn**: Hạn chế client chỉ gửi được dữ liệu cho phép
3. **Các DTO trong project**: Login, Upload, Download, Resume, Share
4. **NetworkMessage**: Đóng gói DTO + MessageType
5. **Luồng gửi/nhận**: Client tạo → Serialize → Gửi TCP → Server nhận → Deserialize → Xử lý
6. **Nếu không dùng DTO**: SQL Injection, lộ dữ liệu, crash

### 📊 Bảng so sánh

| Không DTO | Có DTO |
|-----------|--------|
| Gửi string tự do | Gửi struct cố định |
| Server không biết xử lý gì | Server dùng MessageType để xử lý |
| Có thể gửi SQL độc hại | Chỉ gửi được property trong DTO |
| Không validate được | Validate dễ dàng |
| Lộ Entity structure | Ẩn chi tiết implementation |

### 🎯 Tiếp theo

Đọc **[12_ProjectStructure.md](12_ProjectStructure.md)** để hiểu cấu trúc code của project.

### 💡 Ghi nhớ

> **DTO là HỢP ĐỒNG giữa Client và Server.**
> Client chỉ được gửi những gì trong hợp đồng.
> Server chỉ xử lý những gì trong hợp đồng.
> Cả 2 đều an toàn vì có hợp đồng rõ ràng.