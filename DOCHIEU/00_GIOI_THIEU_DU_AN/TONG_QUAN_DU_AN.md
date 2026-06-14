# 🚀 Tổng Quan Dự Án

## Giới Thiệu

**Secure File Transfer Client-Server** là một ứng dụng truyền file thời gian thực được xây dựng trên kiến trúc Client - Server truyền thống. Ứng dụng cho phép người dùng tải lên, tải xuống và chia sẻ file một cách an toàn giữa WPF Client và WinForms Server thông qua kết nối TCP Socket được mã hóa.

## Bài Toán Được Giải Quyết

Trong thực tế, việc truyền file qua mạng gặp nhiều vấn đề:

1. **Bảo mật**: File có thể bị đánh cắp trên đường truyền
2. **Tính toàn vẹn**: File có thể bị hỏng nếu mạng không ổn định
3. **Riêng tư**: Mỗi người dùng cần không gian lưu trữ riêng
4. **Chia sẻ có kiểm soát**: Chỉ người được phép mới có thể nhận file

Dự án giải quyết tất cả các vấn đề trên bằng các công nghệ bảo mật hiện đại.

## Tính Năng Chính

### 👤 Người Dùng (Client)
| Tính năng | Mô tả |
|-----------|-------|
| Đăng ký / Đăng nhập | Xác thực người dùng với BCrypt |
| Upload file | Upload nhiều file cùng lúc, có Resume (tiếp tục khi mất kết nối) |
| Download file | Tải file từ server về máy |
| Chia sẻ file | Tạo mã chia sẻ, gửi cho người khác |
| Nhận Push từ Admin | Nhận file do Admin đẩy xuống |
| Accept / Reject Offer | Chấp nhận hoặc từ chối file từ Admin |
| Multi Offer | Nhận nhiều Offer cùng lúc |

### 🖥 Quản Trị (Server)
| Tính năng | Mô tả |
|-----------|-------|
| Dashboard | Giao diện quản lý server |
| Start / Stop / Resume | Điều khiển server |
| Push file | Đẩy file đến Client đang online |
| Multi User Push | Chọn nhiều Client để push cùng lúc |
| Online Clients | Xem danh sách Client đang kết nối |
| Activity Logs | Xem log hoạt động |

## Công Nghệ

| Thành phần | Công nghệ | Lý do chọn |
|-----------|-----------|------------|
| **Client** | WPF (.NET Framework 4.7.2) | Giao diện Desktop hiện đại, dễ phát triển |
| **Server** | WinForms (.NET Framework 4.7.2) | Phù hợp cho ứng dụng quản trị |
| **Transport** | TCP + TLS 1.2 | Truyền tin cậy, bảo mật |
| **Database** | PostgreSQL | Mã nguồn mở, mạnh mẽ |
| **Password** | BCrypt | Chống tấn công Brute Force |
| **File Encryption** | AES-256 | Mã hóa file trước khi truyền |
| **Serialization** | JSON (Newtonsoft) | Nhẹ, dễ debug |

## Kiến Trúc Tổng Quan

```
┌─────────────────────────────────────────────────────────┐
│                      CLIENT (WPF)                       │
│  ┌─────────────┐  ┌──────────────────┐                  │
│  │ MainWindow  │  │ RequestsWindow   │                  │
│  │ - Login     │  │ - Accept/Reject  │                  │
│  │ - Upload    │  │ - Detail         │                  │
│  │ - Download  │  │ - Refresh        │                  │
│  │ - Share     │  └──────────────────┘                  │
│  └─────────────┘                                        │
│  ┌──────────────────────────────────────────────────┐  │
│  │           TcpClientService                        │  │
│  │  - ConnectAsync → TLS Handshake                  │  │
│  │  - SendMessageAsync → JSON + SSL Stream          │  │
│  │  - SemaphoreSlim → Thread Safety                 │  │
│  └──────────────────────────────────────────────────┘  │
└──────────────────────────┬──────────────────────────────┘
                           │
                    TCP Socket (mTLS)
                    JSON Messages
                           │
┌──────────────────────────▼──────────────────────────────┐
│                      SERVER (WinForms)                  │
│  ┌──────────────────────────────────────────────────┐  │
│  │           TcpServer                               │  │
│  │  - HandleClientAsync → per connection Thread     │  │
│  │  - HandleNetworkMessageAsync → switch MessageType│  │
│  │  - PushFilesToClientAsync → Create Offer         │  │
│  │  - ConcurrentDictionary → Thread Safety          │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────┐ ┌──────────┐ ┌───────────────────────┐  │
│  │ Auth     │ │ Services │ │ Database (EF Core)    │  │
│  │ Service  │ │ - History│ │ - Users               │  │
│  │          │ │ - State  │ │ - TransferHistories   │  │
│  │          │ │ - Share  │ │ - FileTransferStates  │  │
│  │          │ │ - Admin  │ │ - SharedFiles         │  │
│  └──────────┘ └──────────┘ └───────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │  Form1 (UI) - Dashboard, Controls, Logs         │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘