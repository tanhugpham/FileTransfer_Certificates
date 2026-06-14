# 🔐 Tổng Quan Kiến Trúc Security

## Giới Thiệu

Bảo mật (Security) là lớp quan trọng nhất của dự án. Hệ thống sử dụng **3 lớp bảo vệ** để đảm bảo an toàn cho dữ liệu người dùng.

## 3 Lớp Bảo Vệ

```
┌─────────────────────────────────────────────────────┐
│  LỚP 1: XÁC THỰC (Authentication)                   │
│  ├── mTLS (Mutual TLS) - Xác thực máy               │
│  └── BCrypt - Xác thực người dùng                    │
├─────────────────────────────────────────────────────┤
│  LỚP 2: MÃ HÓA TRUYỀN (Transport Encryption)        │
│  ├── TLS 1.2 - Mã hóa toàn bộ kết nối              │
│  └── AES-256 - Mã hóa từng chunk file               │
├─────────────────────────────────────────────────────┤
│  LỚP 3: KIỂM SOÁT TRUY CẬP (Access Control)        │
│  ├── Session Management - Theo dõi phiên đăng nhập  │
│  ├── Private Storage - Mỗi user có thư mục riêng     │
│  └── Share Code - Chia sẻ file có kiểm soát         │
└─────────────────────────────────────────────────────┘
```

## Chi Tiết Từng Lớp

### Lớp 1: Xác Thực (Authentication)

**1. mTLS (Mutual TLS)**
- Cả Client và Server đều phải có Certificate
- CA (Certificate Authority) ký cho cả hai bên
- Khi kết nối, cả hai đều kiểm tra certificate của nhau
- Nếu một bên không có certificate hợp lệ → từ chối kết nối

**2. BCrypt Password Hashing**
- Mật khẩu không bao giờ được lưu dưới dạng plaintext
- BCrypt tự động tạo Salt (nhiễu) cho mỗi mật khẩu
- Kể cả khi database bị lộ, attacker không thể đọc được mật khẩu

### Lớp 2: Mã Hóa Truyền (Transport Encryption)

**1. TLS 1.2 (mTLS)**
- Mã hóa TOÀN BỘ dữ liệu trên đường truyền
- Ngăn chặn Man-in-the-Middle (MITM)
- Xác thực hai chiều (Server xác thực Client và ngược lại)

**2. AES-256 Encryption**
- Mã hóa từng chunk (64KB) của file
- Key được lưu trong App.config
- Ngay cả khi TLS bị phá, dữ liệu vẫn được mã hóa

### Lớp 3: Kiểm Soát Truy Cập

**1. Session Management**
- Khi login thành công, Server lưu session
- Mỗi request đều kiểm tra username từ session
- Logout sẽ xóa session

**2. Private Storage**
- Mỗi user có một thư mục riêng: `Storage/{username}/`
- User A không thể truy cập file của User B
- Server kiểm tra quyền trước khi cho download

**3. Share Code**
- File chỉ được chia sẻ với user cụ thể
- Share Code là mã ngẫu nhiên, khó đoán
- Có giới hạn username được phép download

## Luồng Bảo Mật Khi Kết Nối

```
Client                          Server
  │                               │
  │──── 1. TCP Connect ──────────►│
  │                               │
  │──── 2. TLS Handshake ────────►│
  │     - Gửi Client Certificate  │
  │     - Server gửi Certificate  │
  │     - Cả hai xác thực nhau    │
  │◄─── TLS Established ──────────│
  │                               │
  │──── 3. Login ────────────────►│
  │     - Gửi username + password │
  │     - Server hash + so sánh   │
  │◄─── Login Response ───────────│
  │                               │
  │──── 4. Upload File ──────────►│
  │     - File chunk → AES Encrypt│
  │     → TLS Encrypt → Server    │
  │     - Server → TLS Decrypt    │
  │     → AES Decrypt → Save Disk │
  │                               │
```

## File Liên Quan

| File | Vai trò |
|------|---------|
| `Shared/Security/CertificateHelper.cs` | Load Certificate từ file |
| `Shared/Security/CertificateValidation.cs` | Kiểm tra Certificate hợp lệ |
| `Shared/Security/AesEncryptionHelper.cs` | Mã hóa AES-256 |
| `Server/Services/AuthService.cs` | Xác thực người dùng |
| `Server/Networking/TcpServer.cs` | TLS Handshake + Validate |
| `Client/Networking/TcpClientService.cs` | TLS Handshake + Validate |

## Kết Luận

Hệ thống sử dụng **3 lớp bảo vệ** độc lập:
1. Nếu TLS bị phá → AES vẫn bảo vệ file
2. Nếu database bị lộ → BCrypt bảo vệ mật khẩu
3. Nếu certificate bị lộ → mTLS yêu cầu cả hai bên

Đây gọi là **Defense in Depth** (Phòng thủ theo chiều sâu).