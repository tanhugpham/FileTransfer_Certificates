# 📤 Push Request - Admin Đẩy File Đến Client

## Push Request là gì?

Push Request là tính năng cho phép Admin (người quản trị Server) đẩy file đến Client đang online. Khác với Upload (Client gửi file lên Server), Push là **Server gửi file xuống Client**.

## Luồng hoạt động

```
Server (Admin)                     Client (User)
      │                                │
      │  1. Chọn user trong list       │
      │  2. Chọn file(s)               │
      │  3. Click "Push Files"         │
      │                                │
      │  4. Tạo Offer                  │
      │     - OfferId: abc123          │
      │     - Files: [a.pdf, b.docx]   │
      │     - Lưu vào _pendingOffers   │
      │                                │
      │  5. Poll (mỗi 5 giây) ───────►│
      │◄── CheckForPush ──────────────│
      │                                │
      │  6. Trả về Offer List ───────►│
      │     [{OfferId, Files, Size}]   │
      │                                │
      │  7. Hiển thị trong            │
      │     RequestsWindow            │
      │     - "Bạn có offer mới"      │
      │     - Accept / Reject         │
      │                                │
      │  8. User click Accept ───────►│
      │     PushAccept(offerId)        │
      │                                │
      │  9. Gửi file ────────────────►│
      │     [File Data]                │
      │                                │
      │  10. Save vào thư mục         │
      │     Downloads/Server_abc123/  │
```

## Các thành phần

### 1. Server Side

**File:** `FileTransfer.Server/Networking/TcpServer.cs`

```
_pendingOffers ─── ConcurrentDictionary
    │                  username
    │                  └── offerId → ServerPushOfferDto
    │
_activeOffers ──── ConcurrentDictionary
                       offerId
                       └── (username, filePaths[])
```

### 2. Client Side

**File:** `FileTransfer.Client/RequestsWindow.xaml.cs`

```
_offerList ──── List<OfferViewModel>
                   ├── OfferId
                   ├── FromUser
                   ├── FileCount
                   ├── SizeDisplay
                   ├── IsDownloaded
                   ├── StatusDisplay
                   └── OriginalOffer
```

### 3. DTOs

**File:** `FileTransfer.Shared/DTOs/ServerPushOfferDto.cs`

```csharp
public class ServerPushOfferDto
{
    public string OfferId { get; set; }        // Mã offer
    public string FromUser { get; set; }       // Người gửi
    public List<PushFileInfo> Files { get; set; } // Danh sách file
    public long TotalSize { get; set; }        // Tổng dung lượng
    public string Status { get; set; }         // Trạng thái
}
```

## Accept Flow

```
User click Accept
      │
      ▼
Gửi PushAccept(offerId)
      │
      ▼
Server nhận được
      │
      ├── Tìm offer trong _pendingOffers
      ├── Đọc danh sách file từ _activeOffers
      ├── Đọc file từ ổ cứng
      ├── Xóa khỏi _pendingOffers
      ├── Xóa khỏi _activeOffers
      │
      ▼
Gửi List<ServerPushFileDto> về Client
      │
      ▼
Client nhận được
      │
      ├── Mở FolderBrowserDialog (1 lần duy nhất)
      ├── Tạo thư mục: Server_<OfferId>
      ├── Lưu tất cả file vào thư mục
      ├── Đánh dấu IsDownloaded = true
      └── Thông báo thành công
```

## Reject Flow

```
User click Reject
      │
      ▼
Gửi PushReject(offerId)
      │
      ▼
Server nhận được
      │
      ├── Xóa khỏi _pendingOffers
      ├── Xóa khỏi _activeOffers
      │
      ▼
Client xóa offer khỏi danh sách
```

## Multi-User Push

Admin có thể chọn nhiều Client để push cùng lúc:

```
Server UI
┌─────────────────────────┐
│ Online Clients          │
│ ☑ user1                 │
│ ☑ user2                 │
│ ☑ user3                 │
│                         │
│ [Push Files to Selected]│
└─────────────────────────┘
```

Mỗi user nhận được offer riêng, có thể accept/reject độc lập.

## File liên quan

| File | Vai trò |
|------|---------|
| `Server/Networking/TcpServer.cs` | Tạo offer, xử lý accept/reject |
| `Server/Form1.cs` | UI chọn user, chọn file |
| `Client/RequestsWindow.xaml` | UI hiển thị offer |
| `Client/RequestsWindow.xaml.cs` | Xử lý accept/reject/refresh |
| `Client/MainWindow.xaml.cs` | Poll timer, nhận offer |
| `Shared/DTOs/ServerPushOfferDto.cs` | DTO cho offer |

## Ưu điểm

1. **Admin chủ động**: Có thể gửi file cho Client mà không cần Client yêu cầu
2. **Multi-file**: Gửi nhiều file cùng lúc
3. **Multi-user**: Gửi cho nhiều Client cùng lúc
4. **Kiểm soát**: Client có quyền accept hoặc reject

## Nhược điểm

1. **Cần online**: Client phải đang kết nối để nhận offer
2. **In-memory**: Offer bị mất nếu server restart
3. **Poll-based**: Client chỉ nhận được offer sau 5 giây (poll interval)