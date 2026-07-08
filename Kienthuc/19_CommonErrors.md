# ⚠️ 19 - Common Errors

## Các lỗi thường gặp và cách giải quyết

---

## 📋 MỤC LỤC

- [1. Lỗi mTLS/CA](#1-lỗi-mtlsca)
- [2. Lỗi kết nối](#2-lỗi-kết-nối)
- [3. Lỗi database](#3-lỗi-database)
- [4. Lỗi truyền file](#4-lỗi-truyền-file)
- [5. Lỗi certificate](#5-lỗi-certificate)
- [6. Lỗi build](#6-lỗi-build)
- [7. Lỗi runtime](#7-lỗi-runtime)
- [8. Cheat Sheet - Tra cứu nhanh](#8-cheat-sheet---tra-cứu-nhanh)

---

## 1. Lỗi mTLS/CA

### ❌ "TLS handshake failed - RemoteCertificateNotValid"

```text
LỖI:
  [ERROR] TLS handshake failed
  [ERROR] AuthenticationException: RemoteCertificateNotValid
  [ERROR] The remote certificate is invalid according to the validation procedure.

NGUYÊN NHÂN:
  1. Client certificate không hợp lệ
  2. Root CA chưa được cài đặt
  3. Certificate đã hết hạn
  4. Certificate không có private key

CÁCH FIX:

Cách 1: Kiểm tra certificate
  certlm.msc → Trusted Root Certification
  → Kiểm tra "FileTransfer Root CA" có trong danh sách không?

Cách 2: Cài Root CA
  - Copy file ca_certificate.cer từ CA Storage
  - Double-click → Install Certificate
  - Local Machine → Trusted Root Certification Authorities

Cách 3: Kiểm tra private key
  var cert = new X509Certificate2("client.pfx", "password");
  if (!cert.HasPrivateKey) // ❌ Không có private key!
  {
      // Phải dùng file PFX (có cả cert + key)
  }

Cách 4: Xin cert mới
  - Xóa cert cũ
  - Chạy CA lại
  - Xin cấp cert mới
```

### ❌ "Chain building failed - NotSignatureValid"

```text
LỖI:
  [ERROR] Chain building failed
  [ERROR] Status: NotSignatureValid

NGUYÊN NHÂN:
  - Certificate bị sửa đổi sau khi được CA ký
  - Certificate được CA A ký, nhưng server dùng CA B để verify
  - File certificate bị hỏng

CÁCH FIX:
  1. Xin cấp lại certificate mới từ CA
  2. Kiểm tra Root CA:
     Client cert issuer = "FileTransfer Root CA"
     Server's Root CA = "FileTransfer Root CA"
     → Phải GIỐNG NHAU

  3. Xóa và tạo lại certificate
```

### ❌ "Keyset does not exist"

```text
LỖI:
  System.Security.Cryptography.CryptographicException:
  Keyset does not exist

NGUYÊN NHÂN:
  - Private key không được gắn với certificate
  - User chạy app không có quyền đọc private key
  - File PFX thiếu private key

CÁCH FIX:
  // SAI
  var cert = new X509Certificate2("cert.cer"); // Thiếu key!

  // ĐÚNG
  var cert = new X509Certificate2("cert.pfx", "password");
  
  // HOẶC gắn key riêng
  var cert = new X509Certificate2("cert.cer");
  using var rsa = RSA.Create();
  rsa.ImportFromPem(File.ReadAllText("key.pem"));
  var certWithKey = cert.CopyWithPrivateKey(rsa);
```

---

## 2. Lỗi kết nối

### ❌ "Connection refused"

```text
LỖI:
  System.Net.Sockets.SocketException: 
  No connection could be made because the target machine actively refused it

NGUYÊN NHÂN:
  - Server chưa chạy
  - Sai IP hoặc Port
  - Firewall chặn port

CÁCH FIX:
  1. Kiểm tra Server đã chạy chưa?
     tasklist | findstr "FileTransfer.Server"
  
  2. Kiểm tra port:
     netstat -an | findstr :9000
     → Nếu không thấy → Server chưa chạy!
  
  3. Kiểm tra firewall:
     Windows Defender Firewall
     → Cho phép port 9000
```

### ❌ "Timeout"

```text
LỖI:
  System.Net.Sockets.SocketException: 
  A connection attempt failed because the connected party
  did not properly respond after a period of time

NGUYÊN NHÂN:
  - Server quá tải
  - Mạng chậm
  - Client không đến được Server (khác mạng, sai IP)

CÁCH FIX:
  1. Ping Server:
     ping 192.168.1.100
     → Request timed out → Không cùng mạng!
  
  2. Tăng timeout:
     client.ReceiveTimeout = 30000; // 30 giây
  
  3. Kiểm tra cùng mạng LAN:
     ipconfig /all → Cùng subnet?
```

### ❌ "localhost vs LAN IP"

```text
TÌNH HUỐNG:
  Client ở máy khác dùng IP 127.0.0.1 để kết nối

LỖI:
  Không kết nối được

NGUYÊN NHÂN:
  127.0.0.1 = localhost = chính máy đó
  Client ở máy B: 127.0.0.1 = máy B, không phải máy Server!

CÁCH FIX:
  Trên máy Server: ipconfig → 192.168.1.100
  Trên máy Client: Nhập 192.168.1.100 (không phải 127.0.0.1)
```

---

## 3. Lỗi database

### ❌ "Can't connect to MySQL"

```text
LỖI:
  System.Data.SqlClient.SqlException:
  Cannot open database 'FileTransferDB' requested by the login.

NGUYÊN NHÂN:
  - MySQL chưa chạy
  - Sai connection string
  - Sai user/password
  - Database chưa tạo

CÁCH FIX:
  1. Kiểm tra MySQL service:
     services.msc → MySQL80 → Running?
  
  2. Kiểm tra connection string:
     "Server=localhost;Database=FileTransferDB;
      User Id=ft_user;Password=Str0ng!Pass123;"
  
  3. Kiểm tra MySQL login:
     mysql -u ft_user -p
     → Access denied → Sai password!
  
  4. Tạo database:
     CREATE DATABASE FileTransferDB;
```

### ❌ "Table not found"

```text
LỖI:
  MySql.Data.MySqlClient.MySqlException: 
  Table 'FileTransferDB.Users' doesn't exist

NGUYÊN NHÂN:
  Chưa chạy script tạo bảng

CÁCH FIX:
  1. Mở file mysql_schema.sql
  2. Run trong MySQL Workbench
  3. Kiểm tra:
     USE FileTransferDB;
     SHOW TABLES;
     → Phải thấy: Users, Sessions, FileTransferStates...
```

---

## 4. Lỗi truyền file

### ❌ "Upload fails at 50%"

```text
LỖI:
  Upload dừng ở 50%, không hoàn tất

NGUYÊN NHÂN:
  - Mất kết nối giữa chừng
  - File quá lớn, timeout
  - Disk full trên Server

CÁCH FIX:
  1. Kiểm tra kết nối:
     ping -t 192.168.1.100
     → Timeout → Mất mạng!
  
  2. Kiểm tra disk:
     Server: C:\ còn dung lượng không?
  
  3. Test resume:
     Upload lại → Server tự động resume
  
  4. Tăng timeout:
     client.SendTimeout = 60000; // 60 giây
```

### ❌ "File corrupted after download"

```text
LỖI:
  File tải về không mở được (corrupted)

NGUYÊN NHÂN:
  - Lỗi AES encryption/decryption
  - Mất chunk giữa đường
  - Sai chunk index

CÁCH FIX:
  1. So sánh hash:
     Trước upload: SHA256(file) → ABC123
     Sau download: SHA256(file) → ABC123
     → Khác nhau → File bị lỗi!
  
  2. Test với file nhỏ trước:
     Dùng file text 1KB để test
  
  3. Kiểm tra log:
     "Chunk index mismatch" → Lỗi index!
```

---

## 5. Lỗi certificate

### ❌ "Certificate expired"

```text
LỖI:
  The certificate is expired (0x800B0101)

NGUYÊN NHÂN:
  Certificate chỉ có 1 năm hiệu lực

CÁCH FIX:
  1. Kiểm tra ngày hết hạn:
     certlm.msc → Tìm cert → Expiration Date
  
  2. Xin cert mới từ CA:
     - Xóa cert cũ
     - Chạy lại quy trình xin cert
     - Cập nhật cert trên máy
```

### ❌ "Untrusted root"

```text
LỖI:
  A certificate chain processed, but terminated in a
  root certificate which is not trusted

NGUYÊN NHÂN:
  Root CA chưa được cài vào Trusted Store

CÁCH FIX:
  1. Mở certlm.msc với quyền Admin
  2. Trusted Root Certification Authorities → Certificates
  3. Import → Chọn file ca_certificate.cer
  4. OK → Restart app
```

### ❌ "stale certificate cache"

```text
TÌNH HUỐNG:
  Đã xin cert mới nhưng vẫn dùng cert cũ

CÁCH FIX:
  1. Xóa cache:
     certlm.msc → Tìm cert cũ → Delete
  
  2. Restart app:
     - Tắt Client
     - Tắt Server
     - Chạy lại
  
  3. Clear certificate store:
     PowerShell: Get-ChildItem Cert:\CurrentUser\My |
       Where-Object {$_.Subject -like "*FileTransfer*"} |
       Remove-Item
```

---

## 6. Lỗi build

### ❌ "NuGet packages missing"

```text
LỖI:
  The type or namespace name 'MySql' could not be found

CÁCH FIX:
  1. Khôi phục packages:
     Right-click solution → Restore NuGet Packages
  
  2. Hoặc command line:
     dotnet restore
  
  3. Hoặc cài lại:
     Install-Package MySql.Data
     Install-Package Microsoft.EntityFrameworkCore
```

### ❌ "Target framework not supported"

```text
LỖI:
  Project is not supported on this machine

CÁCH FIX:
  1. Kiểm tra .NET version:
     dotnet --version
     → Phải là 8.0.x
  
  2. Nếu chưa có:
     Download .NET 8 SDK từ microsoft.com
  
  3. Kiểm tra project file:
     <TargetFramework>net8.0</TargetFramework>
```

---

## 7. Lỗi runtime

### ❌ "Access denied - File.Write"

```text
LỖI:
  System.UnauthorizedAccessException: Access to the path
  'C:\Program Files\...\Storage' is denied

CÁCH FIX:
  - Chạy app với quyền Admin
  - Hoặc đổi thư mục Storage sang Documents
  - Hoặc cấp quyền ghi cho thư mục
```

### ❌ "Port already in use"

```text
LỖI:
  System.Net.Sockets.SocketException (10048):
  Only one usage of each socket address is normally permitted

CÁCH FIX:
  1. Tìm process đang dùng port:
     netstat -ano | findstr :9000
     → TCP 0.0.0.0:9000  PID: 12345
  
  2. Kill process:
     taskkill /PID 12345 /F
  
  3. Hoặc đổi port:
     App.config → port: 9001
```

### ❌ "Out of memory"

```text
LỖI:
  System.OutOfMemoryException

NGUYÊN NHÂN:
  File quá lớn, RAM không đủ

CÁCH FIX:
  1. FileTransfer đã chia chunk 64KB
     → Mỗi lần chỉ giữ 64KB trong RAM
     → Không bị out of memory
     
  2. Nếu vẫn lỗi:
     - Giảm chunk size (32KB)
     - Tăng RAM cho máy ảo
```

---

## 8. Cheat Sheet - Tra cứu nhanh

### 📋 Lỗi và giải pháp nhanh

| Lỗi | Nguyên nhân | Fix nhanh |
|-----|------------|-----------|
| **NotSignatureValid** | Cert bị hỏng/ký sai | Xin cert mới |
| **Keyset does not exist** | Thiếu private key | Dùng PFX |
| **Untrusted root** | Chưa cài Root CA | Import Root CA |
| **Connection refused** | Server chưa chạy | Start Server |
| **Timeout** | Sai IP/khác mạng | Ping, kiểm tra IP |
| **Can't connect MySQL** | MySQL chưa chạy | Start MySQL service |
| **Table not found** | Chưa tạo bảng | Run schema.sql |
| **Access denied** | Thiếu quyền | Run as Admin |
| **Port in use** | Port bị chiếm | Kill process |
| **Certificate expired** | Hết hạn | Xin cert mới |
| **localhost issue** | Dùng sai IP | Dùng LAN IP |
| **Build failed** | Thiếu package | dotnet restore |

### 🛠️ Các lệnh cmd hữu ích

```bash
# Kiểm tra .NET
dotnet --version
dotnet --list-sdks

# Kiểm tra port
netstat -ano | findstr :9000
netstat -ano | findstr :9443

# Kill process
taskkill /PID 12345 /F

# Kiểm tra network
ipconfig
ping 192.168.1.100

# Kiểm tra MySQL
mysql -u root -p
SHOW DATABASES;
USE FileTransferDB;
SHOW TABLES;

# Build
dotnet restore
dotnet build
```

### 💡 Lời khuyên cuối

> **Khi gặp lỗi, hãy:**
> 1. Đọc kỹ thông báo lỗi (thường có nguyên nhân)
> 2. Kiểm tra log (Server log, Client log)
> 3. Google error message
> 4. Hỏi người hướng dẫn
>
> **90% lỗi là do:**
> - Quên start MySQL
> - Sai connection string
> - Chưa cài Root CA
> - Dùng sai IP (127.0.0.1 thay vì LAN IP)