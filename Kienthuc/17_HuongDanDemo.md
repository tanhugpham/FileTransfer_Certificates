# 🎬 17 - Hướng Dẫn Demo

## Chi tiết từng bước demo project

---

## 📋 MỤC LỤC

- [1. Demo trên 1 máy](#1-demo-trên-1-máy)
- [2. Demo 2 máy qua LAN](#2-demo-2-máy-qua-lan)
- [3. Demo CA + Server trên Laptop A, Client trên Laptop B](#3-demo-ca--server-trên-laptop-a-client-trên-laptop-b)
- [4. Thứ tự startup](#4-thứ-tự-startup)
- [5. Cách lấy IP](#5-cách-lấy-ip)
- [6. Cách test TLS](#6-cách-test-tls)
- [7. Cách test certificate](#7-cách-test-certificate)
- [8. Cách test reconnect và resume](#8-cách-test-reconnect-và-resume)
- [9. Cách test multiple file transfer](#9-cách-test-multiple-file-transfer)
- [10. Cách test authentication](#10-cách-test-authentication)
- [11. Demo Script cho thuyết trình](#11-demo-script-cho-thuyết-trình)

---

## 1. Demo trên 1 máy

### 🎯 Mục tiêu
Chạy tất cả trên 1 máy tính để kiểm tra nhanh.

### 📋 Yêu cầu
- 1 máy tính Windows
- Đã cài đặt đầy đủ (theo bài 14)

### 👣 Các bước

```text
BƯỚC 1: Mở MySQL
  - Mở Services (services.msc)
  - Kiểm tra MySQL đang chạy
  - Hoặc mở MySQL Workbench

BƯỚC 2: Mở Visual Studio
  - Open FileTransferSolution.sln
  - Right-click Solution → Properties
  - Multiple Startup Projects:
    • FileTransfer.CA: Start
    • FileTransfer.Server: Start
    • FileTransfer.Client: Start

BƯỚC 3: Chạy (F5)
  Visual Studio sẽ chạy 3 cửa sổ:

  ╔══════════════════════════════════════╗
  ║  CA Console Window                   ║
  ║  [12:00:00] CA Server started        ║
  ║  [12:00:00] Listening on port 9443   ║
  ╚══════════════════════════════════════╝

  ╔══════════════════════════════════════╗
  ║  Server WinForms Window              ║
  ║  [12:00:05] Server started           ║
  ║  [12:00:05] Waiting for clients...   ║
  ╚══════════════════════════════════════╝

  ╔══════════════════════════════════════╗
  ║  Client WPF Window                   ║
  ║  [12:00:10] Client ready             ║
  ║  Enter IP: 127.0.0.1                ║
  ║  Enter Port: 9000                   ║
  ║  [ Connect ]                         ║
  ╚══════════════════════════════════════╝

BƯỚC 4: Kết nối
  - Client: Nhập IP = 127.0.0.1
  - Port = 9000
  - Click [Connect]
  - Nếu thành công: "Connected via mTLS"

BƯỚC 5: Đăng ký / Đăng nhập
  - Click [Register]
  - Username: testuser1
  - Password: testpass123
  - Click [Login]

BƯỚC 6: Upload file
  - Click [Upload]
  - Chọn file bất kỳ (PDF, ảnh, text)
  - Xem progress bar chạy
  - Đợi "Upload complete"

BƯỚC 7: Download file
  - Trong danh sách file, chọn file vừa upload
  - Click [Download]
  - Chọn nơi lưu
  - Đợi "Download complete"
```

---

## 2. Demo 2 máy qua LAN

### 🎯 Mục tiêu
Chạy trên 2 máy tính trong cùng mạng LAN.

### 📋 Chuẩn bị

| Máy | Vai trò | IP (ví dụ) | Phần mềm |
|-----|---------|------------|----------|
| **Laptop A** | CA + Server + MySQL | 192.168.1.100 | .NET 8, MySQL, VS |
| **Laptop B** | Client | 192.168.1.50 | .NET 8 Runtime |

### 👣 Các bước

```text
TRÊN LAPTOP A (CA + Server):
  
  Bước 1: Mở MySQL
    - services.msc → Start MySQL
  
  Bước 2: Chạy CA
    - Mở Command Prompt
    - cd FileTransfer.CA\bin\Debug\net8.0
    - FileTransfer.CA.exe 9443
    → CA listening on port 9443
  
  Bước 3: Chạy Server
    - Mở FileTransfer.Server.exe
    - Server sẽ tự động xin cert từ CA
    - Server listening on port 9000

TRÊN LAPTOP B (Client):

  Bước 4: Chạy Client
    - Copy thư mục FileTransfer.Client ra
    - Chạy FileTransfer.Client.exe
  
  Bước 5: Kết nối
    - IP: 192.168.1.100 (IP của Laptop A)
    - Port: 9000
    - Click [Connect]
    
  Bước 6: Nếu lỗi "mTLS handshake failed"
    - Copy Root CA cert từ Laptop A sang Laptop B
    - Cài vào Trusted Root Store
    - Hoặc chạy FileTransfer.CA trên Laptop B để xin cert mới

  Bước 7: Đăng nhập và test
    - Register / Login
    - Upload file
    - Download file
```

---

## 3. Demo CA + Server trên Laptop A, Client trên Laptop B

### 📋 Sơ đồ kết nối

```text
LAPTOP A (192.168.1.100)                    LAPTOP B (192.168.1.50)
╔══════════════════════════╗                ╔══════════════════════╗
║  CA (Port 9443)          ║                ║  Client              ║
║  Server (Port 9000)      ║◄───LAN────────║                      ║
║  MySQL (Port 3306)       ║   TCP:9000    ║                      ║
╚══════════════════════════╝                ╚══════════════════════╝
         │                                         │
         │  (Server kết nối DB nội bộ)              │
         ▼                                         │
    ╔══════════════════╗                           │
    ║  MySQL (localhost)║                           │
    ║  127.0.0.1:3306  ║                           │
    ╚══════════════════╝                           │
```

### 👣 Chi tiết từng bước

```text
BƯỚC 1: Kiểm tra kết nối mạng
  Trên Laptop A: ipconfig → 192.168.1.100
  Trên Laptop B: ping 192.168.1.100 → OK
  → Cả 2 máy cùng mạng LAN

BƯỚC 2: Tắt Windows Firewall (hoặc mở port)
  Windows Defender Firewall → Advanced Settings
  → Inbound Rules → New Rule → Port
  → TCP 9000, 9443 → Allow

BƯỚC 3: Cấu hình certificate cho LAN
  Trên Laptop A:
    - Certificate phải có IP: 192.168.1.100 trong SAN
    - Nếu chưa có, xin cert mới với IP đúng

  Trên Laptop B:
    - Cài Root CA certificate từ Laptop A

BƯỚC 4: Startup theo thứ tự
  1. Laptop A: Start MySQL
  2. Laptop A: Start CA
  3. Laptop A: Start Server
  4. Laptop B: Start Client
  5. Laptop B: Connect to 192.168.1.100:9000

BƯỚC 5: Xác nhận kết nối thành công
  Server Log:
    [INFO] New connection from 192.168.1.50
    [INFO] mTLS Handshake successful
    [INFO] Client certificate valid: CN=Client_LaptopB
  
  Client Log:
    [INFO] Connected to server via mTLS
    [INFO] Connection secure (AES-256-GCM)
```

---

## 4. Thứ tự startup

### ⚠️ QUAN TRỌNG: Phải theo đúng thứ tự!

```text
THỨ TỰ ĐÚNG:
  1️⃣ MySQL (Database) ────────────────── Phải chạy trước
  2️⃣ CA (Certificate Authority) ──────── Phải chạy trước
  3️⃣ Server ──────────────────────────── Chạy sau CA
  4️⃣ Client(s) ──────────────────────── Chạy sau Server

THỨ TỰ SAI (Sẽ lỗi):
  1. Client → Server ⚠️ Server chưa chạy
  2. Server → CA ⚠️ CA chưa chạy, không xin được cert
  3. Server → MySQL ⚠️ DB chưa chạy
```

### 📝 Log khi startup đúng:

```text
=== 1. MYSQL START ===
[12:00:00] MySQL 8.0 started on port 3306
[12:00:01] Database 'FileTransferDB' ready

=== 2. CA START ===
[12:00:05] CA Server started on port 9443
[12:00:05] Root CA loaded: CN=FileTransfer Root CA
[12:00:05] Ready to sign certificates

=== 3. SERVER START ===
[12:00:10] Server: Requesting certificate from CA...
[12:00:11] Server: ✅ Certificate received (CN=FileTransferServer)
[12:00:11] Server: Connecting to MySQL...
[12:00:12] Server: ✅ Database connected
[12:00:12] Server: TCP listener on port 9000
[12:00:12] Server: ✅ Ready for client connections

=== 4. CLIENT START ===
[12:00:15] Client: Loading certificate...
[12:00:15] Client: ✅ Certificate loaded
[12:00:15] Client: Connecting to 192.168.1.100:9000...
[12:00:16] Client: ✅ Connected via mTLS
[12:00:16] Client: Ready for user input
```

---

## 5. Cách lấy IP

### 📍 Lấy IP máy chạy Server

```bash
# Cách 1: Command Prompt
ipconfig

# Tìm dòng:
#   IPv4 Address. . . . . . . . . . . : 192.168.1.100
#   Subnet Mask . . . . . . . . . . . : 255.255.255.0

# Cách 2: PowerShell
(Get-NetIPAddress -AddressFamily IPv4 | 
 Where-Object {$_.InterfaceAlias -notlike "*Loopback*"}).IPAddress

# Cách 3: Settings
# Windows Settings → Network & Internet → Wi-Fi → Properties
```

### 📍 Kiểm tra kết nối giữa 2 máy

```bash
# Trên Laptop A: Lấy IP (ví dụ: 192.168.1.100)
ipconfig

# Trên Laptop B: Ping Laptop A
ping 192.168.1.100

# Kết quả tốt:
#   Reply from 192.168.1.100: bytes=32 time=1ms TTL=128

# Kết quả xấu:
#   Request timed out.
#   → Kiểm tra firewall, cùng mạng chưa?
```

---

## 6. Cách test TLS

### 🔍 Test TLS handshake

```text
CÁCH 1: Xem log ở Server

  Server Log khi handshake thành công:
  ─────────────────────────────────
  [12:05:15] INFO: TLS handshake complete
  [12:05:15] INFO: Cipher: TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384
  [12:05:15] INFO: Protocol: TLS 1.2
  [12:05:15] INFO: ✅ Client authenticated: CN=Client_User123

  Server Log khi handshake thất bại:
  ─────────────────────────────────
  [12:05:15] ERROR: TLS handshake failed
  [12:05:15] ERROR: RemoteCertificateNotValid
  [12:05:15] ERROR: The certificate chain was not trusted


CÁCH 2: Dùng OpenSSL (nếu có cài)

  openssl s_client -connect 192.168.1.100:9000 \
    -cert client_cert.pem -key client_key.pem \
    -CAfile ca_cert.pem
  
  Kết quả:
    CONNECTED(00000188)
    ---
    SSL handshake has read ... bytes and written ... bytes
    ---
    New, TLSv1.2, Cipher is AES256-GCM-SHA384
    Server certificate:
    subject=CN=FileTransferServer
    issuer=CN=FileTransfer Root CA
    ---
    Verify return code: 0 (ok)
```

---

## 7. Cách test certificate

### 📜 Xem certificate

```bash
# Cách 1: Windows Certificate Manager
certlm.msc  # Local Machine
# → Trusted Root Certification Authorities → Certificates
# → Tìm "FileTransfer Root CA"

# Cách 2: PowerShell
Get-ChildItem -Path Cert:\LocalMachine\Root | 
    Where-Object {$_.Subject -like "*FileTransfer*"}

# Cách 3: Double-click file .cer
# → Details tab → Xem thông tin certificate
```

### ✅ Kiểm tra certificate hợp lệ

```text
Kiểm tra 4 điều:

1. Issuer: Phải là "CN=FileTransfer Root CA"
   → Cert có được CA ký không?

2. Expiry: NotAfter > Today
   → Cert còn hạn không?

3. Subject: Phải đúng tên
   → Server cert: CN=FileTransferServer
   → Client cert: CN=Client_[Tên]

4. Enhanced Key Usage:
   → Server cert: Server Authentication (1.3.6.1.5.5.7.3.1)
   → Client cert: Client Authentication (1.3.6.1.5.5.7.3.2)
```

---

## 8. Cách test reconnect và resume

### 🔄 Test mất kết nối

```text
CÁCH TEST RESUME:

Bước 1: Bắt đầu upload file lớn (>100MB)
  Client: Upload file "bigfile.iso" (500MB)
  Progress: 30% (150MB đã gửi)

Bước 2: Ngắt kết nối
  - Tắt WiFi trên Client
  - Hoặc Stop Server
  Client: "Connection lost!"
  Server: "Socket closed unexpectedly"

Bước 3: Kết nối lại
  - Bật WiFi lại
  - Client: Connect lại
  - Client: Login lại

Bước 4: Resume
  Client: Upload "bigfile.iso"
  Server: "File exists with 2400 chunks received"
  Client: "Continue from chunk 2401"
  
  → Không mất dữ liệu đã gửi!
  → Tiết kiệm 150MB thời gian!

KẾT QUẢ MONG ĐỢI:
  [INFO] Resume check: File 'bigfile.iso' found
  [INFO] Already received: 2400/8000 chunks (30%)
  [INFO] Resuming from chunk 2401
  ...
  [INFO] Upload complete: 8000/8000 chunks
```

---

## 9. Cách test multiple file transfer

### 📦 Test gửi nhiều file cùng lúc

```text
CÁCH TEST:

Bước 1: Chuẩn bị nhiều file
  - file1.pdf (10MB)
  - file2.jpg (5MB)
  - file3.zip (50MB)
  
Bước 2: Chọn tất cả
  Client: Click [Upload]
  Client: Chọn nhiều file (Ctrl+Click)
  Client: Click [Open]

Bước 3: Quan sát
  Client hiển thị:
    ┌─────────────────────────────────────────┐
    │  Upload Progress                        │
    │                                         │
    │  file1.pdf:  ████████████░░░░ 80%       │
    │  file2.jpg:  ██████████████ 100% ✅     │
    │  file3.zip:  ██████░░░░░░░░ 45%         │
    │                                         │
    │  Total: 2/3 files complete              │
    └─────────────────────────────────────────┘

KẾT QUẢ MONG ĐỢI:
  - Cả 3 file được upload song song
  - Không ảnh hưởng lẫn nhau
  - UI hiển thị progress riêng từng file
```

---

## 10. Cách test authentication

### 🔐 Test xác thực

```text
TEST 1: Đăng ký user mới
  ──────────────────────────
  Input: username="newuser", password="Pass123"
  Kết quả: ✅ "Đăng ký thành công"

TEST 2: Đăng nhập đúng
  ──────────────────────────
  Input: username="newuser", password="Pass123"
  Kết quả: ✅ "Đăng nhập thành công"
  
TEST 3: Đăng nhập sai password
  ──────────────────────────
  Input: username="newuser", password="wrongpass"
  Kết quả: ❌ "Sai mật khẩu"

TEST 4: Đăng nhập user không tồn tại
  ──────────────────────────
  Input: username="notexist", password="abc123"
  Kết quả: ❌ "Tài khoản không tồn tại"

TEST 5: Đăng ký trùng username
  ──────────────────────────
  Input: username="newuser", password="abc123"
  Kết quả: ❌ "Username đã tồn tại"

TEST 6: Kết nối mà không có certificate
  ──────────────────────────
  Client không có client cert:
  Kết quả: ❌ "mTLS handshake failed"
  Server từ chối kết nối!

TEST 7: Kết nối với certificate sai CA
  ──────────────────────────
  Client cert do CA khác ký:
  Kết quả: ❌ "Certificate chain validation failed"
```

---

## 11. Demo Script cho thuyết trình

### 🎤 Kịch bản demo 5 phút

```text
=== MỞ ĐẦU (30 giây) ===

"Xin chào thầy cô và các bạn. 
Hôm nay em xin demo đồ án 'Ứng dụng truyền file thời gian thực bảo mật'.
Đây là hệ thống gồm 4 thành phần: CA, Server, Client và Shared Library."

=== PHẦN 1: KIẾN TRÚC (1 phút) ===

"Trước hết, em xin demo kiến trúc bảo mật 3 lớp:

1. Lớp 1 - Mutual TLS: Cả client và server đều phải có certificate
   (Chỉ vào cửa sổ CA đang chạy)
   
2. Lớp 2 - AES/RSA: File được mã hóa trước khi truyền

3. Lớp 3 - DTO + Server-only DB: Client không truy cập được database

Đây là sơ đồ kiến trúc: [Chỉ vào slide/sơ đồ]"

=== PHẦN 2: DEMO UPLOAD FILE (1.5 phút) ===

"Bây giờ em xin demo upload file.

Bước 1: Client kết nối đến Server
  [Nhập IP 127.0.0.1:9000 → Connect]
  Server log: 'mTLS handshake successful'

Bước 2: Đăng nhập
  [Nhập username/password → Login]
  Server log: 'User logged in successfully'

Bước 3: Upload file
  [Chọn file → Upload]
  Các bạn thấy progress bar chạy từ 0% đến 100%
  
  Server log:
  'Receiving chunk 0/160...'
  'Receiving chunk 80/160...'
  'Upload complete!'

  Đây là file 10MB, upload trong 35 giây.
  Mỗi chunk 64KB được mã hóa AES trước khi gửi."

=== PHẦN 3: DEMO RESUME (1 phút) ===

"Bây giờ em xin demo tính năng resume - 
đây là tính năng quan trọng khi mất kết nối.

[Upload file lớn → Đang upload 30% → Tắt WiFi]

Các bạn thấy, khi mất kết nối, client báo lỗi.

[Bật WiFi lại → Kết nối lại → Upload lại file đó]

Server tự động nhận ra file đã có 2400 chunks,
và tiếp tục từ chunk 2401, KHÔNG phải upload lại từ đầu!"

=== PHẦN 4: DEMO BẢO MẬT (1 phút) ===

"Cuối cùng, em xin demo tính bảo mật:

1. [Mở client khác không có certificate]
   Server từ chối kết nối: 'mTLS handshake failed'

2. [Xem certificate trong Windows]
   Certificate được CA ký, có chữ ký số

3. [Show database]
   Client không thể truy cập database trực tiếp
   Tất cả query đều qua Server

Điều này đảm bảo:
- Chỉ máy có certificate mới kết nối được
- Dữ liệu được mã hóa end-to-end
- Database an toàn, không bị tấn công từ client"

=== KẾT LUẬN (30 giây) ===

"Như vậy, đồ án đã giải quyết được bài toán truyền file an toàn
với bảo mật đa lớp. 

Code nguồn và tài liệu chi tiết đã được bàn giao đầy đủ.
Em xin cảm ơn thầy cô và các bạn đã theo dõi!"

=== Q&A ===
"Em sẵn sàng trả lời câu hỏi của thầy cô và các bạn."
```

---

## 📝 Tổng kết

### ✅ Các kịch bản demo

| Kịch bản | Thời gian | Chuẩn bị |
|-----------|-----------|----------|
| 1 máy (local) | 3 phút | 1 máy, MySQL, VS |
| 2 máy LAN | 5 phút | 2 máy, cùng mạng |
| Resume | 2 phút | File lớn >100MB |
| Multiple files | 2 phút | Nhiều file |
| Thuyết trình | 5 phút | Slide + Script |

### 💡 Mẹo demo

1. **Chuẩn bị trước**: Đã login sẵn, file đã chọn
2. **File nhỏ**: Dùng file 1-5MB cho demo nhanh
3. **Log rõ ràng**: Mở sẵn cửa sổ Server log
4. **Backup plan**: Nếu lỗi, nói "Chuyển sang kịch bản backup"
5. **Tự tin**: Bạn hiểu rõ hệ thống, không ngại giải thích