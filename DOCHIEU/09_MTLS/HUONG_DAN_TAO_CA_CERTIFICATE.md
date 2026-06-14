# 🛡️ Hướng Dẫn Tạo CA và Certificate Từ Đầu

> Dành cho việc deploy trên máy mới. Đã cài OpenSSL.

## Tổng Quan

Để chạy được project, bạn cần tạo **3 thành phần**:

```
┌─────────────────────────────────────────────┐
│  1. CA (Certificate Authority)              │
│     - Tự ký (self-signed)                   │
│     - Dùng để ký các certificate khác        │
└──────────────┬──────────────────────────────┘
               │
     ┌─────────┴─────────┐
     ▼                   ▼
┌───────────┐     ┌───────────┐
│ 2. Server │     │ 3. Client │
│   Cert    │     │   Cert    │
│ server.   │     │ client.   │
│ pfx       │     │ pfx       │
└───────────┘     └───────────┘
```

## Kiểm Tra OpenSSL

Trước tiên, kiểm tra OpenSSL đã được cài đặt chưa:

```bash
# Mở Command Prompt và gõ:
openssl version

# Nếu thấy: OpenSSL 3.x.x  ... → OK
# Nếu báo lỗi: → Cài OpenSSL trước
```

Nếu chưa có OpenSSL:
- Tải: https://slproweb.com/products/Win32OpenSSL.html
- Chọn "Win64 OpenSSL v3.x.x" (bản Full, không phải Light)
- Cài đặt, thêm đường dẫn `C:\Program Files\OpenSSL-Win64\bin\` vào PATH

---

## Bước 1: Tạo CA Certificate

Mở **Command Prompt** và điều hướng đến thư mục gốc của project:

```bash
cd C:\Users\...\project_Luat
```

```bash
# Tạo thư mục Certificates nếu chưa có
mkdir Certificates
cd Certificates
```

### 1.1 Tạo CA private key

```bash
openssl genrsa -out ca-key.pem 2048
```

**Giải thích:**
- `genrsa`: Tạo RSA key
- `2048`: Độ dài key (bit). 2048 là tiêu chuẩn
- `ca-key.pem`: File chứa private key của CA (GIỮ BÍ MẬT)

### 1.2 Tạo CA certificate (self-signed)

```bash
openssl req -x509 -new -nodes -key ca-key.pem -sha256 -days 3650 -out ca-cert.pem -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=FileTransferCA"
```

**Giải thích:**
- `-x509`: Tạo certificate tự ký (self-signed)
- `-days 3650`: Hạn 10 năm
- `-subj`: Thông tin certificate
  - `C=VN`: Quốc gia Vietnam
  - `ST=HCM`: Tỉnh/Thành
  - `O=FileTransfer`: Tổ chức
  - `CN=FileTransferCA`: Tên CA

### 1.3 Xuất CA certificate (.cer) cho .NET

```bash
openssl x509 -in ca-cert.pem -outform DER -out ca.cer
```

> File `ca.cer` sẽ được dùng trong code C# để xác thực.

### Kết quả Bước 1

```
Certificates/
├── ca-key.pem    ← Private key (GIỮ BÍ MẬT, không upload GitHub)
├── ca-cert.pem   ← CA certificate (PEM format)
└── ca.cer        ← CA certificate (DER format - dùng trong code)
```

---

## Bước 2: Tạo Server Certificate

Server certificate dùng để Server chứng minh danh tính với Client.

### 2.1 Tạo Server private key

```bash
openssl genrsa -out server-key.pem 2048
```

### 2.2 Tạo Server CSR (Certificate Signing Request)

```bash
openssl req -new -key server-key.pem -out server.csr -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=127.0.0.1"
```

**Lưu ý về `CN=127.0.0.1`:**
- Nếu chạy local: `CN=127.0.0.1` hoặc `CN=localhost`
- Nếu dùng IP LAN: `CN=192.168.1.x` (IP thật của máy Server)
- Nếu có domain: `CN=yourdomain.com`

### 2.3 Tạo file cấu hình mở rộng (quan trọng nhất)

File `server.ext` quyết định **Server certificate này được chấp nhận cho những địa chỉ nào**.

Tạo file `server.ext` trong thư mục `Certificates/`:

#### Trường hợp 1: Chỉ chạy local (127.0.0.1)
```ini
authorityKeyIdentifier=keyid,issuer
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=IP:127.0.0.1,DNS:localhost
```

#### Trường hợp 2: Chạy cả local + LAN (kHUYẾN NGHỊ)
```ini
authorityKeyIdentifier=keyid,issuer
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=IP:127.0.0.1,DNS:localhost,IP:192.168.1.10
```

> ⚠️ **Thay `192.168.1.10` bằng IP thật của máy Server** (chạy `ipconfig` để xem)

#### Trường hợp 3: Nhiều IP LAN + local
```ini
authorityKeyIdentifier=keyid,issuer
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=IP:127.0.0.1,DNS:localhost,IP:192.168.1.10,IP:192.168.1.20
```

#### Trường hợp 4: IP LAN + Domain + local
```ini
authorityKeyIdentifier=keyid,issuer
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=IP:127.0.0.1,DNS:localhost,IP:192.168.1.10,DNS:fileserver.local
```

### 🎯 Giải pháp: Không cần tạo lại certificate mỗi khi đổi WiFi

#### Vấn đề
Mỗi lần đổi WiFi, địa điểm thì IPv4 thay đổi → certificate cũ không còn hiệu lực → không kết nối được.

#### Giải pháp A (Đơn giản nhất) ⭐

**Dùng `DNS:localhost` cho cả 2 máy trên cùng một máy chủ vật lý.**

- Server chạy trên máy A → dùng `127.0.0.1`
- Client cũng chạy trên máy A → dùng `127.0.0.1`
- Không cần quan tâm IP LAN

**Phù hợp:** Khi demo trên 1 máy (chạy cả Server và Client).

#### Giải pháp B (Dùng script cập nhật IP tự động)

Tạo file `cap_nhat_certificate.bat` - script tự động lấy IP hiện tại và tạo lại server certificate:

```batch
@echo off
chcp 65001 >nul
echo ====================================
echo  CAP NHAT CERTIFICATE THEO IP HIEN TAI
echo ====================================
echo.

cd /d "%~dp0"\Certificates

REM Lay IP hien tai (bo qua 127.0.0.1)
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr IPv4') do (
    set "ip=%%a"
    goto :found
)
:found
set "ip=%ip: =%"
echo IP hien tai: %ip%

if "%ip%"=="" (
    echo Khong tim thay IP!
    pause
    exit /b
)

REM Ghi lai file server.ext voi IP hien tai
echo authorityKeyIdentifier=keyid,issuer> server.ext
echo basicConstraints=CA:FALSE>> server.ext
echo keyUsage=digitalSignature,keyEncipherment>> server.ext
echo extendedKeyUsage=serverAuth>> server.ext
echo subjectAltName=IP:127.0.0.1,DNS:localhost,IP:%ip%>> server.ext

echo Da cap nhat server.ext voi IP: %ip%

REM Tao lai Server CSR va certificate
openssl genrsa -out server-key.pem 2048 2>nul
openssl req -new -key server-key.pem -out server.csr -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=127.0.0.1" 2>nul
openssl x509 -req -in server.csr -CA ca-cert.pem -CAkey ca-key.pem -CAcreateserial -out server-cert.pem -days 365 -sha256 -extfile server.ext
openssl pkcs12 -export -in server-cert.pem -inkey server-key.pem -out server.pfx -passout pass:Server123! 2>nul

del server.csr 2>nul

echo.
echo ✅ Hoan tat! Certificate da duoc cap nhat voi IP: %ip%
echo.
echo Nho BUILD LAI project truoc khi chay.
echo.
pause
```

**Cách dùng:** Mỗi khi đổi WiFi → chạy file `cap_nhat_certificate.bat` → build lại project → chạy.

#### Giải pháp C (DNS Hostname - Chuyên nghiệp nhất)

Dùng tên máy tính (Computer Name) thay vì IP. Tên máy tính **không đổi** khi đổi WiFi.

**Bước 1:** Tìm tên máy tính của Server
```bash
hostname
# Ví dụ: DESKTOP-ABC123
```

**Bước 2:** Tạo server.ext với DNS name
```ini
authorityKeyIdentifier=keyid,issuer
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=IP:127.0.0.1,DNS:localhost,DNS:DESKTOP-ABC123
```

**Bước 3:** Client kết nối bằng tên máy tính
```
Server IP: DESKTOP-ABC123
Port: 9000
```

**Bước 4:** Đảm bảo 2 máy cùng mạng LAN thấy được nhau
```bash
# Ping thử từ Client đến Server bằng tên máy
ping DESKTOP-ABC123
# Nếu ping được → OK
# Nếu không → kiểm tra Network Discovery đã bật chưa
```

**Ưu điểm:** Tạo certificate **1 lần duy nhất**, đổi WiFi bao nhiêu lần cũng không sao.

#### Giải pháp D (Wildcard IP - Không khả thi)

❌ TLS/mTLS **không hỗ trợ** wildcard IP như `IP:192.168.*`. Bạn phải ghi rõ từng IP cụ thể.

#### Tóm tắt các giải pháp

| Giải pháp | Độ linh hoạt | Độ phức tạp | Ghi chú |
|-----------|:---:|:---:|---------|
| **A. Chạy local** | ❌ Thấp | 🟢 Rất dễ | Chỉ demo trên 1 máy |
| **B. Script cập nhật IP** | 🟡 Trung bình | 🟡 Dễ | Chạy script mỗi khi đổi WiFi |
| **C. DNS Hostname** ⭐ | 🟢 **Cao nhất** | 🟡 Trung bình | **Khuyến nghị cho LAN** |

### Giải thích subjectAltName

| Giá trị | Ý nghĩa |
|---------|---------|
| `IP:127.0.0.1` | Cho phép kết nối từ localhost (chính máy đó) |
| `DNS:localhost` | Cho phép kết nối qua tên "localhost" |
| `IP:192.168.1.10` | Cho phép kết nối từ IP LAN này |

**Tại sao phải khai báo?**
Khi Client kết nối đến Server, nó kiểm tra:
```
Địa chỉ Client đang kết nối đến (VD: 192.168.1.10)
    có nằm trong subjectAltName của Server certificate không?
    
CÓ  → TLS OK
KHÔNG → TLS thất bại!
```

**Lưu ý:** Nếu đổi IP LAN của máy Server (ví dụ từ 192.168.1.10 sang 192.168.1.50), bạn phải **tạo lại Server certificate** với IP mới.

### 2.4 Ký Server certificate bằng CA

```bash
openssl x509 -req -in server.csr -CA ca-cert.pem -CAkey ca-key.pem -CAcreateserial -out server-cert.pem -days 365 -sha256 -extfile server.ext
```

**Giải thích:**
- `-CA ca-cert.pem -CAkey ca-key.pem`: Dùng CA để ký
- `-days 365`: Hạn 1 năm
- `-extfile server.ext`: Thêm thông tin mở rộng (quan trọng cho mTLS)

### 2.5 Xuất Server certificate (.pfx) cho .NET

```bash
openssl pkcs12 -export -in server-cert.pem -inkey server-key.pem -out server.pfx -passout pass:Server123!
```

**Giải thích:**
- `pkcs12 -export`: Đóng gói thành file .pfx
- `-passout pass:Server123!`: Mật khẩu bảo vệ file
- Mật khẩu này phải khớp với `ServerCertPassword` trong `App.config`

### Kết quả Bước 2

```
Certificates/
├── server-key.pem   ← Private key
├── server.csr       ← Certificate request (tạm thời)
├── server-cert.pem  ← Certificate (PEM)
└── server.pfx       ← Certificate + Key (dùng trong code)
```

---

## Bước 3: Tạo Client Certificate

Client certificate dùng để Client chứng minh danh tính với Server.

### 3.1 Tạo Client private key

```bash
openssl genrsa -out client-key.pem 2048
```

### 3.2 Tạo Client CSR

```bash
openssl req -new -key client-key.pem -out client.csr -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=FileTransferClient"
```

### 3.3 Tạo file cấu hình Client

Tạo file `client.ext`:

```ini
authorityKeyIdentifier=keyid,issuer
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=clientAuth
```

### 3.4 Ký Client certificate bằng CA

```bash
openssl x509 -req -in client.csr -CA ca-cert.pem -CAkey ca-key.pem -CAcreateserial -out client-cert.pem -days 365 -sha256 -extfile client.ext
```

### 3.5 Xuất Client certificate (.pfx) cho .NET

```bash
openssl pkcs12 -export -in client-cert.pem -inkey client-key.pem -out client.pfx -passout pass:Client123!
```

**Lưu ý:** `Client123!` là mật khẩu mặc định. Có thể đổi, nhưng phải khớp với `ClientCertPassword` trong `Client/App.config`.

### Kết quả Bước 3

```
Certificates/
├── client-key.pem   ← Private key
├── client.csr       ← Certificate request
├── client-cert.pem  ← Certificate (PEM)
└── client.pfx       ← Certificate + Key (dùng trong code)
```

---

## Bước 4: Cập nhật App.config

### Server (`FileTransfer.Server/App.config`)

```xml
<appSettings>
    <!-- Certificate paths (relative to exe) -->
    <add key="ServerCertificatePath" value="Certificates\server.pfx" />
    <add key="CACertificatePath" value="Certificates\ca.cer" />
    
    <!-- Certificate password (khớp với lúc tạo) -->
    <add key="ServerCertPassword" value="Server123!" />
    
    <!-- Database -->
    <add key="DbServer" value="localhost" />
    <add key="DbName" value="transferfile_mysql" />
    <add key="DbUser" value="root" />
    <add key="DbPassword" value="mật_khẩu_mysql" />
    
    <!-- AES -->
    <add key="AesKey" value="9O8PXJjMGiJ2cRhYZDUb6WEerQIUQJDqKfz8WfDX04M=" />
</appSettings>
```

### Client (`FileTransfer.Client/App.config`)

```xml
<appSettings>
    <add key="ClientCertificatePath" value="Certificates\client.pfx" />
    <add key="CACertificatePath" value="Certificates\ca.cer" />
    <add key="ClientCertPassword" value="Client123!" />
</appSettings>
```

---

## Bước 5: Chạy Script Tự Động (Tất Cả Trong 1 Lần)

Tạo file `tao_certificates.bat` trong thư mục gốc:

```batch
@echo off
chcp 65001 >nul
echo ====================================
echo  TAO CERTIFICATES CHO DU AN
echo ====================================
echo.

cd /d "%~dp0"

if not exist Certificates mkdir Certificates
cd Certificates

echo [1/7] Tao CA private key...
openssl genrsa -out ca-key.pem 2048

echo [2/7] Tao CA certificate...
openssl req -x509 -new -nodes -key ca-key.pem -sha256 -days 3650 ^
    -out ca-cert.pem ^
    -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=FileTransferCA"

echo [3/7] Xuat CA .cer...
openssl x509 -in ca-cert.pem -outform DER -out ca.cer

echo [4/7] Tao Server certificate...
openssl genrsa -out server-key.pem 2048
openssl req -new -key server-key.pem -out server.csr ^
    -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=127.0.0.1"
openssl x509 -req -in server.csr -CA ca-cert.pem -CAkey ca-key.pem ^
    -CAcreateserial -out server-cert.pem -days 365 -sha256 -extfile ..\Certificates\server.ext
openssl pkcs12 -export -in server-cert.pem -inkey server-key.pem ^
    -out server.pfx -passout pass:Server123!

echo [5/7] Tao Client certificate...
openssl genrsa -out client-key.pem 2048
openssl req -new -key client-key.pem -out client.csr ^
    -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=FileTransferClient"
openssl x509 -req -in client.csr -CA ca-cert.pem -CAkey ca-key.pem ^
    -CAcreateserial -out client-cert.pem -days 365 -sha256 -extfile ..\Certificates\client.ext
openssl pkcs12 -export -in client-cert.pem -inkey client-key.pem ^
    -out client.pfx -passout pass:Client123!

echo [6/7] Xoa file tam...
del *.csr 2>nul

echo [7/7] Hoan tat!
echo.
echo === TOM TAT ===
echo CA certificate: ca.cer
echo Server PFX:    server.pfx (pass: Server123!)
echo Client PFX:    client.pfx (pass: Client123!)
echo.
pause
```

---

## Kiểm Tra Kết Quả

Sau khi chạy xong, thư mục `Certificates/` sẽ có:

```
Certificates/
├── ca-cert.pem      ← CA cert (PEM)
├── ca-cert.srl      ← Serial number (tự động tạo)
├── ca-key.pem       ← CA private key (BẢO MẬT)
├── ca.cer           ← CA cert (DER - dùng trong code)
├── server-cert.pem  ← Server cert
├── server-key.pem   ← Server private key
├── server.pfx       ← Server cert + key (dùng trong code)
├── server.ext       ← Config file
├── client-cert.pem  ← Client cert
├── client-key.pem   ← Client private key
├── client.pfx       ← Client cert + key (dùng trong code)
└── client.ext       ← Config file
```

### Kiểm tra nhanh:

```bash
# Xem thông tin server.pfx
openssl pkcs12 -info -in server.pfx -passin pass:Server123! -noout

# Kiểm tra certificate còn hạn không
openssl x509 -in server-cert.pem -noout -text | find "Not After"
```

---

## Lưu Ý Quan Trọng

| Vấn đề | Mô tả |
|--------|-------|
| **Password mặc định** | Server: `Server123!`, Client: `Client123!` |
| **SubjectAltName** | Nếu kết nối qua LAN, thêm IP vào `server.ext` |
| **Hạn certificate** | 1 năm. Hết hạn phải tạo lại |
| **File .pfx** | Chứa cả certificate và private key → **bảo vệ bằng password** |
| **Git** | Đã có `.gitignore` loại trừ `*.pfx`, `ca-key.pem` ra khỏi commit |
| **OpenSSL trên Windows** | Nhớ thêm `C:\Program Files\OpenSSL-Win64\bin\` vào PATH |

---

## Troubleshooting

### Lỗi: "Unable to load config info"
**Nguyên nhân:** OpenSSL không tìm thấy file cấu hình.
**Fix:** 
```bash
openssl req -x509 -new -nodes -key ca-key.pem -sha256 -days 3650 -out ca-cert.pem -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=CA" -config "C:\Program Files\OpenSSL-Win64\bin\openssl.cfg"
```

### Lỗi: "The system cannot find the file specified" (khi chạy)
**Nguyên nhân:** File .pfx không được copy vào thư mục output.
**Fix:** Build lại project (đã thêm `Content Include` vào `.csproj`).

### Lỗi: "Certificate validation failed"
**Nguyên nhân:** Certificate không khớp với CA.
**Fix:** Đảm bảo dùng đúng CA để ký tất cả certificate.