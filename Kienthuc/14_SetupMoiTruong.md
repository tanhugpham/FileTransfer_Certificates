# 🛠️ 14 - Hướng Dẫn Setup Môi Trường

## Cài đặt từ A-Z để chạy được project

---

## 📋 MỤC LỤC

- [1. Yêu cầu hệ thống](#1-yêu-cầu-hệ-thống)
- [2. Cài đặt Visual Studio 2022](#2-cài-đặt-visual-studio-2022)
- [3. Cài đặt .NET 8 SDK](#3-cài-đặt-net-8-sdk)
- [4. Cài đặt MySQL](#4-cài-đặt-mysql)
- [5. Cài đặt Git](#5-cài-đặt-git)
- [6. Clone project](#6-clone-project)
- [7. Cấu hình MySQL Database](#7-cấu-hình-mysql-database)
- [8. Cấu hình App.config](#8-cấu-hình-appconfig)
- [9. Build project](#9-build-project)
- [10. Kiểm tra cài đặt thành công](#10-kiểm-tra-cài-đặt-thành-công)
- [11. Troubleshooting cài đặt](#11-troubleshooting-cài-đặt)

---

## 1. Yêu cầu hệ thống

### 💻 Tối thiểu

| Thành phần | Yêu cầu |
|-----------|---------|
| **Hệ điều hành** | Windows 10/11 (64-bit) |
| **RAM** | 8 GB |
| **Ổ cứng** | 10 GB trống |
| **CPU** | Intel Core i3 hoặc tương đương |
| **Kết nối mạng** | LAN (có dây hoặc WiFi) |

### 🚀 Khuyến nghị

| Thành phần | Yêu cầu |
|-----------|---------|
| **Hệ điều hành** | Windows 11 |
| **RAM** | 16 GB |
| **Ổ cứng** | SSD 256 GB |
| **CPU** | Intel Core i5/i7 |
| **Visual Studio** | 2022 Community/Professional |

### 📦 Phần mềm cần cài

| Phần mềm | Phiên bản | Dung lượng | Link tải |
|-----------|-----------|------------|----------|
| Visual Studio 2022 | Community | ~4 GB | https://visualstudio.microsoft.com/ |
| .NET 8 SDK | 8.0.x | ~250 MB | https://dotnet.microsoft.com/download |
| MySQL | 8.0+ | ~500 MB | https://dev.mysql.com/downloads/ |
| MySQL Workbench | 8.0+ | ~300 MB | https://dev.mysql.com/downloads/workbench/ |
| Git | Latest | ~50 MB | https://git-scm.com/ |

---

## 2. Cài đặt Visual Studio 2022

### Bước 1: Tải Visual Studio

1. Vào https://visualstudio.microsoft.com/
2. Click **Download Visual Studio** → Chọn **Community 2022** (miễn phí)
3. Mở file tải về: `vs_community.exe`

### Bước 2: Chọn Workloads

Khi cài đặt, chọn các **Workloads** sau:

```text
☑ ASP.NET and web development
☑ .NET desktop development
☑ Data storage and processing
☑ .NET Core cross-platform development
```

**Giải thích:**
- **.NET desktop development**: Cần cho WPF Client (giao diện desktop)
- **Data storage and processing**: Cần cho Entity Framework + MySQL
- **ASP.NET**: Cần cho các component web nếu có

### Bước 3: Kiểm tra cài đặt

Sau khi cài, mở Visual Studio:
1. File → New → Project
2. Tìm "Console App" → Chọn C# Console App
3. Nếu thấy .NET 8.0 trong dropdown → OK

---

## 3. Cài đặt .NET 8 SDK

### Bước 1: Tải .NET 8

1. Vào https://dotnet.microsoft.com/en-us/download/dotnet/8.0
2. Chọn **.NET SDK 8.0.x** (bản mới nhất)
3. Chọn hệ điều hành Windows → Tải file .exe

### Bước 2: Kiểm tra cài đặt

Mở **Command Prompt** (cmd) và gõ:

```bash
dotnet --version
# Kết quả: 8.0.xxx

dotnet --list-sdks
# Kết quả: 8.0.xxx [C:\Program Files\dotnet\sdk]
```

Nếu thấy số phiên bản → Cài đặt thành công ✅

---

## 4. Cài đặt MySQL

### 🐬 MySQL Server

1. Vào https://dev.mysql.com/downloads/installer/
2. Tải **MySQL Installer for Windows**
3. Chạy file tải về

**Trong quá trình cài đặt:**

```text
Setup Type: Chọn "Server only" (hoặc "Full")
Product: MySQL Server 8.0.x

Type and Networking:
  Config Type: Development Machine
  Port: 3306 (mặc định)

Authentication Method:
  Use Strong Password Encryption  ☑ (mặc định)

Accounts and Roles:
  Root Password: [NHẬP MẬT KHẨU ROOT] 
  Ví dụ: Root@123456 (GHI NHỚ!)

Windows Service:
  Configure as Windows Service ☑
  Start automatically ☑
```

### 🖥️ MySQL Workbench (QUAN TRỌNG)

1. Nếu chưa cài, tải từ https://dev.mysql.com/downloads/workbench/
2. Cài đặt mặc định
3. Mở Workbench → Kết nối với MySQL:
   - Host: 127.0.0.1
   - Port: 3306
   - User: root
   - Password: [mật khẩu đã đặt]

### 📝 Kiểm tra MySQL hoạt động

```bash
# Mở Command Prompt
mysql -u root -p
# Nhập password
# Nếu thấy mysql> → Thành công!
```

---

## 5. Cài đặt Git

1. Vào https://git-scm.com/download/win
2. Tải và cài đặt (mặc định)
3. Kiểm tra:

```bash
git --version
# Kết quả: git version 2.xx.x
```

---

## 6. Clone project

### 📥 Tải source code

```bash
# Mở Command Prompt hoặc Git Bash
cd C:\Users\[YourName]\Desktop
git clone https://github.com/tanhugpham/TransferFile_CA.git
cd TransferFile_CA
```

**Cấu trúc sau khi clone:**

```text
C:\Users\[You]\Desktop\TransferFile_CA\
├── FileTransfer.CA/
├── FileTransfer.Server/
├── FileTransfer.Client/
├── FileTransfer.Shared/
├── FileTransferSolution.sln
└── README.md
```

### 📂 Hoặc mở trực tiếp từ VS

1. Mở Visual Studio 2022
2. File → Open → Project/Solution
3. Chọn file `FileTransferSolution.sln`
4. Click Open

---

## 7. Cấu hình MySQL Database

### 🏗️ Tạo Database

Mở **MySQL Workbench** hoặc command line:

```sql
-- 1. Tạo database
CREATE DATABASE FileTransferDB;
USE FileTransferDB;

-- 2. Tạo user riêng cho app (KHÔNG dùng root)
CREATE USER 'ft_user'@'localhost' IDENTIFIED BY 'Str0ng!Pass123';
GRANT SELECT, INSERT, UPDATE, DELETE ON FileTransferDB.* TO 'ft_user'@'localhost';

-- 3. Apply quyền
FLUSH PRIVILEGES;

-- 4. Kiểm tra
SHOW DATABASES;
SELECT User, Host FROM mysql.user;
```

### 📋 Tạo Tables

Chạy script SQL từ project:

```bash
# File SQL schema nằm ở:
FileTransfer.Server/Database/mysql_schema.sql
```

Mở file đó và chạy trong MySQL Workbench.

Script sẽ tạo các bảng:
- `Users`
- `ClientSessions`
- `FileTransferStates`
- `TransferHistories`

---

## 8. Cấu hình App.config

### 📝 File cấu hình Server

Mở file: `FileTransfer.Server/App.config`

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <connectionStrings>
    <add name="MySQLConnection" 
         connectionString="Server=localhost;
                           Database=FileTransferDB;
                           User Id=ft_user;
                           Password=Str0ng!Pass123;
                           SSL Mode=None;"
         providerName="MySql.Data.MySqlClient"/>
  </connectionStrings>
  
  <appSettings>
    <add key="ServerPort" value="9000" />
    <add key="CAPort" value="9443" />
    <add key="CAAddress" value="127.0.0.1" />
    <add key="StoragePath" value="Storage" />
    <add key="ServerCertificatePath" value="certificates/server_cert.pfx" />
    <add key="ServerCertificatePassword" value="your_password" />
  </appSettings>
</configuration>
```

> **⚠️ LƯU Ý**: Thay `Str0ng!Pass123` bằng mật khẩu MySQL bạn đã tạo!

---

## 9. Build project

### 🛠️ Build từ Visual Studio

1. Mở solution `FileTransferSolution.sln`
2. Right-click solution → **Build Solution** (Ctrl+Shift+B)
3. Chờ build hoàn tất (1-2 phút)

### 🛠️ Build từ Command Line

```bash
# Build toàn bộ solution
dotnet build FileTransferSolution.sln

# Build riêng từng project
dotnet build FileTransfer.CA
dotnet build FileTransfer.Server
dotnet build FileTransfer.Shared
dotnet build FileTransfer.Client
```

### ✅ Build thành công khi:

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

---

## 10. Kiểm tra cài đặt thành công

### ✅ Checklist

| Hạng mục | Trạng thái | Kiểm tra bằng |
|----------|-----------|---------------|
| Visual Studio 2022 | ☐ | Mở được VS |
| .NET 8 SDK | ☐ | `dotnet --version` |
| MySQL Server | ☐ | `mysql -u root -p` |
| MySQL Workbench | ☐ | Workbench mở được |
| Git | ☐ | `git --version` |
| Clone project | ☐ | Thấy thư mục project |
| Database created | ☐ | `SHOW DATABASES;` thấy FileTransferDB |
| Build thành công | ☐ | 0 error, 0 warning |
| App.config đúng | ☐ | Connection string đúng |

Nếu tất cả ✅ → **Bạn đã sẵn sàng chạy project!** 🎉

---

## 11. Troubleshooting cài đặt

### ❌ Lỗi 1: "dotnet không phải là lệnh"

```text
Lỗi: 'dotnet' is not recognized as an internal or external command

Nguyên nhân: .NET SDK chưa được thêm vào PATH

Cách fix:
  1. Mở Control Panel → System → Advanced system settings
  2. Environment Variables
  3. System Variables → Path → Edit
  4. Thêm: C:\Program Files\dotnet\
  5. OK và mở lại cmd
```

### ❌ Lỗi 2: "Can't connect to MySQL"

```text
Lỗi: Can't connect to MySQL server on '127.0.0.1' (10061)

Nguyên nhân: MySQL service chưa chạy

Cách fix:
  1. Mở Services (services.msc)
  2. Tìm "MySQL80" hoặc "MySQL"
  3. Right-click → Start
  4. Nếu không có: Cài lại MySQL, chọn "Configure as Windows Service"
```

### ❌ Lỗi 3: "Access denied for user"

```text
Lỗi: Access denied for user 'ft_user'@'localhost'

Nguyên nhân: Sai mật khẩu hoặc chưa tạo user

Cách fix:
  -- Đăng nhập bằng root
  mysql -u root -p
  
  -- Tạo lại user
  DROP USER IF EXISTS 'ft_user'@'localhost';
  CREATE USER 'ft_user'@'localhost' IDENTIFIED BY 'Str0ng!Pass123';
  GRANT ALL PRIVILEGES ON FileTransferDB.* TO 'ft_user'@'localhost';
  FLUSH PRIVILEGES;
```

### ❌ Lỗi 4: "Build failed - NuGet packages missing"

```text
Lỗi: The type or namespace name 'MySql' could not be found

Nguyên nhân: Thiếu NuGet packages

Cách fix:
  1. Right-click solution → Restore NuGet Packages
  2. Hoặc: dotnet restore
  3. Build lại
```

### ❌ Lỗi 5: "Port 9000 already in use"

```text
Lỗi: Only one usage of each socket address is normally permitted

Nguyên nhân: Port 9000 đã có app khác dùng

Cách fix:
  1. Tìm app đang dùng port 9000:
     netstat -ano | findstr :9000
  2. Kill process: taskkill /PID [PID] /F
  3. Hoặc đổi port trong App.config
```

---

## 📝 Tổng kết

### ✅ Sau khi hoàn thành, bạn có:

1. **Visual Studio 2022** - IDE để code
2. **.NET 8 SDK** - Framework để chạy C#
3. **MySQL** - Database
4. **Git** - Quản lý phiên bản
5. **Source code** - Project đã clone
6. **Database** - Đã tạo và cấu hình
7. **Build thành công** - Code sẵn sàng chạy

### 🎯 Tiếp theo

Đọc **[15_HuongDanBuild.md](15_HuongDanBuild.md)** để biết cách build chi tiết.

Sau đó đọc **[16_HuongDanChayLAN.md](16_HuongDanChayLAN.md)** để chạy thử trên LAN.

### 💡 Lời khuyên

> **Nếu gặp lỗi, đừng hoảng!**
> Hầu hết lỗi cài đặt đều do:
> 1. Thiếu .NET SDK
> 2. MySQL chưa chạy
> 3. Sai connection string
> 4. Port bị trùng
> 
> Kiểm tra từng bước trong checklist trên và bạn sẽ giải quyết được.