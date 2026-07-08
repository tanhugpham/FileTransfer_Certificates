# 🗄️ 07 - Database Architecture

## Tại sao Client không được kết nối Database? Và Database hoạt động thế nào?

---

## 📋 MỤC LỤC

- [1. Tổng quan Database](#1-tổng-quan-database)
- [2. Entity Relationship Diagram](#2-entity-relationship-diagram)
- [3. Các bảng trong database](#3-các-bảng-trong-database)
- [4. Server-only Database Access](#4-server-only-database-access)
- [5. Tại sao Client không được truy cập Database?](#5-tại-sao-client-không-được-truy-cập-database)
- [6. Nếu client được truy cập DB thì sao?](#6-nếu-client-được-truy-cập-db-thì-sao)
- [7. Các truy vấn chính](#7-các-truy-vấn-chính)
- [8. Bảo mật Database](#8-bảo-mật-database)
- [9. Common Mistakes](#9-common-mistakes)
- [10. Tổng kết](#10-tổng-kết)

---

## 1. Tổng quan Database

### 🎯 Mục đích

Database lưu trữ:
- **User accounts**: Tên đăng nhập, password hash
- **Sessions**: Ai đang online
- **Files**: File nào của ai, kích thước, trạng thái
- **Transfer History**: Lịch sử upload/download
- **File Transfer States**: Trạng thái để resume

### 🏛️ Công nghệ

| Thành phần | Công nghệ |
|-----------|-----------|
| **DBMS** | MySQL |
| **ORM** | Entity Framework Core |
| **Kết nối** | Chỉ Server mới được kết nối |
| **Port** | 3306 (mặc định MySQL) |

---

## 2. Entity Relationship Diagram

### 📋 Sơ đồ quan hệ

```text
┌─────────────────────────────┐
│          USERS              │
├─────────────────────────────┤
│ PK │ UserId (int)          │
│    │ Username (string)     │
│    │ PasswordHash (string) │
│    │ CreatedAt (datetime)  │
│    │ StoragePath (string)  │
└────────────┬────────────────┘
             │ 1
             │
             │ *
┌────────────▼────────────────┐
│      CLIENT_SESSIONS        │
├─────────────────────────────┤
│ PK │ SessionId (int)        │
│ FK │ UserId (int)           │
│    │ ClientIp (string)      │
│    │ ConnectedAt (datetime) │
│    │ IsOnline (bool)        │
│    │ DisconnectedAt (?)     │
└────────────┬────────────────┘
             │
             │
┌────────────▼────────────────┐
│      FILES / TRANSFER       │
├─────────────────────────────┤
│ PK │ FileId (int)           │
│ FK │ UserId (int)           │
│    │ FileName (string)      │
│    │ FileSize (long)        │
│    │ FilePath (string)      │
│    │ Status (string)        │
│    │ UploadedAt (datetime)  │
└────────────┬────────────────┘
             │
             │
┌────────────▼────────────────┐
│   FILE_TRANSFER_STATES      │  ← Dùng cho Resume
├─────────────────────────────┤
│ PK │ Id (int)               │
│ FK │ FileId (int)           │
│    │ UserId (int)           │
│    │ TotalChunks (int)      │
│    │ ReceivedChunks (int)   │
│    │ CurrentBytes (long)    │
│    │ Status (string)        │
└────────────┬────────────────┘
             │
             │
┌────────────▼────────────────┐
│   TRANSFER_HISTORIES        │
├─────────────────────────────┤
│ PK │ Id (int)               │
│ FK │ UserId (int)           │
│    │ FileName (string)      │
│    │ FileSize (long)        │
│    │ TransferType (string)  │ ← Upload/Download
│    │ StartedAt (datetime)   │
│    │ CompletedAt (datetime) │
│    │ Status (string)        │
└─────────────────────────────┘
```

---

## 3. Các bảng trong database

### 👤 Bảng Users

```sql
CREATE TABLE Users (
    UserId INT PRIMARY KEY AUTO_INCREMENT,
    Username NVARCHAR(50) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE(),
    StoragePath NVARCHAR(255)
);
```

**Ví dụ dữ liệu:**

| UserId | Username | PasswordHash | CreatedAt |
|--------|----------|--------------|-----------|
| 1 | admin | $2a$11$K4YfGq1e3Bg... | 2024-01-01 |
| 2 | user1 | $2a$11$8JkLmN2oP... | 2024-01-15 |
| 3 | user2 | $2a$11$3DeFgH5iJ... | 2024-02-01 |

> **Lưu ý**: PasswordHash là BCrypt hash, KHÔNG phải password thật!

### 📋 Bảng ClientSessions

```sql
CREATE TABLE ClientSessions (
    SessionId INT PRIMARY KEY AUTO_INCREMENT,
    UserId INT REFERENCES Users(UserId),
    ClientIp NVARCHAR(50),
    ConnectedAt DATETIME DEFAULT GETDATE(),
    IsOnline BIT DEFAULT 1,
    DisconnectedAt DATETIME NULL
);
```

| SessionId | UserId | ClientIp | ConnectedAt | IsOnline |
|-----------|--------|----------|-------------|----------|
| 1 | 1 | 192.168.1.50 | 2024-01-01 08:00 | 1 |
| 2 | 2 | 192.168.1.51 | 2024-01-01 08:05 | 0 |

### 📁 Bảng Files (TransferStates)

```sql
CREATE TABLE FileTransferStates (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    FileId NVARCHAR(50) NOT NULL,
    UserId INT REFERENCES Users(UserId),
    FileName NVARCHAR(255) NOT NULL,
    FileSize BIGINT NOT NULL,
    TotalChunks INT NOT NULL,
    ReceivedChunks INT DEFAULT 0,
    CurrentBytes BIGINT DEFAULT 0,
    Status NVARCHAR(20) DEFAULT 'Uploading', -- Uploading/Completed/Failed
    CreatedAt DATETIME DEFAULT GETDATE()
);
```

| Id | FileId | UserId | FileName | TotalChunks | ReceivedChunks | Status |
|----|--------|--------|----------|-------------|----------------|--------|
| 1 | "uuid-abc" | 2 | report.pdf | 160 | 160 | Completed |
| 2 | "uuid-xyz" | 2 | bigfile.iso | 8000 | 3200 | Uploading |

> **FileId** dùng UUID (GUID) để tránh trùng lặp.

### 📜 Bảng TransferHistories

```sql
CREATE TABLE TransferHistories (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    UserId INT REFERENCES Users(UserId),
    FileName NVARCHAR(255) NOT NULL,
    FileSize BIGINT NOT NULL,
    TransferType NVARCHAR(20), -- Upload/Download
    StartedAt DATETIME DEFAULT GETDATE(),
    CompletedAt DATETIME,
    Status NVARCHAR(20)
);
```

| Id | UserId | FileName | FileSize | TransferType | Status |
|----|--------|----------|----------|--------------|--------|
| 1 | 2 | report.pdf | 10MB | Upload | Completed |
| 2 | 2 | photo.jpg | 5MB | Download | Completed |

---

## 4. Server-only Database Access

### 🎯 Nguyên tắc

```
┌─────────┐      TCP Socket      ┌─────────┐      EF Core      ┌─────────┐
│ Client  │ ◄──────────────────► │ Server  │ ◄──────────────► │  MySQL  │
│         │     (JSON DTO)       │         │    (ORM Query)    │         │
└─────────┘                      └─────────┘                  └─────────┘
      ❌ Không được                ✅ Được phép                Chỉ phục vụ
      truy cập DB                 truy cập DB                 Server
```

### 🔒 Server là người gác cổng

```text
Client muốn lấy dữ liệu gì → Gửi request đến Server → Server kiểm tra
→ Server query DB → Server trả kết quả đã được lọc

Ví dụ:
  Client: "Cho tôi danh sách file"
  Server: "User là ai? User123" 
  Server: "OK, query DB WHERE UserId=User123"
  Server: "Đây, chỉ file của User123 thôi"
  Client: Nhận kết quả (không thấy file người khác)
```

### 🛡️ Server làm NHỮNG VIỆC NÀY trước khi query

1. **Xác thực mTLS**: Client có certificate hợp lệ?
2. **Xác thực session**: Client đã login?
3. **Phân quyền**: Client có quyền làm việc này?
4. **Validate dữ liệu**: Dữ liệu client gửi có hợp lệ?
5. **Sanitize input**: Chống SQL Injection
6. **Log**: Ghi lại hành vi

---

## 5. Tại sao Client không được truy cập Database?

### 🤔 Câu hỏi lớn

> **"Tại sao không cho client kết nối thẳng database cho nhanh?"**

### 🔐 Lý do 1: Bảo mật - SQL Injection

```text
NẾU client được query DB trực tiếp:

  Client gửi: "SELECT * FROM Users"
  → Lấy được toàn bộ username và password hash!

  Client gửi: "DROP TABLE Users"
  → Xóa sạch database!

  Client gửi: "UPDATE Users SET PasswordHash='abc' WHERE UserId=1"
  → Đổi password của admin!

  Client gửi: "SELECT * FROM FileTransferStates"
  → Xem được file của tất cả user!

NẾU query qua Server:
  Client gửi: { "Type": "LIST_FILES" }
  Server: "User này là ai? User123"
  Server: "OK, chỉ lấy file của User123 thôi"
  Server: WHERE UserId = 123 ✅ (An toàn!)
```

### 🔐 Lý do 2: Connection String bị lộ

```text
NẾU client kết nối DB trực tiếp:
  - Connection string phải có trong client app
  - Hacker decompile app → Lấy connection string
  - Kết nối DB từ xa → Đánh cắp dữ liệu

NẾU chỉ Server kết nối DB:
  - Connection string chỉ có ở Server
  - Client không bao giờ thấy connection string
  - Hacker không thể kết nối DB
```

### 🔐 Lý do 3: Kiểm soát truy cập

```text
Server có thể kiểm tra:
  ✅ Client đã login chưa?
  ✅ Client có quyền xem file này không?
  ✅ Dữ liệu gửi lên có hợp lệ không?
  ✅ Giới hạn số lượng request (rate limiting)

Client trực tiếp:
  ❌ Không thể kiểm tra ai đang query
  ❌ Không thể giới hạn query
  ❌ Không thể log hành vi
```

### 🔐 Lý do 4: Layer of Protection

```text
Thêm 1 lớp = Thêm 1 lớp bảo vệ

  Client → Server → DB
           ↑
    Lớp bảo vệ thứ 3 (sau mTLS và AES)
    
  Nếu hacker phá được mTLS:
    → Vẫn còn Server để kiểm tra
  Nếu hacker phá được Server:
    → Vẫn còn DB password riêng
  Nếu hacker lấy được DB:
    → Password đã hash (BCrypt)
```

---

## 6. Nếu client được truy cập DB thì sao?

### 🚫 Kịch bản thảm họa

```text
Hacker: Decompile file client.exe
        → Tìm thấy connection string
        → "Server=db.example.com;Database=FileTransfer;User=root;Password=123"

Hacker dùng MySQL Workbench:
  → Kết nối thành công!
  → Thấy 5 tables

Hacker chạy:
  SELECT * FROM Users
  → Lấy 1000 username + password hash

Hacker chạy:
  SELECT * FROM FileTransferStates
  → Download toàn bộ file của mọi người

Hacker chạy:
  DROP DATABASE FileTransfer
  → Toàn bộ hệ thống sụp đổ!
```

**Kết luận: KHÔNG BAO GIỜ cho client kết nối DB trực tiếp!**

---

## 7. Các truy vấn chính

### 📝 Server query DB cho từng chức năng

```csharp
// 1. ĐĂNG KÝ
public async Task<bool> RegisterAsync(string username, string password)
{
    // Kiểm tra username đã tồn tại?
    var existing = await _context.Users
        .AnyAsync(u => u.Username == username);
    if (existing) return false;
    
    // Hash password bằng BCrypt
    string hash = BCrypt.HashPassword(password);
    
    // Tạo user mới
    var user = new User 
    { 
        Username = username, 
        PasswordHash = hash,
        CreatedAt = DateTime.UtcNow
    };
    
    _context.Users.Add(user);
    await _context.SaveChangesAsync();
    return true;
}

// 2. ĐĂNG NHẬP
public async Task<User> LoginAsync(string username, string password)
{
    var user = await _context.Users
        .FirstOrDefaultAsync(u => u.Username == username);
    
    if (user == null) return null;
    if (!BCrypt.Verify(password, user.PasswordHash)) return null;
    
    return user;
}

// 3. TẠO FILE RECORD (khi upload)
public async Task<FileTransferState> CreateFileRecordAsync(
    int userId, string fileName, long fileSize, int totalChunks)
{
    var record = new FileTransferState
    {
        FileId = Guid.NewGuid().ToString(),
        UserId = userId,
        FileName = fileName,
        FileSize = fileSize,
        TotalChunks = totalChunks,
        ReceivedChunks = 0,
        Status = "Uploading"
    };
    
    _context.FileTransferStates.Add(record);
    await _context.SaveChangesAsync();
    return record;
}

// 4. UPDATE TIẾN TRÌNH (khi nhận chunk)
public async Task UpdateProgressAsync(string fileId, int chunkIndex)
{
    var record = await _context.FileTransferStates
        .FirstAsync(f => f.FileId == fileId);
    
    record.ReceivedChunks = chunkIndex + 1;
    record.CurrentBytes += 65536; // 64KB per chunk
    
    await _context.SaveChangesAsync();
}

// 5. KIỂM TRA RESUME
public async Task<FileTransferState> CheckResumeAsync(
    int userId, string fileName)
{
    return await _context.FileTransferStates
        .Where(f => f.UserId == userId 
                 && f.FileName == fileName 
                 && f.Status == "Uploading")
        .OrderByDescending(f => f.CreatedAt)
        .FirstOrDefaultAsync();
}
```

---

## 8. Bảo mật Database

### 🛡️ Các biện pháp bảo mật

```text
LỚP 1: MẠNG
  - Database chỉ listen trên localhost (127.0.0.1)
  - Không mở port 3306 ra ngoài Internet
  - Chỉ Server mới có thể kết nối

LỚP 2: XÁC THỰC
  - User/password riêng cho database
  - Không dùng root
  - Tạo user riêng cho app: 'filetransfer_user'

LỚP 3: PHÂN QUYỀN
  GRANT SELECT, INSERT, UPDATE ON FileTransfer.* 
  TO 'filetransfer_user'@'localhost';
  → KHÔNG có DROP, DELETE, ALTER!

LỚP 4: MÃ HÓA
  - Password hash bằng BCrypt
  - Không lưu plaintext password
  - Connection string mã hóa trong config

LỚP 5: ORM (EF Core)
  - Dùng parameterized queries
  - Chống SQL Injection tự động
  - Không dùng raw SQL
```

### 🔑 Cấu hình kết nối

```xml
<!-- App.config (CHỈ TRONG SERVER) -->
<connectionStrings>
    <add name="MySQLConnection" 
         connectionString="Server=localhost;
                           Database=FileTransferDB;
                           User Id=ft_user;
                           Password=Str0ng!Pass;
                           SSL Mode=Required;"
         providerName="MySql.Data.MySqlClient"/>
</connectionStrings>
```

---

## 9. Common Mistakes

### ❌ Lỗi 1: Connection string trong Client

```csharp
// SAI - Connection string trong client code!
public class ClientApp
{
    // Hacker decompile → Lấy được ngay!
    private string connStr = "Server=...;Database=...;User=root;Password=123";
}

// ĐÚNG - Client không bao giờ biết connection string
// Client chỉ gọi API của Server qua TCP
```

### ❌ Lỗi 2: Dùng root cho app

```sql
-- SAI - Dùng root có toàn quyền
CREATE USER 'root'@'%' IDENTIFIED BY '123';

-- ĐÚNG - Tạo user riêng, chỉ quyền tối thiểu
CREATE USER 'ft_user'@'localhost' IDENTIFIED BY 'Str0ng!Pass';
GRANT SELECT, INSERT, UPDATE ON FileTransfer.* TO 'ft_user'@'localhost';
```

### ❌ Lỗi 3: Mở port 3306 ra Internet

```text
SAI:
  - Server: Cài MySQL, mở port 3306
  - Client từ Internet kết nối thẳng đến 3306
  → Bất kỳ ai cũng có thể thử kết nối!

ĐÚNG:
  - Database chỉ listen localhost
  - Chỉ Server app mới kết nối được
  - Client → Server (9000) → DB (3306 local)
```

### ❌ Lỗi 4: Lưu password plaintext

```sql
-- SAI - Lưu password gốc!
INSERT INTO Users (Username, Password) 
VALUES ('admin', 'matkhau123');

-- ĐÚNG - Lưu BCrypt hash!
INSERT INTO Users (Username, PasswordHash) 
VALUES ('admin', '$2a$11$K4YfGq1e3Bg...');
```

---

## 10. Tổng kết

### ✅ Bạn đã học được:

1. **Cấu trúc DB**: Users, Sessions, Files, History
2. **Server-only Access**: Client KHÔNG BAO GIỜ được truy cập DB
3. **4 lý do chính**: SQL Injection, Connection String leak, Access Control, Layer Protection
4. **Các truy vấn chính**: Register, Login, File CRUD, Resume
5. **Bảo mật DB**: 5 lớp bảo vệ
6. **Common Mistakes**: 4 lỗi thường gặp

### 🎯 Tiếp theo

**[08_DTO_Communication.md](08_DTO_Communication.md)** - DTO Communication:
- DTO là gì?
- Tại sao DTO an toàn hơn query trực tiếp?
- Các DTO trong project

### 💡 Ghi nhớ

> **Database là TRÁI TIM của hệ thống.**
> Không bao giờ để client chạm vào trái tim.
> Server là NGƯỜI GÁC CỔNG duy nhất.