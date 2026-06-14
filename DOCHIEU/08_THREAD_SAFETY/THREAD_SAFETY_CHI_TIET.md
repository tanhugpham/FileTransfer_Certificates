# 🧵 Thread Safety - An Toàn Luồng

## Thread Safety là gì?

Khi nhiều luồng (thread) cùng truy cập một dữ liệu cùng lúc, có thể xảy ra **Race Condition** (điều kiện đua) - dữ liệu bị hỏng do các luồng ghi đè lên nhau.

### Ví dụ Race Condition

```csharp
// Dictionary không an toàn - 2 luồng cùng ghi
Dictionary<string, int> scores = new Dictionary<string, int>();

// Thread A: scores["user1"] = 100
// Thread B: scores["user1"] = 200
// Kết quả không xác định - có thể là 100, 200, hoặc crash!
```

## Các vấn đề Thread Safety trong dự án

### Vấn đề 1: Dictionary thông thường

**Trước khi fix:**
```csharp
private Dictionary<TcpClient, string> _clientUsers = new ...;
```

**Vấn đề:** Nhiều Client kết nối cùng lúc, mỗi Client một thread riêng. Các thread cùng ghi vào `_clientUsers` → Race Condition.

**Sau khi fix:**
```csharp
private ConcurrentDictionary<TcpClient, string> _clientUsers = new ...;
```

### Vấn đề 2: Concurrent SslStream Access

**Trước khi fix:**
```csharp
public async Task<string> SendMessageAsync(string message)
{
    // Không có bảo vệ - 2 thread có thể cùng ghi vào SSL stream
    await TcpMessageHelper.SendStringAsync(_sslStream, message);
    return await TcpMessageHelper.ReadStringAsync(_sslStream);
}
```

**Vấn đề:** Timer poll (5 giây) + Refresh trong RequestsWindow cùng gọi `SendMessageAsync` → SSL stream bị hỏng → disconnect.

**Sau khi fix - SemaphoreSlim:**
```csharp
private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

public async Task<string> SendMessageAsync(string message)
{
    await _sendLock.WaitAsync();  // Chờ đến khi được phép
    try
    {
        await TcpMessageHelper.SendStringAsync(_sslStream, message);
        return await TcpMessageHelper.ReadStringAsync(_sslStream);
    }
    finally
    {
        _sendLock.Release();  // Cho thread khác vào
    }
}
```

## ConcurrentDictionary

`ConcurrentDictionary` là phiên bản an toàn của `Dictionary` cho môi trường đa luồng.

### Các phương thức an toàn

| Phương thức | Mô tả |
|------------|--------|
| `TryAdd(key, value)` | Thêm nếu key chưa tồn tại |
| `TryRemove(key, out value)` | Xóa an toàn |
| `TryGetValue(key, out value)` | Đọc an toàn |
| `GetOrAdd(key, factory)` | Thêm nếu chưa có, trả về nếu đã có |
| `AddOrUpdate(key, add, update)` | Thêm hoặc cập nhật |

### Trong dự án

```csharp
// Các collection đã được chuyển sang ConcurrentDictionary:
private ConcurrentDictionary<string, string> _uploadingFiles;  // File đang upload
private ConcurrentDictionary<TcpClient, string> _clientUsers;   // User đang kết nối
private ConcurrentDictionary<string, ConcurrentDictionary<string, ServerPushOfferDto>> _pendingOffers;  // Push offers
```

## SemaphoreSlim

`SemaphoreSlim` là cơ chế đồng bộ dùng để giới hạn số lượng thread truy cập tài nguyên.

### So sánh với lock

| Tiêu chí | `lock` | `SemaphoreSlim` |
|----------|--------|-----------------|
| async/await | ❌ Không dùng được | ✅ Dùng được |
| Timeout | ❌ Không có | ✅ Có |
| Initial count | Luôn là 1 | Có thể cấu hình |
| Hiệu năng | Nhanh | Nhanh |

### Tại sao không dùng lock?

```csharp
// ❌ KHÔNG compile được!
lock (_lock)
{
    await SomeAsyncMethod();  // CS1996: Cannot await in lock
}

// ✅ ĐÚNG - Dùng SemaphoreSlim
await _semaphore.WaitAsync();
try
{
    await SomeAsyncMethod();
}
finally
{
    _semaphore.Release();
}
```

## Các biện pháp khác

### 1. Stop PushPoll Timer khi mở RequestsWindow

```csharp
private void btnOpenRequests_Click(object sender, RoutedEventArgs e)
{
    StopPushPolling();  // Dừng timer - không còn poll
    var window = new RequestsWindow(...);
    window.ShowDialog();
    StartPushPolling();  // Bật lại timer sau khi đóng
}
```

### 2. Snapshot trước khi xóa

```csharp
// An toàn: ToList() tạo bản sao trước khi xóa
var keys = _activeOffers.Keys.ToList();
foreach (var key in keys)
    _activeOffers.TryRemove(key, out _);
```

## Bug từng gặp

### Bug 1: Mất offer do Dictionary ghi đè

**Triệu chứng:** Admin push 3 offer, Client chỉ nhận được offer cuối.

**Nguyên nhân:** `_pendingOffers[username] = offer` ghi đè offer trước.

**Fix:** Dùng `GetOrAdd` + `TryAdd` để thêm offer vào inner dictionary.

### Bug 2: Disconnect ngẫu nhiên khi refresh

**Triệu chứng:** Client bị disconnect khi vừa poll vừa refresh.

**Nguyên nhân:** Timer poll + Refresh cùng ghi vào SSL stream.

**Fix:** `SemaphoreSlim` + dừng timer khi mở modal.

### Bug 3: Active Offers không bao giờ được dọn

**Triệu chứng:** Bộ nhớ server tăng dần theo thời gian.

**Nguyên nhân:** `_activeOffers` không có cleanup.

**Fix:** Thêm `TryRemove` trong Accept, Reject, Logout, Stop.

## Kết luận

| Vấn đề | Giải pháp |
|--------|-----------|
| Dictionary không an toàn | `ConcurrentDictionary` |
| SSL stream bị concurrent access | `SemaphoreSlim` |
| Timer + Refresh xung đột | Stop timer khi mở modal |
| Memory leak | Cleanup ở tất cả exit points |