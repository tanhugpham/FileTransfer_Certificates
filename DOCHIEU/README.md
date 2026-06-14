# 📚 Trung Tâm Tài Liệu Dự Án

## Secure File Transfer Client-Server

Chào mừng bạn đến với trung tâm tài liệu của dự án. Đây là nơi tổng hợp toàn bộ kiến thức từ kiến trúc, security, networking, database đến cách chạy dự án.

## 🎯 Đối tượng

- Sinh viên đang học công nghệ phần mềm
- Người mới bắt đầu tìm hiểu về lập trình mạng
- Giảng viên hướng dẫn đồ án
- Người muốn đọc hiểu source code

## 📖 Hướng dẫn đọc theo thứ tự

### 1. Bắt đầu (Đọc trước)
| Thư mục | Nội dung |
|----------|----------|
| `00_GIOI_THIEU_DU_AN/` | Tổng quan dự án, công nghệ sử dụng |
| `01_KIEN_TRUC_HE_THONG/` | Kiến trúc Client - Server, cách tổ chức code |

### 2. Nền tảng (Đọc tiếp)
| Thư mục | Nội dung |
|----------|----------|
| `02_DATABASE/` | Database, Entity Framework, các bảng |
| `03_NETWORKING/` | TCP Socket, Message Flow, DTO |

### 3. Bảo mật (Phần quan trọng nhất)
| Thư mục | Nội dung |
|----------|----------|
| `04_SECURITY/` | Toàn bộ kiến trúc Security (đọc tất cả file) |
| `09_MTLS/` | Mutual TLS, Certificate, CA |

### 4. Tính năng chính
| Thư mục | Nội dung |
|----------|----------|
| `05_UPLOAD_DOWNLOAD/` | Upload file, Download file, Resume Upload |
| `06_PUSH_REQUEST/` | Push Request từ Admin |
| `07_MULTI_OFFER/` | Multi Offer, Multi User Push |

### 5. Kỹ thuật nâng cao
| Thư mục | Nội dung |
|----------|----------|
| `08_THREAD_SAFETY/` | Thread Safety, ConcurrentDictionary, SemaphoreSlim |

### 6. Thực hành
| Thư mục | Nội dung |
|----------|----------|
| `10_HUONG_DAN_CHAY_DU_AN/` | Cách cài đặt và chạy dự án |
| `11_CAU_HOI_BAO_VE/` | 50 câu hỏi bảo vệ đồ án |

## 📊 Công nghệ sử dụng

| Layer | Công nghệ |
|-------|-----------|
| **Client** | WPF (.NET Framework 4.7.2) |
| **Server** | WinForms (.NET Framework 4.7.2) |
| **Shared Library** | .NET Framework 4.7.2 Class Library |
| **Transport** | TCP + TLS 1.2 (mTLS) |
| **Serialization** | JSON (Newtonsoft.Json) |
| **Database ORM** | Entity Framework Core 3.1.32 |
| **Database** | PostgreSQL |
| **Password Hashing** | BCrypt.Net-Next |
| **File Encryption** | AES-256 |

## 🏗 Kiến trúc tổng quan

```
┌─────────────────────┐     TCP Socket      ┌──────────────────────┐
│                     │    (JSON messages)   │                      │
│   WPF Client        │ ◄──────────────────► │   WinForms Server    │
│   (FileTransfer     │     Length-prefix    │   (FileTransfer      │
│    .Client)         │     protocol         │    .Server)          │
│                     │                      │                      │
│  - MainWindow.xaml  │                      │  - Form1.cs (UI)     │
│  - TcpClientService  │                     │  - TcpServer.cs      │
│                     │                      │  - Services layer    │
└─────────────────────┘                      └──────────┬───────────┘
                                                         │
                                                         │ EF Core
                                                         ▼
                                               ┌─────────────────────┐
                                               │                     │
                                               │   PostgreSQL        │
                                               │                     │
                                               │ - Users             │
                                               │ - ClientSessions    │
                                               │ - TransferHistories │
                                               │ - FileTransferStates│
                                               │ - SharedFiles       │
                                               └─────────────────────┘