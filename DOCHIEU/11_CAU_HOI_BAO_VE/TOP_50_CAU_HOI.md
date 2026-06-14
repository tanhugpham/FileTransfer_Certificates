# 🎯 Top 50 Câu Hỏi Bảo Vệ Đồ Án

## Kiến Trúc & Công Nghệ (1-10)

### 1. Vì sao chọn TCP mà không phải UDP?
TCP đảm bảo dữ liệu đến đúng thứ tự, không mất gói - rất quan trọng cho truyền file. UDP nhanh hơn nhưng không đảm bảo độ tin cậy, phù hợp cho streaming video/audio hơn.

### 2. Vì sao chọn WPF cho Client và WinForms cho Server?
WPF cho giao diện hiện đại, đẹp hơn, phù hợp cho người dùng cuối. WinForms đơn giản, dễ phát triển nhanh, phù hợp cho ứng dụng quản trị.

### 3. Vì sao dùng JSON mà không phải XML hay Binary?
JSON nhẹ, dễ đọc, dễ debug, được hỗ trợ rộng rãi. Binary nhanh hơn nhưng khó debug. XML nặng hơn.

### 4. Giải thích kiến trúc 3-layer?
Shared → Server/Client. Shared chứa DTO, Helper, Security dùng chung. Server xử lý logic. Client hiển thị UI.

### 5. Vì sao có project Shared riêng?
Tránh duplicate code. Cả Server và Client đều cần DTO, MessageType, Helper. Đặt chung vào Shared giúp đồng bộ và dễ bảo trì.

### 6. Luồng xử lý một message từ Client đến Server?
Client tạo NetworkMessage → JSON → TcpMessageHelper gửi qua SSL → Server nhận → Deserialize → HandleNetworkMessageAsync → switch MessageType → Handler → Response → Gửi về Client.

### 7. Length-Prefix Protocol là gì? Tại sao cần?
Gửi độ dài (4 bytes Int32) trước dữ liệu JSON để đảm bảo đọc đúng message khi dữ liệu đến không đồng bộ qua TCP.

### 8. Giải thích cấu trúc Solution?
3 projects: Client (WPF), Server (WinForms), Shared (Class Library). Mỗi project có Networking, DTOs, Services riêng.

### 9. Code chạy ở .NET Framework nào?
.NET Framework 4.7.2. Chọn vì tương thích Windows, hỗ trợ WPF/WinForms tốt.

### 10. Tại sao không dùng .NET Core?
.NET Core không hỗ trợ WPF/WinForms đầy đủ vào thời điểm project bắt đầu. .NET Framework là lựa chọn an toàn cho ứng dụng Desktop.

## Bảo Mật (11-25)

### 11. Giải thích 3 lớp bảo vệ của hệ thống?
1. mTLS: Xác thực máy + mã hóa kết nối
2. AES-256: Mã hóa file (từng chunk)
3. BCrypt: Bảo vệ mật khẩu

### 12. mTLS khác TLS thường như thế nào?
TLS thường chỉ xác thực Server. mTLS xác thực cả Client và Server - cả hai đều phải có certificate hợp lệ.

### 13. Vì sao cần cả TLS và AES?
Defense in Depth. TLS bảo vệ kênh truyền. AES bảo vệ dữ liệu. Nếu TLS bị phá, AES vẫn bảo vệ file.

### 14. BCrypt là gì? Tại sao dùng?
BCrypt là thuật toán hash chậm, có salt tự động. Dùng để hash mật khẩu vì chậm → chống Brute Force.

### 15. Salt là gì? Tác dụng?
Salt là chuỗi ngẫu nhiên thêm vào mật khẩu trước hash. Làm cho 2 user có cùng mật khẩu ra hash khác nhau.

### 16. IV trong AES là gì?
Initialization Vector - giá trị ngẫu nhiên cho mỗi chunk. Đảm bảo cùng dữ liệu mã hóa ra kết quả khác nhau mỗi lần.

### 17. Tại sao AES-256 mà không phải AES-128?
AES-256 có key 256 bit, an toàn hơn AES-128 (128 bit). Được NSA phê duyệt cho tài liệu mật.

### 18. Quy trình kiểm tra Certificate?
4 bước: Hết hạn? Self-signed? Chain of Trust? Subject Name?

### 19. Nếu certificate hết hạn thì sao?
Kết nối TLS thất bại. Cần tạo certificate mới và cập nhật.

### 20. Man-in-the-Middle là gì? mTLS ngăn chặn thế nào?
MITM là tấn công giả mạo để chặn dữ liệu. mTLS ngăn chặn vì cả hai bên đều có certificate do CA ký.

### 21. Lưu mật khẩu thế nào là an toàn?
Hash bằng BCrypt, không lưu plaintext. BCrypt tự động tạo salt.

### 22. Nếu database bị lộ, attacker có đọc được mật khẩu không?
Không. Mật khẩu đã được BCrypt hash, không thể đảo ngược.

### 23. Tại sao không dùng MD5 hay SHA để hash mật khẩu?
MD5/SHA quá nhanh (micro giây), attacker có thể thử hàng tỷ mật khẩu/giây. BCrypt chậm hơn 100,000 lần.

### 24. Share Code hoạt động thế nào?
Tạo mã ngẫu nhiên, giới hạn username được download. Chỉ user được chỉ định mới có thể tải file.

### 25. Session Management là gì?
Khi login, Server lưu username của Client. Mỗi request đều kiểm tra session để xác định user.

## Networking (26-32)

### 26. Giải thích cơ chế Polling của Push Request?
Client dùng Timer 5 giây gửi CheckForPush. Server trả về danh sách Offer đang chờ.

### 27. Vì sao dùng Polling mà không dùng SignalR hay WebSocket?
Dùng TCP socket thuần, không cần thư viện thêm. Polling đơn giản, đủ cho nhu cầu.

### 28. Khi nào Client bị disconnect?
- User click Disconnect (ngắt TCP)
- User click Logout (giữ TCP, chỉ xóa session)
- Lỗi mạng / Timeout
- Concurrent SSL access (lỗi đã fix)

### 29. Message lớn nhất có thể gửi là bao nhiêu?
Giới hạn bởi bộ nhớ. File upload chia chunk 64KB. Các message khác thường nhỏ (< 1MB).

### 30. Làm sao để Server xử lý nhiều Client cùng lúc?
Mỗi Client kết nối được xử lý bởi một task riêng (`_ = HandleClientAsync(client)`). Server sử dụng async/await để không block thread.

### 31. DTO để làm gì?
Đóng gói dữ liệu truyền qua mạng, tách biệt với Entity trong database.

### 32. BaseResponseDto có vai trò gì?
Class base cho tất cả response. Chứa Success (bool) và Message (string). Các response khác kế thừa và thêm field riêng.

## Multi Offer & Push Request (33-40)

### 33. Push Request là gì?
Admin Server có thể đẩy file đến Client đang online mà không cần Client yêu cầu.

### 34. Offer là gì?
Một lời đề nghị gửi file từ Server đến Client. Client có quyền Accept hoặc Reject.

### 35. Tại sao Offer mà không gửi file luôn?
Để Client kiểm tra và quyết định. Có thể file không cần thiết hoặc dung lượng quá lớn.

### 36. Multi Offer là gì?
Admin có thể push nhiều offer cùng lúc đến một Client. Client thấy tất cả trong RequestsWindow.

### 37. Bug overwrite offer là gì?
`_pendingOffers[username] = offer` ghi đè offer cũ. Đã fix bằng nested ConcurrentDictionary.

### 38. Multi User Push là gì?
Admin chọn nhiều Client trong danh sách, push cùng lúc. Mỗi Client nhận offer riêng.

### 39. _pendingOffers và _activeOffers khác nhau thế nào?
_pendingOffers: offer đang chờ Client accept/reject. _activeOffers: đường dẫn file thực tế để gửi khi accept.

### 40. Tại sao cần cleanup _activeOffers?
Tránh memory leak. Nếu không cleanup, mỗi offer tạo một entry vĩnh viễn.

## Thread Safety (41-46)

### 41. Race Condition là gì? Cho ví dụ trong project?
Nhiều thread cùng ghi dữ liệu. Ví dụ: Timer poll + Refresh cùng ghi vào SSL stream → disconnect.

### 42. ConcurrentDictionary khác Dictionary thế nào?
ConcurrentDictionary an toàn cho môi trường đa luồng. Các phương thức TryAdd, TryRemove, GetOrAdd là atomic.

### 43. SemaphoreSlim là gì? Dùng để làm gì?
Cơ chế đồng bộ cho async code. Dùng để bảo vệ SSL stream trong SendMessageAsync.

### 44. Tại sao không dùng lock với async/await?
lock không compile với await (CS1996). Phải dùng SemaphoreSlim.

### 45. Các biện pháp thread safety đã áp dụng?
- Chuyển Dictionary → ConcurrentDictionary
- Thêm SemaphoreSlim cho SSL stream
- Stop timer khi mở modal
- Snapshot trước khi xóa collection

### 46. Nếu không fix thread safety thì hậu quả?
Client bị disconnect ngẫu nhiên, mất offer, memory leak, crash.

## Upload & Resume (47-50)

### 47. Upload file diễn ra thế nào?
Chọn file → Tính FileId → ResumeCheck → FileStart → Chunk 0..N → FileComplete. Mỗi chunk 64KB, được AES encrypt.

### 48. Resume Upload là gì?
Khi upload bị gián đoạn, có thể tiếp tục từ chunk cuối cùng đã upload thành công, không cần upload lại từ đầu.

### 49. FileId được tính thế nào?
MD5 hash của: tên file + kích thước + thời gian sửa cuối. Giống nhau cho cùng một file.

### 50. Tại sao chunk 64KB?
64KB là kích thước cân bằng giữa hiệu năng (không gửi quá nhiều request) và khả năng resume (không mất quá nhiều dữ liệu khi lỗi).