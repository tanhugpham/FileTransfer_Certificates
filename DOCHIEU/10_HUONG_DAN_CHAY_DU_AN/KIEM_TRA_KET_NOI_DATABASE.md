# 🧪 Kiểm Tra Kết Nối Database Khi Deploy Trên Laptop Khác

## Tình Huống

Bạn đang chạy project trên laptop A (có MySQL). Giờ muốn chạy trên laptop B (chưa có MySQL) và kết nối đến MySQL của laptop A qua mạng LAN.

## Cách 1: Dùng MySQL trên cùng máy (Đơn giản nhất)

### Bước 1: Cài đặt MySQL trên laptop B

Tải và cài MySQL Community Server:
- https://dev.mysql.com/downloads/mysql/
- Chọn phiên bản phù hợp với Windows
- Trong quá trình cài đặt, nhớ **mật khẩu root**

### Bước 2: Tạo database

Mở MySQL Command Line Client hoặc MySQL Workbench, chạy:

```sql
CREATE DATABASE IF NOT EXISTS transferfile_mysql
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
```

### Bước 3: Tạo bảng

Chạy file `FileTransfer.Server/Database/mysql_schema.sql` trong MySQL Workbench hoặc command line:

```bash
mysql -u root -p transferfile_mysql < "FileTransfer.Server/Database/mysql_schema.sql"
```

### Bước 4: Cập nhật App.config

Trong `FileTransfer.Server/App.config`:

```xml
<appSettings>
    <!-- Giữ nguyên các cấu hình khác -->
    
    <!-- Database - chạy local -->
    <add key="DbServer" value="localhost" />
    <add key="DbName" value="transferfile_mysql" />
    <add key="DbUser" value="root" />
    <add key="DbPassword" value="mật_khẩu_bạn_vừa_đặt" />
</appSettings>
```

### Bước 5: Test kết nối bằng file batch

Tạo file `test_mysql_connection.bat`:

```batch
@echo off
echo Đang kiểm tra kết nối MySQL...
echo.
REM Thử ping đến MySQL server
ping localhost -n 1 > nul

REM Thử kết nối MySQL bằng command line
mysql -u root -p -e "SELECT 1 AS test;" 2>&1

if %ERRORLEVEL% equ 0 (
    echo.
    echo ✅ Kết nối MySQL thành công!
) else (
    echo.
    echo ❌ Kết nối thất bại. Kiểm tra:
    echo   - MySQL đã được cài đặt chưa?
    echo   - MySQL service đang chạy chưa?
    echo   - Mật khẩu đúng chưa?
)

pause
```

Hoặc dùng PowerShell:

```powershell
# test_mysql_connection.ps1
try {
    $connection = New-Object MySql.Data.MySqlClient.MySqlConnection
    $connection.ConnectionString = "Server=localhost;Database=transferfile_mysql;Uid=root;Pwd=mật_khẩu;"
    $connection.Open()
    Write-Host "✅ Kết nối MySQL thành công!" -ForegroundColor Green
    $connection.Close()
}
catch {
    Write-Host "❌ Lỗi kết nối: $_" -ForegroundColor Red
}
```

### Bước 6: Build và chạy

```bash
dotnet build FileTransfer.Server
# Chạy FileTransfer.Server.exe
```

---

## Cách 2: Kết nối đến MySQL trên máy khác qua LAN

Dùng khi:
- Laptop A có MySQL server
- Laptop B muốn kết nối đến MySQL của laptop A

### Trên laptop A (Máy có MySQL)

#### Bước 1: Cho phép kết nối từ xa

Mở file cấu hình MySQL:

```bash
# Windows: 
C:\ProgramData\MySQL\MySQL Server 8.0\my.ini
```

Tìm dòng `bind-address` và sửa:

```ini
# Sửa từ:
bind-address = 127.0.0.1

# Thành:
bind-address = 0.0.0.0
```

#### Bước 2: Restart MySQL service

```bash
# Command Prompt (Administrator)
net stop MySQL80
net start MySQL80
```

#### Bước 3: Tạo user cho phép kết nối từ xa

```sql
CREATE USER 'remote_user'@'%' IDENTIFIED BY 'password123';
GRANT ALL PRIVILEGES ON transferfile_mysql.* TO 'remote_user'@'%';
FLUSH PRIVILEGES;
```

#### Bước 4: Tìm IP của laptop A

```bash
ipconfig
# Ví dụ: IPv4 Address. . . . . . . . . . . : 192.168.1.10
```

#### Bước 5: Mở port 3306 trên firewall

```bash
# Command Prompt (Administrator)
netsh advfirewall firewall add rule name="MySQL port" dir=in action=allow protocol=TCP localport=3306
```

### Trên laptop B (Máy chạy Client)

Cập nhật `App.config`:

```xml
<add key="DbServer" value="192.168.1.10" />  <!-- IP của laptop A -->
<add key="DbUser" value="remote_user" />
<add key="DbPassword" value="password123" />
```

### Test kết nối từ laptop B

```bash
# Dùng telnet để kiểm tra port 3306 có mở không
telnet 192.168.1.10 3306

# Nếu telnet không có, bật trong Windows Features
# Hoặc dùng PowerShell:
Test-NetConnection -ComputerName 192.168.1.10 -Port 3306
```

---

## Cách 3: Test Connection bằng C# Code (Tích hợp sẵn vào Server)

Bạn có thể thêm nút **"Test Database Connection"** vào Server Form1.

### Bước 1: Thêm method vào AppDbContext.cs

```csharp
public static bool TestConnection()
{
    try
    {
        using (var db = new AppDbContext())
        {
            return db.Database.CanConnect();
        }
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine("DB Connection failed: " + ex.Message);
        return false;
    }
}
```

### Bước 2: Thêm nút "Test DB" vào Form1

Trong `BuildModernUi()`, thêm button:

```csharp
btnTestDb = CreateButton("Test DB Connection", Color.FromArgb(37, 99, 235), 150);
btnTestDb.Location = new Point(16, 86);
btnTestDb.Click += btnTestDb_Click;
```

```csharp
private void btnTestDb_Click(object sender, EventArgs e)
{
    bool ok = AppDbContext.TestConnection();
    if (ok)
    {
        MessageBox.Show("✅ Kết nối database thành công!", "Success", 
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    else
    {
        MessageBox.Show("❌ Không thể kết nối database.\n\nKiểm tra:\n" +
            "1. MySQL service đang chạy?\n" +
            "2. Thông tin trong App.config đúng?\n" +
            "3. Tên database 'transferfile_mysql' đã tồn tại?",
            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
```

---

## ⚠️ LỖI ĐẶC BIỆT: "Authentication failed because the remote party has closed the transport stream"

### Nguyên nhân

Lỗi này **KHÔNG PHẢI lỗi database**. Đây là lỗi **TLS/mTLS handshake thất bại** giữa Client và Server.

```
Client                              Server
  │                                   │
  │──── TCP Connect ────────────────►│  ✅ OK
  │                                   │
  │──── TLS Handshake ──────────────►│  ❌ THẤT BẠI
  │     Client không có certificate   │
  │     Hoặc certificate không hợp lệ │
  │                                   │
  │◄── "Remote party closed stream" ─│
```

### Cách fix

#### Bước 1: Copy certificate sang máy kia

Trên máy đã chạy được, copy thư mục `Certificates/` sang máy mới **giữ nguyên cấu trúc thư mục**:

```
project_Luat/
├── Certificates/          ← Copy toàn bộ thư mục này
│   ├── ca.cer
│   ├── server.pfx
│   ├── client.pfx
│   └── ...
├── FileTransfer.Server/
│   └── App.config          ← Kiểm tra đường dẫn certificate
└── FileTransfer.Client/
    └── App.config
```

#### Bước 2: Kiểm tra đường dẫn trong App.config

**Server** (`FileTransfer.Server/App.config`):
```xml
<add key="ServerCertificatePath" value="Certificates\server.pfx" />
<add key="CACertificatePath" value="Certificates\ca.cer" />
```

**Client** (`FileTransfer.Client/App.config`):
```xml
<add key="ClientCertificatePath" value="Certificates\client.pfx" />
<add key="CACertificatePath" value="Certificates\ca.cer" />
```

Đường dẫn là **relative** (tính từ thư mục chứa file .exe). Khi build, certificate được copy vào `bin/Debug/Certificates/`.

#### Bước 3: Nếu vẫn lỗi, thử build trước khi chạy

```bash
# Build server
dotnet build FileTransfer.Server

# Build client
# Mở Visual Studio → Build solution
```

#### Bước 4: Kiểm tra certificate còn hạn không

```bash
# Mở file .pfx để xem thông tin
certutil -dump Certificates\server.pfx
```

Nếu certificate hết hạn, xem `docs/handover/MTLS_SETUP_GUIDE.md` để tạo lại.

### Tóm tắt nhanh

| Triệu chứng | Nguyên nhân | Fix |
|------------|------------|-----|
| "authentication failed... closed the transport stream" | ❌ Thiếu certificate trên máy mới | Copy thư mục Certificates/ |
| "The remote certificate is invalid" | ❌ Certificate hết hạn | Tạo lại certificate |
| "TLS handshake failed" | ❌ Sai đường dẫn trong App.config | Sửa đường dẫn |

---

## Các Lỗi Thường Gặp (Database)

### 1. "Host '...' is not allowed to connect to this MySQL server"
**Nguyên nhân:** User MySQL chưa được cấp quyền kết nối từ xa.
**Fix:**
```sql
GRANT ALL PRIVILEGES ON transferfile_mysql.* TO 'root'@'%' IDENTIFIED BY 'password';
FLUSH PRIVILEGES;
```

### 2. "Can't connect to MySQL server on '...' (10061)"
**Nguyên nhân:** MySQL service không chạy hoặc firewall chặn port.
**Fix:**
- Kiểm tra service: `net start MySQL80`
- Mở firewall: `netsh advfirewall firewall add rule ...`

### 3. "Unknown database 'transferfile_mysql'"
**Nguyên nhân:** Chưa tạo database.
**Fix:** Chạy script SQL hoặc:
```sql
CREATE DATABASE transferfile_mysql;
```

### 4. "Authentication plugin 'caching_sha2_password' cannot be loaded"
**Nguyên nhân:** MySQL 8+ dùng plugin xác thực mới.
**Fix:** Tạo user với plugin cũ:
```sql
CREATE USER 'user'@'%' IDENTIFIED WITH mysql_native_password BY 'password';
```

---

## Tóm Tắt Nhanh

| Tình huống | Làm gì? |
|------------|---------|
| **Cài mới trên laptop khác** | Cài MySQL → tạo DB → chạy script → sửa App.config |
| **Kết nối đến MySQL qua LAN** | Sửa bind-address → mở firewall → tạo remote user → sửa IP trong config |
| **Test nhanh kết nối** | Dùng `mysql -u root -p -e "SELECT 1"` hoặc telnet |
| **Lỗi không kết nối được** | Kiểm tra service, firewall, quyền user, tên database |