# 🔐 FileTransfer Certificates - Secure File Transfer with Dynamic CA + mTLS + AES/RSA

[![C#](https://img.shields.io/badge/language-C%23-239120.svg)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

> **Ứng dụng truyền file thời gian thực, bảo mật đa lớp với Dynamic Certificate Authority, Mutual TLS, và Hybrid AES/RSA Encryption.**  
> Real-time secure file transfer with multi-layer security: Dynamic CA, Mutual TLS, and Hybrid AES/RSA Encryption.

---

## 📚 Mục lục

- [Tổng quan](#-tổng-quan)
- [Bài toán & Giải pháp](#-bài-toán--giải-pháp)
- [Kiến trúc tổng thể](#-kiến-trúc-tổng-thể)
- [Các thành phần chính](#-các-thành-phần-chính)
- [Công nghệ sử dụng](#-công-nghệ-sử-dụng)
- [Luồng hoạt động](#-luồng-hoạt-động)
- [Tính năng nổi bật](#-tính-năng-nổi-bật)
- [Hướng dẫn cài đặt & chạy](#-hướng-dẫn-cài-đặt--chạy)
- [Kiến thức bổ sung](#-kiến-thức-bổ-sung)
- [Cấu trúc project](#-cấu-trúc-project)
- [Tài liệu học tập](#-tài-liệu-học-tập)

---

## 🎯 Tổng quan

**FileTransfer Certificates** là một hệ thống truyền file (gửi/nhận) qua mạng LAN hoặc Internet với **bảo mật đa lớp**:

| Lớp bảo mật | Công nghệ | Vai trò |
|:------------|:----------|:--------|
| **Lớp 1 - Danh tính** | **Dynamic Certificate Authority (CA)** | Như "căn cước công dân" cho máy tính - cấp, ký, thu hồi chứng chỉ số động |
| **Lớp 2 - Kênh truyền** | **TLS/SSL (Mutual TLS - mTLS)** | Như "đường hầm bọc thép" - xác thực hai chiều, mã hóa toàn bộ kết nối |
| **Lớp 3 - Dữ liệu** | **Hybrid AES-256 + RSA-4096** | Như "két sắt" cho từng mảnh file - mã hóa từng chunk riêng lẻ |

> 📖 **Tài liệu chi tiết (tiếng Việt)**: Xem thư mục [`Kienthuc/`](Kienthuc/) để hiểu từ cơ bản đến nâng cao.

---

## 💡 Bài toán & Giải pháp

### Vấn đề thực tế

| Tình huống | Vấn đề |
|:-----------|:-------|
| 🏢 **Công ty đa chi nhánh** | Gửi file báo cáo 500MB - 2GB giữa Hà Nội, Đà Nẵng, TP.HCM qua email không được, cloud sợ lộ dữ liệu |
| 🏥 **Bệnh viện gửi hồ sơ** | Hình ảnh X-quang, MRI vài GB, dữ liệu y tế cực kỳ nhạy cảm, cần xác thực chặt chẽ |
| 💻 **Team phát triển phần mềm** | Gửi bản build (.exe, .dll) vài trăm MB, mạng yếu gửi nửa chừng đứt phải gửi lại từ đầu |

### Giải pháp của hệ thống

| Vấn đề | Giải pháp |
|:--------|:----------|
| File quá lớn | Truyền qua TCP socket, chia nhỏ thành chunk **64KB** |
| Bảo mật | **AES-256** từng chunk, kết hợp **RSA-4096** trao đổi key an toàn |
| Xác thực người dùng | **mTLS** (Mutual TLS) - cả client và server phải xuất trình chứng chỉ |
| Cấp chứng chỉ tập trung | **Dynamic CA Server** riêng biệt, cấp/ký/thu hồi chứng chỉ động |
| Mất kết nối | **Resume transfer** - tiếp tục từ chunk cuối cùng đã gửi thành công |
| Gửi nhiều file | **Multi-file transfer** - mỗi file một luồng riêng, chạy song song |
| Quản lý tập trung | Chỉ **Server** kết nối database, **Client không có quyền truy cập** |

---

## 🏗 Kiến trúc tổng thể

```mermaid
flowchart TB
    subgraph "CA Server"
        CA[FileTransfer.CA<br/>Dynamic Certificate Authority]
    end
    
    subgraph "Client Side"
        C1[Client 1<br/>WPF App]
        C2[Client 2<br/>WPF App]
        C3[Client N...<br/>WPF App]
    end
    
    subgraph "Server Side"
        S[FileTransfer.Server<br/>WinForms App]
        DB[(PostgreSQL<br/>Database)]
    end
    
    subgraph "Shared Library"
        SH[FileTransfer.Shared<br/>DTOs, Encryption, Helpers]
    end

    C1 -->|mTLS TCP Socket| S
    C2 -->|mTLS TCP Socket| S
    C3 -->|mTLS TCP Socket| S
    CA -->|Issue Certificates| C1
    CA -->|Issue Certificates| C2
    CA -->|Issue Certificates| C3
    CA -->|Issue Certificates| S
    S -->|EF Core| DB
    
    SH -.->|Reference| C1
    SH -.->|Reference| C2
    SH -.->|Reference| C3
    SH -.->|Reference| S
```

### Luồng dữ liệu

```
Client (WPF) → TCP Socket (mTLS encrypted) → Server (WinForms) → EF Core → PostgreSQL
```

> ⚠️ **Nguyên tắc quan trọng**: Client KHÔNG BAO GIỜ kết nối trực tiếp database. Mọi thao tác dữ liệu đều qua Server.

---

## 📦 Các thành phần chính

### 🔷 FileTransfer.CA - Dynamic Certificate Authority

> **Vai trò**: "Cục cảnh sát cấp căn cước công dân" cho hệ thống

- Tạo **Root CA Certificate** (chứng chỉ gốc) - như "con dấu quốc gia"
- Cấp chứng chỉ cho **Server** và từng **Client** - như cấp CMND
- **Ký số** xác nhận certificate - như đóng dấu xác thực
- **Thu hồi** certificate khi cần - như tịch thu CMND
- **Renew** certificate định kỳ
- Chạy trên port **9443** (mặc định), giao tiếp qua TCP với protocol riêng

```text
Cấu trúc CA:
├── Root Certificate (tự ký, 10 năm)
├── Server Certificate (ký bởi Root, 2 năm)
├── Client Certificates (ký bởi Root, 1 năm)
└── CRL (Certificate Revocation List)
```

### 🔷 FileTransfer.Server - Server trung tâm

> **Vai trò**: "Bưu điện trung tâm" của hệ thống

- **Xác thực** client bằng certificate mTLS
- **Quản lý tài khoản** người dùng (đăng ký, đăng nhập, BCrypt hash)
- **Nhận/Gửi file** qua TCP socket với mã hóa AES từng chunk
- **Resume transfer** - tiếp tục từ chunk dang dở
- **ShareCode** - chia sẻ file với người dùng khác
- **Lưu lịch sử** giao dịch vào database
- **Dashboard UI** cho admin theo dõi hệ thống
- Chạy trên port **9000** (mặc định)

### 🔷 FileTransfer.Client - Ứng dụng người dùng

> **Vai trò**: "Ứng dụng bưu điện trên máy tính"

- Giao diện **WPF** hiện đại, trực quan
- Đăng nhập bằng tài khoản + certificate
- Upload/Download file với progress bar real-time
- Hỗ trợ **upload nhiều file** cùng lúc
- **Resume** tự động khi mất kết nối
- **Xem danh sách file** trên server
- **Chia sẻ file** bằng ShareCode
- **Yêu cầu file** từ người dùng khác

### 🔷 FileTransfer.Shared - Thư viện dùng chung

> **Vai trò**: "Sách hướng dẫn chung" cho cả hệ thống

- **DTOs** - Định nghĩa các loại tin nhắn (Request/Response files, auth...)
- **Encryption** - AES-256-CBC, RSA-4096, Hybrid Encryption
- **Protocol** - Length-prefix TCP protocol, Message framing
- **Helpers** - Byte manipulation, Stream helpers
- **Security** - CertificateAgent, CertificateValidator
- **Models** - FileInfo, TransferProgress, UserInfo...

---

## 🛠 Công nghệ sử dụng

| Công nghệ | Mục đích | Giải thích đơn giản |
|:----------|:---------|:-------------------|
| **C# .NET 8** | Ngôn ngữ lập trình | Công cụ xây dựng ứng dụng |
| **TCP Socket** | Kết nối mạng | Ống dẫn truyền dữ liệu |
| **SslStream** | Bảo mật kết nối | Lớp bọc thép bên ngoài ống dẫn |
| **X509Certificate** | Chứng chỉ số | CMND điện tử cho máy tính |
| **Mutual TLS (mTLS)** | Xác thực 2 chiều | Cả 2 bên đều phải chứng minh danh tính |
| **Dynamic CA** | Cấp chứng chỉ động | Trung tâm cấp CMND điện tử |
| **AES-256-CBC** | Mã hóa dữ liệu | Két sắt cho từng phần của file |
| **RSA-4096** | Trao đổi khóa | Gửi chìa khóa két sắt an toàn |
| **Hybrid Encryption** | Kết hợp AES + RSA | Vừa nhanh vừa an toàn |
| **WPF (MVVM)** | Giao diện Client | Ứng dụng desktop Windows |
| **WinForms** | Giao diện Server | Dashboard quản lý |
| **PostgreSQL** | Lưu trữ dữ liệu | Kho lưu hồ sơ, lịch sử |
| **EF Core** | ORM | Cầu nối giữa code và database |
| **BCrypt** | Hash mật khẩu | Mã hóa mật khẩu không thể đảo ngược |
| **DTO + JSON** | Trao đổi thông tin | Phong bì có chuẩn mực để gửi dữ liệu |
| **Async/Await + Task** | Xử lý bất đồng bộ | Làm nhiều việc cùng lúc không chờ đợi |

---

## 🔄 Luồng hoạt động

### 1. Khởi tạo hệ thống

```text
1. CA Server khởi động → Tạo Root Certificate (nếu chưa có)
2. CA Server bắt đầu listen port 9443
3. Server (FileTransfer.Server) gửi yêu cầu cấp Certificate → CA
4. CA cấp Server Certificate → Server lưu lại
5. Server khởi động → Listen port 9000
```

### 2. Client kết nối

```text
1. Client gửi yêu cầu cấp Certificate → CA
2. CA tạo và ký Client Certificate → Gửi về Client
3. Client kết nối tới Server qua mTLS (port 9000)
4. TLS Handshake → Cả 2 bên xác thực chứng chỉ
5. Client gửi username/password → Server kiểm tra BCrypt hash
6. Kết nối an toàn được thiết lập
```

### 3. Truyền file

```text
1. Client chọn file → Chia thành chunk 64KB
2. Client tạo AES Key ngẫu nhiên → Mã hóa từng chunk
3. Mã hóa AES Key bằng RSA Public Key của Server (Hybrid Encryption)
4. Gửi key đã mã hóa + từng chunk qua mTLS
5. Server nhận → Giải mã AES Key bằng RSA Private Key
6. Giải mã từng chunk bằng AES Key → Ghép lại thành file hoàn chỉnh
7. Lưu vào database + Storage
```

---

## ✨ Tính năng nổi bật

### 🔐 Bảo mật đa lớp
- **Lớp 1**: Dynamic CA - cấp chứng chỉ tập trung, kiểm soát ai được vào hệ thống
- **Lớp 2**: mTLS - xác thực hai chiều, không ai có thể giả mạo
- **Lớp 3**: Hybrid AES/RSA - mã hóa từng chunk, ngay cả khi giải mã được kênh truyền cũng không đọc được dữ liệu
- **Lớp 4**: BCrypt - mật khẩu người dùng được băm an toàn

### 📂 Truyền file thông minh
- **Resume transfer**: Đứt mạng giữa chừng? Tiếp tục từ chunk cuối cùng
- **Multi-file**: Gửi nhiều file cùng lúc, mỗi file một luồng riêng
- **Real-time progress**: Xem tiến độ từng file, tốc độ truyền
- **ShareCode**: Chia sẻ file bằng mã ngắn gọn

### 🖥 Giao diện trực quan
- **Client WPF**: MVVM pattern, responsive, progress bar real-time
- **Server WinForms**: Dashboard quản lý, log real-time
- **CA Console**: CLI đẹp, log chi tiết

---

## 🚀 Hướng dẫn cài đặt & chạy

### Yêu cầu hệ thống

- Windows 10 / 11
- Visual Studio 2022 (hoặc 2019)
- .NET 8 SDK
- PostgreSQL 14+

### Cài đặt

#### 1. Clone repository

```bash
git clone https://github.com/tanhugpham/FileTransfer_Certificates.git
cd FileTransfer_Certificates
```

#### 2. Cấu hình database PostgreSQL

Tạo database mới trong PostgreSQL, ví dụ `FileTransferDB`.

Cập nhật connection string trong `FileTransfer.Server/App.config`:

```xml
<connectionStrings>
    <add name="DefaultConnection"
         connectionString="Host=localhost;Database=FileTransferDB;Username=your_user;Password=your_password"
         providerName="Npgsql" />
</connectionStrings>
```

> ⚠️ **Không commit connection string thật lên GitHub!**

#### 3. Chạy Migration

Mở **Package Manager Console** trong Visual Studio:

```powershell
Update-Database -Project FileTransfer.Server -StartupProject FileTransfer.Server
```

#### 4. Cấu hình CA (tùy chọn)

Mặc định CA chạy port 9443. Có thể cấu hình trong `FileTransfer.CA/App.config`:

```xml
<appSettings>
    <add key="CAPort" value="9443" />
    <add key="CAStoragePath" value="C:\CA_Storage" />
</appSettings>
```

### Chạy hệ thống

#### Bước 1: Khởi động CA Server

Mở solution, **Set FileTransfer.CA làm Startup Project**, chạy:

```
FileTransfer.CA sẽ chạy trên port 9443, tạo Root Certificate nếu chưa có.
```

#### Bước 2: Khởi động Server

**Set FileTransfer.Server làm Startup Project**, chạy:

```
1. Server tự động xin cấp Certificate từ CA
2. Click "Start Server" → Server listen port 9000
```

#### Bước 3: Khởi động Client

**Set FileTransfer.Client làm Startup Project**, chạy (có thể chạy nhiều instance):

```
1. Client tự động xin cấp Certificate từ CA
2. Nhập IP Server (mặc định 127.0.0.1)
3. Nhập port (9000)
4. Click "Connect" → Đăng ký/Đăng nhập → Bắt đầu sử dụng
```

### Demo LAN

Trên máy Client, nhập IP LAN của máy Server:

```
Server IP: 192.168.1.10
Port:      9000
```

> ⚠️ **Không dùng 127.0.0.1** nếu client chạy trên máy khác!

---

## 📖 Kiến thức bổ sung

> Thư mục [`Kienthuc/`](Kienthuc/) chứa tài liệu chi tiết bằng tiếng Việt, giải thích từ cơ bản đến nâng cao.

| File | Nội dung | Đối tượng |
|:-----|:---------|:----------|
| [00_GioiThieuDuAn.md](Kienthuc/00_GioiThieuDuAn.md) | Giới thiệu tổng quan đề tài | 👨‍🎓 Sinh viên / Người mới |
| [01_KienTrucTongQuan.md](Kienthuc/01_KienTrucTongQuan.md) | Kiến trúc tổng thể hệ thống | 👨‍🎓 Sinh viên / Developer |
| [02_GiaiThichCA_TLS_SSL.md](Kienthuc/02_GiaiThichCA_TLS_SSL.md) | CA, TLS/SSL là gì? | 👨‍🎓 Sinh viên / Người mới |
| [03_MutualTLS.md](Kienthuc/03_MutualTLS.md) | Mutual TLS - xác thực 2 chiều | 👨‍🎓 Sinh viên |
| [04_AES_RSA_HybridEncryption.md](Kienthuc/04_AES_RSA_HybridEncryption.md) | Mã hóa lai AES/RSA | 👨‍🎓 Sinh viên |
| [05_LuongHoatDongHeThong.md](Kienthuc/05_LuongHoatDongHeThong.md) | Luồng hoạt động chi tiết | 👨‍🎓 Sinh viên |
| [07_DatabaseArchitecture.md](Kienthuc/07_DatabaseArchitecture.md) | Kiến trúc database | 👨‍🎓 Sinh viên |
| [08_DTO_Communication.md](Kienthuc/08_DTO_Communication.md) | DTO và giao tiếp | 👨‍🎓 Sinh viên / Developer |
| [14_SetupMoiTruong.md](Kienthuc/14_SetupMoiTruong.md) | Hướng dẫn setup môi trường | 👨‍💻 Developer |
| [17_HuongDanDemo.md](Kienthuc/17_HuongDanDemo.md) | Hướng dẫn demo | 👨‍🎓 Sinh viên |
| [19_CommonErrors.md](Kienthuc/19_CommonErrors.md) | Lỗi thường gặp và cách fix | 👨‍💻 Developer |
| [23_DeCuongBaoCao.md](Kienthuc/23_DeCuongBaoCao.md) | Đề cương báo cáo đồ án | 🎓 Bảo vệ đồ án |

---

## 📁 Cấu trúc project

```text
FileTransferSolution.sln
│
├── 📁 FileTransfer.CA                               # Certificate Authority
│   ├── FileTransfer.CA.csproj
│   ├── Program.cs                                    # Entry point
│   ├── Models/                                       # Certificate models
│   ├── Networking/                                   # CA Server TCP
│   ├── Services/                                     # CA services (sign, revoke...)
│   └── Properties/
│
├── 📁 FileTransfer.Server                            # Server WinForms
│   ├── FileTransfer.Server.csproj
│   ├── Program.cs
│   ├── Form1.cs / Form1.Designer.cs                  # Server UI
│   ├── Database/                                     # DbContext, Migrations
│   ├── Entities/                                     # Entity models (User, FileRecord...)
│   ├── Networking/                                   # TcpServer, ClientHandler
│   ├── Repositories/                                 # Data access layer
│   ├── Security/                                     # Certificate handling
│   ├── Services/                                     # Business logic
│   └── Connected Services/
│
├── 📁 FileTransfer.Client                            # Client WPF
│   ├── FileTransfer.Client.csproj
│   ├── App.xaml / App.xaml.cs                        # Application entry
│   ├── MainWindow.xaml / MainWindow.xaml.cs          # Main UI
│   ├── RequestsWindow.xaml / RequestsWindow.xaml.cs  # Request files UI
│   ├── FileInfoViewModel.cs                          # MVVM ViewModel
│   ├── OfferViewModel.cs
│   ├── ServerFileNode.cs
│   ├── UploadQueueItem.cs
│   ├── Networking/                                   # Client TCP connection
│   └── Properties/
│
├── 📁 FileTransfer.Shared                            # Shared library
│   ├── FileTransfer.Shared.csproj
│   ├── DTOs/                                         # Data Transfer Objects
│   ├── Enums/                                        # Enum types
│   ├── Helpers/                                      # Utility functions
│   ├── Models/                                       # Shared models
│   ├── Protocols/                                    # Protocol messages
│   ├── Responses/                                    # Response types
│   └── Security/                                     # Encryption, CertificateAgent
│
├── 📁 Kienthuc/                                      # Knowledge docs (tiếng Việt)
│   ├── 00_GioiThieuDuAn.md
│   ├── 01_KienTrucTongQuan.md
│   ├── 02_GiaiThichCA_TLS_SSL.md
│   ├── 03_MutualTLS.md
│   ├── 04_AES_RSA_HybridEncryption.md
│   ├── 05_LuongHoatDongHeThong.md
│   ├── 07_DatabaseArchitecture.md
│   ├── 08_DTO_Communication.md
│   ├── 14_SetupMoiTruong.md
│   ├── 17_HuongDanDemo.md
│   ├── 19_CommonErrors.md
│   └── 23_DeCuongBaoCao.md
│
├── FileTransferSolution.sln
├── README.md
└── .gitignore
```

---

## 📝 Từ khóa cần nhớ

| Thuật ngữ | Ý nghĩa |
|:----------|:--------|
| **CA** | Certificate Authority - Trung tâm cấp chứng chỉ |
| **TLS/SSL** | Giao thức bảo mật cho kết nối mạng |
| **mTLS** | Mutual TLS - Cả 2 bên đều xác thực lẫn nhau |
| **AES-256** | Thuật toán mã hóa đối xứng (nhanh, mạnh) |
| **RSA-4096** | Thuật toán mã hóa bất đối xứng (dùng trao đổi khóa) |
| **Hybrid Encryption** | Kết hợp AES (mã hóa dữ liệu) + RSA (mã hóa key) |
| **Chunk** | Mảnh nhỏ của file (64KB) |
| **Resume** | Tiếp tục truyền từ chỗ dừng |
| **DTO** | Data Transfer Object - Vật chứa dữ liệu |
| **Socket** | Điểm cuối của kết nối mạng |
| **SslStream** | .NET class cho kết nối TLS |
| **X509Certificate** | Chứng chỉ số theo chuẩn X.509 |
| **BCrypt** | Thuật toán hash mật khẩu an toàn |
| **CRL** | Certificate Revocation List - Danh sách chứng chỉ bị thu hồi |
| **EF Core** | Entity Framework Core - ORM cho .NET |

---

## 🎓 Tài liệu học tập

### Cho người mới bắt đầu

1. Đọc **00_GioiThieuDuAn.md** - Hiểu tổng quan dự án
2. Đọc **02_GiaiThichCA_TLS_SSL.md** - Hiểu CA và TLS/SSL
3. Đọc **03_MutualTLS.md** - Hiểu Mutual TLS
4. Đọc **04_AES_RSA_HybridEncryption.md** - Hiểu mã hóa

### Cho developer

1. Đọc **01_KienTrucTongQuan.md** - Kiến trúc tổng thể
2. Đọc **05_LuongHoatDongHeThong.md** - Luồng hoạt động
3. Đọc **08_DTO_Communication.md** - Giao tiếp DTO
4. Đọc **14_SetupMoiTruong.md** - Setup môi trường

### Chuẩn bị bảo vệ đồ án

- Xem **23_DeCuongBaoCao.md** - Đề cương báo cáo

---

## ⚙️ Lưu ý bảo mật

> ⚠️ **Tuyệt đối không commit các thông tin nhạy cảm lên GitHub:**

- ❌ Connection string thật của database
- ❌ Password database
- ❌ File `.env` (nếu có)
- ❌ Thư mục `bin/`, `obj/`
- ❌ Thư mục `Storage/` (chứa file người dùng)
- ❌ Private keys của CA / Server / Client

---

## 🤝 Đóng góp

Mọi đóng góp đều được chào đón! Hãy tạo Pull Request hoặc Issue nếu bạn muốn:

- 🐛 Báo lỗi
- 💡 Đề xuất tính năng mới
- 📝 Cải thiện tài liệu
- 🔧 Sửa lỗi / Cải tiến code

---

## 📜 Giấy phép

Dự án này được phân phối dưới giấy phép MIT. Xem file `LICENSE` để biết thêm chi tiết.

---

## 👤 Tác giả

**Phạm Tấn Hưng**  
- 📧 Email: ptanhung0911@gmail.com  
- 🔗 GitHub: [tanhugpham](https://github.com/tanhugpham)

---

> **💡 Lời khuyên**: Nếu bạn chưa hiểu gì về bảo mật, đừng lo! Hãy đọc từ từ từng file trong thư mục `Kienthuc/`. Mỗi file giải thích một khái niệm từ cơ bản nhất, được viết CHO NGƯỜI MỚI HOÀN TOÀN.