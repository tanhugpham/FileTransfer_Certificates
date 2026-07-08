# 🔄 05 - Luồng Hoạt Động Hệ Thống

## Từ lúc bật máy đến lúc truyền file hoàn tất

---

## 📋 MỤC LỤC

- [1. Tổng quan các luồng](#1-tổng-quan-các-luồng)
- [2. Sequence Diagram tổng thể](#2-sequence-diagram-tổng-thể)
- [3. Luồng khởi động hệ thống](#3-luồng-khởi-động-hệ-thống)
- [4. Luồng đăng ký và cấp certificate](#4-luồng-đăng-ký-và-cấp-certificate)
- [5. Luồng kết nối mTLS](#5-luồng-kết-nối-mtls)
- [6. Luồng đăng nhập](#6-luồng-đăng-nhập)
- [7. Luồng upload file](#7-luồng-upload-file)
- [8. Luồng download file](#8-luồng-download-file)
- [9. Luồng resume transfer](#9-luồng-resume-transfer)
- [10. Luồng ngắt kết nối](#10-luồng-ngắt-kết-nối)
- [11. Tổng kết](#11-tổng-kết)

---

## 1. Tổng quan các luồng

### 🎯 Các luồng chính của hệ thống

```text
LUỒNG 1: System Startup
  CA Start → Server Start → Client Start → Ready

LUỒNG 2: Certificate Enrollment
  Client gửi CSR → CA ký cert → Client nhận cert → Setup complete

LUỒNG 3: Connection (mTLS Handshake)
  Client kết nối → Server gửi cert → Client gửi cert → Xác thực → Secure

LUỒNG 4: Authentication (Login)
  Client gửi user/pass → Server kiểm tra DB → Trả kết quả

LUỒNG 5: File Upload
  Client chọn file → Chia chunk → Mã hóa → Gửi từng chunk → Hoàn tất

LUỒNG 6: File Download
  Client chọn file → Yêu cầu server → Server gửi chunk → Ghép file

LUỒNG 7: Resume Transfer
  Mất kết nối → Kiểm tra chunk đã gửi → Gửi tiếp từ chunk dang dở

LUỒNG 8: Disconnection
  Client ngắt → Server cleanup → Đóng kết nối
```

---

## 2. Sequence Diagram tổng thể

### 📋 Toàn bộ hệ thống hoạt động

```text
CA                               Server                        Client
│                                 │                              │
│  ╔══════════════════════════════╪══════════════════════════╗   │
│  ║     PHASE 1: KHỞI TẠO      ║                          ║   │
│  ╚══════════════════════════════╪══════════════════════════╝   │
│                                 │                              │
│  1. Tạo Root CA                 │                              │
│     (RSA 4096, 10 năm)          │                              │
│                                 │                              │
│  2. Sẵn sàng port 9443         │                              │
│◄═══════════════════════════════►│                              │
│    (Server xin cert)            │                              │
│                                 │                              │
│                                 │ 3. Tạo Server Cert          │
│                                 │ 4. Start TCP port 9000      │
│                                 │    (WinForms UI)            │
│                                 │                              │
│                                 │ 5. Kết nối MySQL DB        │
│                                 │ 6. Load dữ liệu            │
│                                 │                              │
│  ╔══════════════════════════════╪══════════════════════════╗   │
│  ║     PHASE 2: CLIENT SETUP   ║                          ║   │
│  ╚══════════════════════════════╪══════════════════════════╝   │
│                                 │                              │
│                                 │                              │ 7. Mở ứng dụng Client
│                                 │                              │    (WPF UI)
│◄════════════════════════════════│══════════════════════════════►│
│  (Client xin cert từ CA)        │                              │
│═════════════════════════════════►│                              │
│  8. CA cấp cert cho Client      │                              │
│═════════════════════════════════►│                              │
│                                 │                              │
│  ╔══════════════════════════════╪══════════════════════════╗   │
│  ║     PHASE 3: KẾT NỐI       ║                          ║   │
│  ╚══════════════════════════════╪══════════════════════════╝   │
│                                 │                              │
│                                 │◄══════════════════════════════│
│                                 │ 9. mTLS Handshake           │
│                                 │ 10. Xác thực lẫn nhau       │
│                                 │                              │
│                                 │◄══════════════════════════════│
│                                 │ 11. Gửi Login Request       │
│                                 │                              │
│                                 │ 12. Kiểm tra DB             │
│                                 │ 13. Trả kết quả login       │
│                                 │══════════════════════════════►│
│                                 │                              │
│  ╔══════════════════════════════╪══════════════════════════╗   │
│  ║     PHASE 4: TRUYỀN FILE   ║                          ║   │
│  ╚══════════════════════════════╪══════════════════════════╝   │
│                                 │                              │
│                                 │◄══════════════════════════════│
│                                 │ 14. Upload request           │
│                                 │ 15. Tạo file record (DB)    │
│                                 │══════════════════════════════►│
│                                 │ 16. Ready to receive         │
│                                 │                              │
│                                 │◄══════════════════════════════│
│                                 │ 17. Chunk_1 (AES encrypted)  │
│                                 │ 18. Chunk_2 (AES encrypted)  │
│                                 │ 19. ...                      │
│                                 │ 20. Chunk_N (last chunk)     │
│                                 │                              │
│                                 │ 21. Update DB (complete)    │
│                                 │══════════════════════════════►│
│                                 │ 22. Success response         │
│                                 │                              │
│  ╔══════════════════════════════╪══════════════════════════╗   │
│  ║     PHASE 5: KẾT THÚC      ║                          ║   │
│  ╚══════════════════════════════╪══════════════════════════╝   │
│                                 │                              │
│                                 │◄══════════════════════════════│
│                                 │ 23. Disconnect request       │
│                                 │ 24. Cleanup session          │
│                                 │ 25. Đóng kết nối             │
│                                 │                              │
```

---

## 3. Luồng khởi động hệ thống

### 🚀 Thứ tự khởi động

**QUAN TRỌNG**: Phải khởi động theo thứ tự: CA → Server → Client

```text
BƯỚC 1: CA SERVER (Port 9443)
┌─────────────────────────────────────────────────────────────┐
│  [12:00:00] ═══════════════════════════════════════════════ │
│  [12:00:00]  FileTransfer Dynamic Certificate Authority    │
│  [12:00:00] ═══════════════════════════════════════════════ │
│  [12:00:01] CA: Loading existing Root CA...                │
│  [12:00:01] CA: Root CA loaded successfully                │
│  [12:00:01]   Subject: CN=FileTransfer Root CA             │
│  [12:00:01]   Valid until: 2034-01-01                      │
│  [12:00:01]   Key: RSA 4096                                │
│  [12:00:01] CA: Repository loaded: 5 certificates issued   │
│  [12:00:02] CA: Server started on port 9443                │
└─────────────────────────────────────────────────────────────┘

BƯỚC 2: SERVER (Port 9000)
┌─────────────────────────────────────────────────────────────┐
│  [12:00:05] ═══════════════════════════════════════════════ │
│  [12:00:05]  FileTransfer Server starting...               │
│  [12:00:05] ═══════════════════════════════════════════════ │
│  [12:00:06] Server: Loading server certificate...           │
│  [12:00:06] Server: ✅ Server cert valid                   │
│  [12:00:06] Server: Connecting to MySQL...                 │
│  [12:00:07] Server: ✅ Database connected                  │
│  [12:00:07] Server: TCP listener started on port 9000      │
│  [12:00:07] Server: Waiting for clients...                 │
└─────────────────────────────────────────────────────────────┘

BƯỚC 3: CLIENT (UI)
┌─────────────────────────────────────────────────────────────┐
│  [12:00:10] Client application started                      │
│  [12:00:10] Client: Loading client certificate...            │
│  [12:00:10] Client: ✅ Client cert loaded                   │
│  [12:00:10] Client: UI ready, waiting for user input        │
│                                                              │
│  ╔══════════════════════════════════════════════╗            │
│  ║      FILETRANSFER CLIENT                    ║            │
│  ║                                              ║            │
│  ║  Server IP: [192.168.1.100    ]              ║            │
│  ║  Port:      [9000             ]              ║            │
│  ║                                              ║            │
│  ║  [   KẾT NỐI   ]                            ║            │
│  ╚══════════════════════════════════════════════╝            │
└─────────────────────────────────────────────────────────────┘
```

---

## 4. Luồng đăng ký và cấp certificate

### 📝 Chi tiết từng bước

```text
CLIENT                              CA SERVER
  │                                   │
  │ === LẦN ĐẦU TIÊN CHẠY ===       │
  │                                   │
  │ 1. Client tự tạo RSA key pair    │
  │    - Public Key                   │
  │    - Private Key (giữ bí mật)    │
  │                                   │
  │ 2. Client tạo CSR                │
  │    (Certificate Signing Request) │
  │    {                              │
  │      "CommonName": "User123",    │
  │      "Organization": "FileTrans",│
  │      "EntityType": "client",     │
  │      "PublicKey": "[2048-bit]",  │
  │      "DnsNames": ["localhost"],  │
  │      "IpAddresses": []           │
  │    }                             │
  │                                   │
  │═════════════════════════════════►│
  │                                   │
  │                                   │ 3. CA nhận CSR
  │                                   │ 4. Validate:
  │                                   │    - Public key có hợp lệ?
  │                                   │    - Thông tin có đủ?
  │                                   │
  │                                   │ 5. Tạo certificate mới:
  │                                   │    - Subject: CN=User123
  │                                   │    - Issuer: FileTransfer Root CA
  │                                   │    - PublicKey: từ CSR
  │                                   │    - Ký bằng Root CA Private Key
  │                                   │    - Thêm extensions:
  │                                   │      • Client Authentication
  │                                   │      • Digital Signature
  │                                   │      • SAN: localhost
  │                                   │
  │                                   │ 6. Lưu vào repository
  │                                   │
  │◄═════════════════════════════════│
  │  {                                │
  │    "Success": true,              │
  │    "Certificate": [DER bytes],   │
  │    "CACertificate": [DER bytes], │
  │    "Serial": "4A8B9C1D...",      │
  │    "Expiry": "2025-01-01"        │
  │  }                                │
  │                                   │
  │ 7. Client lưu certificate        │
  │ 8. Client lưu CA certificate     │
  │ 9. Cài CA cert vào Trusted Store │
  │                                   │
  │ === SẴN SÀNG KẾT NỐI ===        │
```

---

## 5. Luồng kết nối mTLS

### 🤝 Chi tiết bắt tay

```text
⏱️  TIME: ~300ms - 1s (tùy mạng)

CLIENT (IP:192.168.1.50)          SERVER (IP:192.168.1.100:9000)
  │                                   │
  │=== GIAI ĐOẠN 1: TCP ===         │
  │                                   │
  │─[SYN]──────────────────────────►│  Client gửi SYN
  │◄─[SYN+ACK]──────────────────────│  Server trả lời
  │─[ACK]──────────────────────────►│  Bắt tay TCP hoàn tất
  │                                   │
  │=== GIAI ĐOẠN 2: TLS ===        │
  │                                   │
  │─[ClientHello]──────────────────►│  - TLS 1.2
  │  Version: TLS 1.2               │  - Cipher suites
  │  Ciphers: AES-256, ChaCha20     │  - Random: 0x4A3F...
  │  Random: 0x8B2D...              │
  │                                   │
  │◄─[ServerHello]──────────────────│
  │  Version: TLS 1.2               │  - Chọn TLS 1.2
  │  Cipher: AES-256-GCM            │  - Chọn AES-256-GCM
  │  Random: 0xC1E4...              │  - Random của Server
  │                                   │
  │◄─[Certificate]──────────────────│  - Server gửi cert
  │  CN=TransferServer              │    CN=TransferServer
  │  Issuer=FileTransfer Root CA    │    Do CA ký
  │                                   │
  │◄─[CertificateRequest]───────────│  - Server yêu cầu client cert
  │  "Hãy gửi cert của bạn"         │    (Đây là mTLS!)
  │                                   │
  │◄─[ServerHelloDone]──────────────│
  │                                   │
  │─[Certificate]───────────────────►│  - Client gửi cert
  │  CN=Client_User123              │    CN=Client_User123
  │  Issuer=FileTransfer Root CA    │
  │                                   │
  │─[ClientKeyExchange]─────────────►│  - PMS mã hóa bằng
  │  [Encrypted PreMasterSecret]    │    Server Public Key
  │                                   │
  │─[CertificateVerify]─────────────►│  - Chứng minh Client
  │  [Signed handshake messages]    │    có Private Key
  │                                   │
  │─[ChangeCipherSpec]──────────────►│
  │─[Finished]──────────────────────►│
  │                                   │
  │◄─[ChangeCipherSpec]──────────────│
  │◄─[Finished]─────────────────────│
  │                                   │
  │=== ✅ KẾT NỐI AN TOÀN ===      │
  │  Session Key: AES-256-GCM       │
  │                                   │
  │=== GIAI ĐOẠN 3: DỮ LIỆU ===   │
  │                                   │
  │─[Application Data]──────────────►│  Dữ liệu thật
  │  (JSON DTO đã mã hóa TLS)       │  (TLS đã mã hóa)
  │                                   │
```

### 📝 Log kết nối mTLS thành công

```text
Server Log:
────────────
[12:05:15] INFO: New TCP connection from 192.168.1.50:54321
[12:05:15] INFO: Starting TLS handshake...
[12:05:15] DEBUG: TLS version selected: TLS 1.2
[12:05:15] DEBUG: Cipher suite: TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384
[12:05:15] INFO: Sending server certificate
[12:05:15] INFO: Requesting client certificate
[12:05:15] INFO: Received client certificate:
         Subject: CN=Client_User123, O=FileTransfer
         Issuer: CN=FileTransfer Root CA, O=FileTransfer
         Valid: 2024-01-01 → 2025-01-01
[12:05:15] INFO: Building certificate chain...
[12:05:15] INFO: ✅ Chain built successfully (Root CA trusted)
[12:05:15] INFO: ✅ Client certificate VALID
[12:05:15] INFO: TLS handshake complete
[12:05:15] INFO: Client identified via mTLS: User123

Client Log:
────────────
[12:05:15] INFO: Connecting to server 192.168.1.100:9000
[12:05:15] INFO: TCP connected
[12:05:15] INFO: Starting TLS handshake...
[12:05:15] INFO: Received server certificate:
         Subject: CN=TransferServer, O=FileTransfer
[12:05:15] INFO: ✅ Server certificate VALID
[12:05:15] INFO: Sending client certificate
[12:05:15] INFO: TLS handshake complete
[12:05:15] INFO: ✅ Connected securely to server
```

---

## 6. Luồng đăng nhập

### 🔐 Chi tiết

```text
Client (User123)                   Server                       MySQL
  │                                  │                           │
  │ 1. JSON Login Request            │                           │
  │    {                              │                           │
  │      "Type": "LOGIN",           │                           │
  │      "Username": "User123",     │                           │
  │      "Password": "abc123"       │                           │
  │    }                             │                           │
  │═══════════════════════════════►  │                           │
  │                                  │                           │
  │                                  │ 2. Tìm user trong DB     │
  │                                  │══════════════════════════►│
  │                                  │ SELECT * FROM Users      │
  │                                  │ WHERE Username='User123' │
  │                                  │◄══════════════════════════│
  │                                  │ 3. User tìm thấy         │
  │                                  │                           │
  │                                  │ 4. Verify password       │
  │                                  │    BCrypt.Verify(         │
  │                                  │      "abc123",           │
  │                                  │      storedHash)         │
  │                                  │                           │
  │                                  │ 5. ✅ Password đúng      │
  │                                  │                           │
  │                                  │ 6. Tạo session           │
  │                                  │    INSERT INTO Sessions  │
  │                                  │══════════════════════════►│
  │                                  │                           │
  │ 7. Login success                 │                           │
  │◄═══════════════════════════════  │                           │
  │    {                              │                           │
  │      "Success": true,            │                           │
  │      "Message": "Đăng nhập      │                           │
  │                   thành công"    │                           │
  │    }                             │                           │
  │                                  │                           │
```

### 📝 Log đăng nhập

```text
Server Log:
────────────
[12:05:16] INFO: Processing LOGIN request from User123
[12:05:16] INFO: User 'User123' found in database
[12:05:16] INFO: Password verification: ✅ SUCCESS
[12:05:16] INFO: Session created for User123
[12:05:16] INFO: Login successful for User123
```

---

## 7. Luồng upload file

### 📤 Chi tiết từng bước

```text
Client (User123)                   Server                       MySQL
  │                                  │                           │
  │=== BƯỚC 1: KHỞI TẠO ===      │                           │
  │                                  │                           │
  │ 1. User chọn file qua UI       │                           │
  │    File: "report.pdf"          │                           │
  │    Size: 10 MB (10,485,760 B)  │                           │
  │                                  │                           │
  │ 2. Gửi Upload request           │                           │
  │    {                              │                           │
  │      "Type": "FILE_START",      │                           │
  │      "FileName": "report.pdf",  │                           │
  │      "FileSize": 10485760,      │                           │
  │      "TotalChunks": 160         │                           │
  │    }                             │                           │
  │═══════════════════════════════►  │                           │
  │                                  │                           │
  │                                  │ 3. Tạo file record      │
  │                                  │══════════════════════════►│
  │                                  │ INSERT INTO Files        │
  │                                  │ (User, Name, Size,       │
  │                                  │  Status='Uploading')     │
  │                                  │◄══════════════════════════│
  │                                  │ 4. FileId = 42          │
  │                                  │                           │
  │ 5. Ready to receive              │                           │
  │◄═══════════════════════════════  │                           │
  │    { "FileId": 42 }             │                           │
  │                                  │                           │
  │=== BƯỚC 2: TRUYỀN CHUNK ===   │                           │
  │                                  │                           │
  │ 6. Đọc chunk 1 (64KB)           │                           │
  │ 7. Mã hóa AES chunk 1          │                           │
  │                                  │                           │
  │ 8. Gửi chunk 1                   │                           │
  │    {                              │                           │
  │      "Type": "FILE_CHUNK",      │                           │
  │      "FileId": 42,              │                           │
  │      "ChunkIndex": 0,           │                           │
  │      "Data": [AES encrypted],   │                           │
  │      "IsLastChunk": false       │                           │
  │    }                             │                           │
  │═══════════════════════════════►  │                           │
  │                                  │                           │
  │                                  │ 9. Giải mã AES chunk 1  │
  │                                  │ 10. Ghi vào file tạm    │
  │                                  │ 11. Trả ACK             │
  │◄═══════════════════════════════  │                           │
  │    { "Status": "OK" }           │                           │
  │                                  │                           │
  │ 12. Lặp lại cho chunk 2..160   │                           │
  │═══════════════════════...══════►│                           │
  │                                  │                           │
  │=== BƯỚC 3: HOÀN TẤT ===      │                           │
  │                                  │                           │
  │ 13. Gửi chunk cuối              │                           │
  │    {                              │                           │
  │      "Type": "FILE_CHUNK",      │                           │
  │      "FileId": 42,              │                           │
  │      "ChunkIndex": 159,         │                           │
  │      "IsLastChunk": true        │                           │
  │    }                             │                           │
  │═══════════════════════════════►  │                           │
  │                                  │                           │
  │                                  │ 14. Đóng file            │
  │                                  │ 15. Update DB           │
  │                                  │    Status='Completed'    │
  │                                  │══════════════════════════►│
  │                                  │                           │
  │ 16. Upload complete              │                           │
  │◄═══════════════════════════════  │                           │
  │    {                              │                           │
  │      "Success": true,            │                           │
  │      "Message": "Upload         │                           │
  │                   hoàn tất"      │                           │
  │    }                             │                           │
  │                                  │                           │
```

### 📝 Log upload

```text
[12:05:17] INFO: User123 starting upload: report.pdf (10MB)
[12:05:17] INFO: File record created: FileId=42
[12:05:17] INFO: Total chunks: 160 (64KB each)

[12:05:17] DEBUG: Received chunk 0/160 (0%) - 64KB
[12:05:17] DEBUG: AES decrypted chunk 0 - 64KB written
[12:05:18] DEBUG: Received chunk 1/160 (0.6%) - 64KB
[12:05:18] DEBUG: AES decrypted chunk 1 - 64KB written
...
[12:05:35] DEBUG: Received chunk 80/160 (50%) - 64KB
...
[12:05:52] DEBUG: Received chunk 159/160 (100%) - LAST CHUNK
[12:05:52] INFO: File upload complete: report.pdf (10MB, 160 chunks)
[12:05:52] INFO: DB updated: FileId=42 Status=Completed
[12:05:52] INFO: User123 upload completed in 35 seconds
```

---

## 8. Luồng download file

### 📥 Chi tiết

```text
Client                           Server                        MySQL
  │                                 │                            │
  │=== BƯỚC 1: XEM DANH SÁCH === │                            │
  │                                 │                            │
  │ 1. Request file list            │                            │
  │══════════════════════════════► │                            │
  │                                 │ 2. Query files for user   │
  │                                 │══════════════════════════►│
  │                                 │◄══════════════════════════│
  │ 3. Nhận danh sách file          │                            │
  │◄══════════════════════════════ │                            │
  │ [                              │                            │
  │   { "Id":42, "Name":"report.pdf",                           │
  │     "Size":10485760, "Date":"..." },                        │
  │   { "Id":41, "Name":"photo.jpg", ... }                     │
  │ ]                              │                            │
  │                                 │                            │
  │=== BƯỚC 2: TẢI FILE =========│                            │
  │                                 │                            │
  │ 4. Chọn file Id=42             │                            │
  │    {                            │                            │
  │      "Type": "DOWNLOAD",       │                            │
  │      "FileId": 42              │                            │
  │    }                            │                            │
  │══════════════════════════════► │                            │
  │                                 │ 5. Kiểm tra quyền        │
  │                                 │ 6. Mở file để đọc        │
  │                                 │                            │
  │=== VÒNG LẶP GỬI CHUNK =======│                            │
  │                                 │                            │
  │ 7. Đọc chunk 0, mã hóa AES    │                            │
  │◄══════════════════════════════ │                            │
  │ 8. Giải mã AES, ghi file      │                            │
  │ 9. ACK chunk received          │                            │
  │══════════════════════════════► │                            │
  │                                 │                            │
  │ (Lặp lại cho đến hết file)    │                            │
  │                                 │                            │
  │=== BƯỚC 3: HOÀN TẤT =========│                            │
  │                                 │                            │
  │ 10. Ghi log download           │                            │
  │                                 │══════════════════════════►│
  │ 11. Thông báo hoàn tất         │                            │
  │◄══════════════════════════════ │                            │
```

---

## 9. Luồng resume transfer

### ⏯️ Khi mất kết nối

```text
TÌNH HUỐNG: 
  User đang upload file 500MB, đã gửi được 200MB thì mất wifi!

┌────────────────────────────────────────────────────────────────┐
│  BÌNH THƯỜNG (KHÔNG CÓ RESUME):                               │
│   - Upload 200MB → Mất kết nối → Upload lại từ đầu           │
│   - Mất thêm 500MB thời gian! (tổng 700MB)                   │
│                                                                │
│  VỚI RESUME (CÓ TRONG PROJECT):                               │
│   - Upload 200MB → Mất kết nối → Kết nối lại                 │
│   - Server: "Bạn đã gửi 3200 chunks rồi"                     │
│   - Client: "OK, gửi tiếp từ chunk 3201"                    │
│   - Upload thêm 300MB → Hoàn tất                             │
│   - Tiết kiệm 200MB thời gian!                               │
└────────────────────────────────────────────────────────────────┘
```

### 📋 Chi tiết luồng Resume

```text
Client (Reconnecting)              Server                       MySQL
  │                                  │                           │
  │=== BƯỚC 1: KẾT NỐI LẠI ====  │                           │
  │                                  │                           │
  │ 1. mTLS Handshake lại           │                           │
  │═══════════════════════════════► │                           │
  │ 2. Đăng nhập lại                │                           │
  │═══════════════════════════════► │                           │
  │                                  │                           │
  │=== BƯỚC 2: KIỂM TRA RESUME == │                           │
  │                                  │                           │
  │ 3. Kiểm tra file đang dang dở  │                           │
  │    {                              │                           │
  │      "Type": "RESUME_CHECK",    │                           │
  │      "FileName": "bigfile.iso", │                           │
  │      "FileSize": 524288000      │                           │
  │    }                             │                           │
  │═══════════════════════════════►  │                           │
  │                                  │ 4. Tìm file trong DB    │
  │                                  │    FileName + User       │
  │                                  │══════════════════════════►│
  │                                  │◄══════════════════════════│
  │                                  │ 5. File tìm thấy         │
  │                                  │    Status='Uploading'    │
  │                                  │    ChunksReceived=3200   │
  │                                  │                           │
  │ 6. Trả thông tin resume          │                           │
  │◄═══════════════════════════════  │                           │
  │    {                              │                           │
  │      "CanResume": true,         │                           │
  │      "FileId": 50,              │                           │
  │      "ReceivedChunks": 3200,    │                           │
  │      "TotalChunks": 8000        │                           │
  │    }                             │                           │
  │                                  │                           │
  │=== BƯỚC 3: TIẾP TỤC GỬI ===== │                           │
  │                                  │                           │
  │ 7. Gửi từ chunk 3201            │                           │
  │    { "ChunkIndex": 3201 }       │                           │
  │═══════════════════════════════►  │                           │
  │ 8. Gửi chunk 3202, 3203...     │                           │
  │═══════════════════════...══════►│                           │
  │                                  │                           │
  │=== BƯỚC 4: HOÀN TẤT ========= │                           │
  │                                  │                           │
  │ 9. Gửi chunk cuối (7999)        │                           │
  │═══════════════════════════════►  │                           │
  │                                  │ 10. Đánh dấu Completed  │
  │                                  │══════════════════════════►│
```

---

## 10. Luồng ngắt kết nối

### 🔌 Khi user thoát

```text
Client                           Server                        MySQL
  │                                 │                            │
  │ 1. User nhấn Disconnect        │                            │
  │                                 │                            │
  │ 2. Gửi Disconnect message      │                            │
  │    { "Type": "DISCONNECT" }   │                            │
  │══════════════════════════════► │                            │
  │                                 │                            │
  │                                 │ 3. Đóng socket gracefully │
  │                                 │ 4. Cleanup session        │
  │                                 │ 5. Update DB: IsOnline=0  │
  │                                 │══════════════════════════►│
  │                                 │                            │
  │ 6. Đóng socket                 │                            │
  │◄══════════════════════════════ │                            │
  │                                 │                            │
  │=== HOẶC MẤT KẾT NỐI ĐỘT NGỘT ===                          │
  │                                 │                            │
  │  [Mất wifi]                     │                            │
  │                                 │  [Timeout 60s]            │
  │                                 │  [Socket exception]       │
  │                                 │                            │
  │                                 │ 1. Phát hiện mất kết nối  │
  │                                 │ 2. Đánh dấu offline       │
  │                                 │ 3. Lưu trạng thái resume  │
  │                                 │ 4. Chờ client kết nối lại│
```

---

## 11. Tổng kết

### 📊 Bảng tổng kết các luồng

| Luồng | Thời gian | Thành phần tham gia | Giao thức |
|-------|-----------|---------------------|-----------|
| Khởi động CA | ~1-2s | CA | - |
| Khởi động Server | ~2-3s | Server, MySQL | TCP |
| Xin cấp certificate | ~1-2s | Client, CA | TCP + JSON |
| Kết nối mTLS | ~300ms-1s | Client, Server | TLS 1.2/1.3 |
| Đăng nhập | ~100ms | Client, Server, MySQL | TCP + JSON |
| Upload (10MB) | ~30-60s | Client, Server, MySQL | TCP + AES |
| Download (10MB) | ~20-40s | Client, Server | TCP + AES |
| Resume | ~5-10s | Client, Server, MySQL | TCP + JSON |

### 🎯 Tiếp theo

Đọc **[06_FileTransferArchitecture.md](06_FileTransferArchitecture.md)** để hiểu kiến trúc truyền file chi tiết.