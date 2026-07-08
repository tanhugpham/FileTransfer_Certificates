# 🏗️ 01 - Kiến Trúc Tổng Quan Hệ Thống

## Kiến trúc 4 thành phần - Mô hình Client-Server với CA và mTLS

---

## 📋 MỤC LỤC

- [1. Kiến trúc tổng thể](#1-kiến-trúc-tổng-thể)
- [2. Sơ đồ kiến trúc](#2-sơ-đồ-kiến-trúc)
- [3. Giải thích từng tầng](#3-giải-thích-từng-tầng)
- [4. Luồng dữ liệu](#4-luồng-dữ-liệu)
- [5. Tại sao thiết kế như vậy?](#5-tại-sao-thiết-kế-như-vậy)
- [6. Nếu bỏ một thành phần thì sao?](#6-nếu-bỏ-một-thành-phần-thì-sao)
- [7. Tổng kết](#7-tổng-kết)

---

## 1. Kiến trúc tổng thể

Hệ thống được thiết kế theo mô hình **Client-Server truyền thống**, nhưng được **bọc thép** bằng:

1. **Lớp bảo mật thứ 1**: Mutual TLS (mTLS) - Xác thực lẫn nhau
2. **Lớp bảo mật thứ 2**: AES/RSA Hybrid Encryption - Mã hóa dữ liệu
3. **Lớp quản lý truy cập**: DTO + Server-only Database Access

### 🎯 Nguyên tắc thiết kế cốt lõi

```
KHÔNG BAO GIỜ tin tưởng client 100%
LUÔN LUÔN kiểm tra mọi thứ ở server
MỌI THỨ đều phải được xác thực và mã hóa
```

---

## 2. Sơ đồ kiến trúc

```text
                    ╔══════════════════════════╗
                    ║   FileTransfer.CA        ║
                    ║   (Certificate Authority)║
                    ║   Port: 9443             ║
                    ║                          ║
                    ║  - Root CA (RSA 4096)    ║
                    ║  - Sign certificates     ║
                    ║  - Validate identities   ║
                    ╚═════════════╤════════════╝
                                 │
                    ╔════════════╪══════════════════╗
                    ║            │  (1) Request     ║
                    ║            │  certificate     ║
                    ║  ┌─────────┴─────────┐       ║
                    ║  │   TLS Handshake   │       ║
                    ║  │  (Mutual TLS)     │       ║
                    ║  └─────────┬─────────┘       ║
                    ║            │                  ║
    ╔═══════════════╪════════════╪═══════════════╗  ║
    ║  Client       │            │  Server       ║  ║
    ║  (WPF App)    │  (3) File  │  (WinForms)   ║  ║
    ║               │  Transfer  │               ║  ║
    ║  - Upload     ◄────────────►  - Receive    ║  ║
    ║  - Download   │  TCP:9000  │  - Serve      ║  ║
    ║  - Resume     │            │  - Auth       ║  ║
    ║  - MultiFile  │            │  - Log        ║  ║
    ╚═══════════════╝            ╚═══════╤═══════╝  ║
                                        │          ║
                               (4) Query│          ║
                                        ▼          ║
                               ┌─────────────────┐ ║
                               │    MySQL DB     │ ║
                               │  (Server Only)  │ ║
                               │                 │ ║
                               │ - Users         │ ║
                               │ - Sessions      │ ║
                               │ - Files         │ ║
                               │ - History       │ ║
                               └─────────────────┘ ║
                               ╚════════════════════╝
```

### Giải thích sơ đồ:

| Số | Bước | Mô tả |
|----|------|-------|
| 1️⃣ | **Certificate Request** | Client gửi yêu cầu xin cấp certificate đến CA (port 9443) |
| 2️⃣ | **TLS Handshake** | Client và Server bắt tay, xác thực lẫn nhau qua mTLS |
| 3️⃣ | **File Transfer** | Dữ liệu file được truyền qua kết nối đã được mã hóa TLS (port 9000) |
| 4️⃣ | **Database Query** | Chỉ Server mới được phép truy vấn MySQL database |

---

## 3. Giải thích từng tầng

### 🏰 Tầng 1: Transport Layer Security (TLS)

```text
┌──────────────────────────────────────────────────┐
│                 TLS Tunnel                       │
│  ┌────────────┐         ┌────────────────────┐  │
│  │   Client   │ ◄─────► │      Server        │  │
│  │ Certificate│         │  Certificate       │  │
│  └────────────┘         └────────────────────┘  │
│                                                  │
│  Tất cả dữ liệu đều được mã hóa ở tầng này       │
└──────────────────────────────────────────────────┘
```

**Vai trò**: 
- Giống như **đường hầm bọc thép** nối giữa Client và Server
- Mọi dữ liệu đi qua đây đều được mã hóa
- Tin tặc không thể đọc được dữ liệu đang truyền

### 🔐 Tầng 2: Mutual Authentication (mTLS)

```text
┌──────────────┐                    ┌──────────────────┐
│   Client     │                    │    Server        │
│              │                    │                  │
│  "Tôi là     │────[Cert]────────►│  Kiểm tra cert   │
│  Client A"   │                    │  có hợp lệ ko?   │
│              │◄───[Cert]─────────│  "Tôi là Server"  │
│  Kiểm tra    │                    │                  │
│  cert server │                    │                  │
└──────────────┘                    └──────────────────┘
```

**Vai trò**:
- **Cả 2 bên** đều phải chứng minh danh tính
- Không chỉ server kiểm tra client, mà client cũng kiểm tra server
- Chặn **Man-in-the-Middle** (kẻ đứng giữa) tấn công

### 🗄️ Tầng 3: Database Layer

```text
┌──────────┐     ┌──────────┐     ┌──────────┐
│  Client  │     │  Server  │     │  MySQL   │
│          │     │          │     │          │
│    ❌    │────►│    ✅    │────►│   DB     │
│  Không   │     │  Được    │     │          │
│  truy cập│     │  phép    │     │          │
│  DB      │     │  query   │     │          │
└──────────┘     └──────────┘     └──────────┘
```

**Vai trò**:
- **Chỉ Server** mới được kết nối database
- Client muốn lấy dữ liệu → gửi yêu cầu → Server xử lý → trả kết quả
- Ngăn chặn **SQL Injection** và truy cập trái phép

---

## 4. Luồng dữ liệu

### 📤 Upload File - Luồng chi tiết

```text
Client                          Server                     MySQL
  │                               │                         │
  │ 1. Connect (mTLS)             │                         │
  │══════════════════════════════►│                         │
  │ 2. Login (username+password)  │                         │
  │══════════════════════════════►│                         │
  │                               │ 3. Verify user          │
  │                               │════════════════════════►│
  │                               │◄════════════════════════│
  │ 4. Login success              │                         │
  │◄══════════════════════════════│                         │
  │                               │                         │
  │ 5. Upload request (file info) │                         │
  │══════════════════════════════►│                         │
  │                               │ 6. Create file record   │
  │                               │════════════════════════►│
  │                               │◄════════════════════════│
  │ 7. Ready to receive           │                         │
  │◄══════════════════════════════│                         │
  │                               │                         │
  │ === START CHUNK LOOP ===      │                         │
  │ 8. Send chunk (AES encrypted) │                         │
  │══════════════════════════════►│ 9. Decrypt chunk        │
  │                               │ 10. Write to disk       │
  │ 11. Ack chunk received        │                         │
  │◄══════════════════════════════│                         │
  │ === END CHUNK LOOP ===        │                         │
  │                               │                         │
  │ 12. Upload complete           │                         │
  │══════════════════════════════►│                         │
  │                               │ 13. Update DB record    │
  │                               │════════════════════════►│
  │ 14. Success response          │                         │
  │◄══════════════════════════════│                         │
```

### 📥 Download File - Luồng chi tiết

```text
Client                          Server                     MySQL
  │                               │                         │
  │ 1. Request file list          │                         │
  │══════════════════════════════►│                         │
  │                               │ 2. Query files for user │
  │                               │════════════════════════►│
  │                               │◄════════════════════════│
  │ 3. Return file list           │                         │
  │◄══════════════════════════════│                         │
  │                               │                         │
  │ 4. Select file to download    │                         │
  │══════════════════════════════►│                         │
  │                               │ 5. Check file exists    │
  │                               │ 6. Start reading file   │
  │                               │                         │
  │ === START CHUNK LOOP ===      │                         │
  │ 7. Send chunk (AES encrypted) │                         │
  │◄══════════════════════════════│                         │
  │ 8. Decrypt and save chunk     │                         │
  │ 9. Ack chunk received         │                         │
  │══════════════════════════════►│                         │
  │ === END CHUNK LOOP ===        │                         │
  │                               │                         │
  │ 10. Download complete         │                         │
  │══════════════════════════════►│                         │
  │                               │ 11. Update download log │
  │                               │════════════════════════►│
```

---

## 5. Tại sao thiết kế như vậy?

### ❓ Tại sao dùng CA riêng thay vì CA công cộng (Let's Encrypt)?

| CA Công cộng | CA Riêng (Project này) |
|--------------|------------------------|
| Phải có domain thật | Chỉ cần IP, không cần domain |
| Public trên Internet | Private, chỉ dùng trong LAN |
| Ai cũng có thể request | Chỉ admin mới cấp được |
| Phải renew tự động | Chủ động kiểm soát |

**Kết luận**: Với mạng LAN nội bộ, CA riêng là lựa chọn ĐÚNG ĐẮN.

### ❓ Tại sao client không được truy cập database?

```text
NẾU client được truy cập database:
  Client có thể:
  - Xem password của người khác
  - Xóa database
  - Sửa điểm số, dữ liệu
  - Thêm user giả mạo
  - Đánh cắp toàn bộ dữ liệu

GIẢI PHÁP: Server làm trung gian
  Client → Yêu cầu → Server → Kiểm tra → DB → Trả kết quả
```

### ❓ Tại sao dùng cả mTLS và AES?

| Lớp bảo vệ | Bảo vệ chống lại | Ví dụ |
|-----------|------------------|-------|
| **mTLS** | Kết nối giả mạo | Kẻ tấn công giả làm client |
| **AES** | Dữ liệu bị đánh cắp | Tin tặc đọc được chunk |
| **RSA** | Key AES bị lộ | Key AES gửi không an toàn |

Cả 3 lớp bảo vệ **3 điều khác nhau**, không thể thay thế cho nhau.

---

## 6. Nếu bỏ một thành phần thì sao?

### 🚫 Nếu bỏ CA

```text
┌──────────────┐     ┌──────────────┐
│  Hacker      │     │  Server      │
│              │     │              │
│  "Em là      │────►│  "OK, vào    │
│   client A"  │     │   đi em"     │
│              │     │              │
│  (Giả mạo)   │     │  (Không      │
│              │     │   kiểm tra)  │
└──────────────┘     └──────────────┘

Hậu quả: Bất kỳ ai cũng có thể kết nối và đánh cắp dữ liệu
```

### 🚫 Nếu bỏ mTLS (chỉ dùng username/password)

```text
┌──────────────┐     ┌──────────────┐
│  Hacker      │     │  Server      │
│              │     │              │
│  Sniff mạng  │────►│  Password    │
│  Lấy được    │     │  của user A  │
│  password    │     │              │
│              │     │  "Đăng nhập  │
│              │     │   thành công"│
└──────────────┘     └──────────────┘

Hậu quả: Password bị lộ → Ai cũng đăng nhập được
```

### 🚫 Nếu bỏ AES/RSA

```text
File gửi đi ở dạng plaintext (không mã hóa):

  [Hello, this is my file content...]
  ↑
  Tin tặc có thể đọc được nội dung

Hậu quả: Dữ liệu nhạy cảm bị lộ
```

### 🚫 Nếu bỏ DTO (dùng query trực tiếp)

```text
Client gửi: "SELECT * FROM Users WHERE password='abc'"
Server chạy: OK, trả về toàn bộ database

Hậu quả: SQL Injection, lộ toàn bộ database
```

---

## 7. Bảng tổng kết kiến trúc

| Thành phần | Công nghệ | Port | Vai trò |
|-----------|-----------|------|---------|
| **CA** | .NET 8 Console | 9443 | Cấp chứng chỉ, ký certificate |
| **Server** | .NET 8 WinForms | 9000 | Nhận/xử lý yêu cầu, quản lý DB |
| **Client** | .NET 8 WPF | - | UI người dùng, gửi/nhận file |
| **Shared** | .NET 8 Library | - | Code dùng chung (DTO, mã hóa) |
| **Database** | MySQL | 3306 | Lưu user, file, lịch sử |

### 🔑 Nguyên tắc vàng của kiến trúc:

1. **Defense in Depth** (Phòng thủ theo chiều sâu): Nhiều lớp bảo vệ
2. **Least Privilege** (Đặc quyền tối thiểu): Client chỉ làm được những gì cần
3. **Zero Trust** (Không tin tưởng ai): Kiểm tra mọi thứ
4. **Server Authority** (Server là trung tâm): Mọi quyết định đều do server

---

## 📝 Tổng kết

### ✅ Bạn đã học được:

1. **Kiến trúc 4 tầng**: Transport → Authentication → Application → Data
2. **Luồng upload/download** file chi tiết
3. **Tại sao** thiết kế như vậy
4. **Hậu quả** nếu bỏ một thành phần

### 🎯 Tiếp theo:

Đọc **[02_GiaiThichCA_TLS_SSL.md](02_GiaiThichCA_TLS_SSL.md)** để hiểu CA và TLS là gì, hoạt động thế nào.

### 📝 Từ khóa:

| Thuật ngữ | Ý nghĩa |
|-----------|---------|
| **Defense in Depth** | Phòng thủ nhiều lớp |
| **Least Privilege** | Cấp quyền tối thiểu |
| **Zero Trust** | Không tin tưởng bất kỳ ai |
| **mTLS** | Mutual TLS - xác thực 2 chiều |
| **Tunnel** | Đường hầm mã hóa |
| **Hybrid Encryption** | Kết hợp AES + RSA |
| **Chunk Loop** | Vòng lặp gửi từng mảnh file |