# 🚀 Hướng Dẫn Chạy Dự Án

## Yêu Cầu Hệ Thống

- Windows 10/11
- Visual Studio 2019 trở lên (hoặc MSBuild)
- .NET Framework 4.7.2 SDK
- PostgreSQL (hoặc kết nối đến server Render có sẵn)
- OpenSSL (để tạo certificate)

## Các Bước Cài Đặt

### Bước 1: Clone dự án

```bash
git clone https://github.com/tanhugpham/NHOM_FTP.git
cd NHOM_FTP
```

### Bước 2: Thiết lập Database

1. Tạo database PostgreSQL
2. Chạy script `FileTransfer.Server/Database/mysql_schema.sql` để tạo bảng
3. Cấu hình connection string trong `App.config`:
```xml
<connectionStrings>
    <add name="PostgreSqlConnection"
         connectionString="Server=your-server;Port=5432;Database=filetransfer;
                           Uid=your-user;Password=your-password;" />
</connectionStrings>
```

### Bước 3: Thiết lập Certificate (mTLS)

Xem hướng dẫn chi tiết tại: `docs/handover/MTLS_SETUP_GUIDE.md`

Tóm tắt:
1. Tạo CA certificate
2. Tạo Server certificate (ký bởi CA)
3. Tạo Client certificate (ký bởi CA)
4. Cấu hình đường dẫn trong `App.config`

### Bước 4: Thiết lập AES Key

Tạo AES-256 key và thêm vào `App.config`:
```xml
<add key="AesKey" value="your-base64-encoded-32-byte-key" />
```

### Bước 5: Build và Chạy

**Server:**
```bash
dotnet build FileTransfer.Server
# Chạy FileTransfer.Server.exe
```

**Client:**
- Mở solution trong Visual Studio
- Build solution
- Chạy FileTransfer.Client project

## Cấu hình App.config

### Server (`FileTransfer.Server/App.config`)

```xml
<appSettings>
    <!-- Certificate paths -->
    <add key="ServerCertificatePath" value="Certificates\server.pfx"/>
    <add key="CACertificatePath" value="Certificates\ca.cer"/>
    
    <!-- AES Key (256-bit, Base64 encoded) -->
    <add key="AesKey" value="your-base64-key-here"/>
</appSettings>

<connectionStrings>
    <add name="PostgreSqlConnection"
         connectionString="..."/>
</connectionStrings>
```

### Client (`FileTransfer.Client/App.config`)

```xml
<appSettings>
    <add key="ClientCertificatePath" value="Certificates\client.pfx"/>
    <add key="CACertificatePath" value="Certificates\ca.cer"/>
</appSettings>
```

## Chạy và Kiểm Tra

### Server
1. Mở `FileTransfer.Server.exe`
2. Port mặc định: 9000
3. Click **Start Server**
4. Quan sát Online Clients và Activity Logs

### Client
1. Mở `FileTransfer.Client.exe`
2. Nhập IP: 127.0.0.1 (nếu chạy local)
3. Nhập Port: 9000
4. Click **Connect**
5. Register tài khoản mới
6. Login
7. Upload file, Download file, tạo Share Code

## Các Lỗi Thường Gặp

### "Failed to load certificate"
- Kiểm tra đường dẫn certificate trong App.config
- Đảm bảo file .pfx tồn tại

### "TLS handshake failed"
- Kiểm tra certificate còn hạn không
- Kiểm tra CA có khớp không

### "Not connected"
- Kiểm tra server đã start chưa
- Kiểm tra port có đúng không

### "Cannot find table"
- Chạy script SQL để tạo bảng