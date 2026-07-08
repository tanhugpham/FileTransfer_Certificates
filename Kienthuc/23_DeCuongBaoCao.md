# 📋 23 - Đề Cương Báo Cáo Cuối Môn (Chi Tiết)

## Dàn ý chi tiết kèm hướng dẫn tìm tài liệu cho từng phần

---

## 📌 THÔNG TIN CHUNG

| Mục | Nội dung |
|-----|----------|
| **Tên đề tài** | Ứng dụng truyền file thời gian thực bảo mật bằng CA + TLS/SSL + AES/RSA |
| **Công nghệ** | .NET 8, WPF, WinForms, TCP Socket, SslStream, MySQL |
| **Số trang** | 25-35 trang |
| **Tài liệu tham khảo chính** | Thư mục `Kienthuc/` (đã có sẵn), Google, MSDN, ChatGPT |

---

## PHẦN MỞ ĐẦU (2-3 trang)

### 1. Lý do chọn đề tài

| Mục nhỏ | Gợi ý viết | Tìm ở đâu? |
|---------|------------|-----------|
| Thực trạng gửi file hiện nay | Email bị giới hạn 25MB, USB dễ mất, Cloud sợ lộ dữ liệu | Google: "hạn chế gửi file qua email", "bảo mật cloud storage" |
| Nhu cầu thực tế | Công ty đa chi nhánh cần gửi file nội bộ; Bệnh viện gửi hình ảnh y tế; Team dev gửi bản build | Kienthuc/00_GioiThieuDuAn.md - mục 2 |
| Giải pháp hiện tại chưa tốt | FTP không mã hóa, HTTP không xác thực mạnh, VPN phức tạp | Google: "FTP security issues", "FTPS vs SFTP" |
| **Kết luận** | Cần ứng dụng truyền file vừa nhanh, vừa bảo mật, dễ dùng | Tự viết |

### 2. Mục tiêu

| Mục nhỏ | Gợi ý viết |
|---------|------------|
| Mục tiêu tổng quát | Xây dựng ứng dụng truyền file với bảo mật đa lớp |
| Mục tiêu cụ thể 1 | Chứng thực client và server bằng CA + Mutual TLS |
| Mục tiêu cụ thể 2 | Mã hóa file bằng AES/RSA hybrid encryption |
| Mục tiêu cụ thể 3 | Hỗ trợ file lớn, resume khi mất kết nối, gửi nhiều file |
| Mục tiêu cụ thể 4 | Kiến trúc an toàn: client không truy cập DB trực tiếp |

### 3. Phạm vi

- **Mạng**: LAN, có thể mở rộng ra Internet
- **File**: Không giới hạn dung lượng (chia chunk 64KB)
- **Số client**: Nhiều client đồng thời
- **Hệ điều hành**: Windows (.NET 8)

---

## CHƯƠNG 1: CƠ SỞ LÝ THUYẾT (7-10 trang)

### 1.1. Mã hóa dữ liệu

#### 1.1.1. Mã hóa đối xứng - AES

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Định nghĩa** | AES là gì? 1 key cho cả mã hóa và giải mã | Kienthuc/04_AES_RSA_HybridEncryption.md - mục 2 |
| **Nguyên lý** | Sơ đồ mã hóa/giải mã AES (dùng hình vẽ) | Google: "AES encryption diagram" |
| **Thông số** | Key size 256-bit, Block 128-bit, Mode CBC, Padding PKCS7 | Google: "AES 256 CBC PKCS7" |
| **Ứng dụng** | Dùng để mã hóa từng chunk file 64KB | Code: FileTransfer.Shared/Security/AesEncryptionHelper.cs |
| **Tốc độ** | ~1GB/giây (rất nhanh, phù hợp file lớn) | Google: "AES performance benchmark" |

> **Cách viết**: Giải thích AES như "két sắt": 1 ổ khóa, 1 chìa, nhanh, nhưng phải gửi chìa an toàn.

#### 1.1.2. Mã hóa bất đối xứng - RSA

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Định nghĩa** | RSA là gì? 2 keys: Public + Private | Kienthuc/04_AES_RSA_HybridEncryption.md - mục 3 |
| **Nguyên lý** | Public key mã hóa, Private key giải mã | Google: "RSA encryption diagram" |
| **Thông số** | Key size 2048-4096 bit, SHA256, OAEP padding | Google: "RSA 2048 vs 4096 security" |
| **Ứng dụng** | Dùng để mã hóa AES Key (key exchange), ký certificate | Code: FileTransfer.CA/Services/CertificateAuthorityService.cs |
| **Tốc độ** | ~1MB/giây (chậm, chỉ dùng cho key nhỏ) | Google: "RSA performance benchmark" |

> **Cách viết**: RSA như "hộp thư 2 ổ khóa": ai cũng có public key để bỏ thư vào, chỉ chủ nhà mới có private key mở ra.

#### 1.1.3. Hybrid Encryption (Mã hóa lai)

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Định nghĩa** | Kết hợp AES + RSA: RSA bảo vệ key, AES mã hóa data | Kienthuc/04_AES_RSA_HybridEncryption.md - mục 5 |
| **Tại sao cần?** | AES nhanh nhưng khó gửi key; RSA an toàn nhưng chậm → Kết hợp | Kienthuc/04_AES_RSA_HybridEncryption.md - mục 6 |
| **Flow** | Vẽ sơ đồ: File → AES Encrypt → Encrypted File + AES Key → RSA Encrypt → Gửi | Google: "hybrid encryption diagram" |
| **Ví dụ số** | File 10MB: AES 0.05s + RSA 0.02s = 0.07s; Nếu chỉ RSA: 300s | Kienthuc/04 - mục 5 |

### 1.2. Giao thức TLS/SSL

#### 1.2.1. Giới thiệu TLS/SSL

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Lịch sử** | SSL 2.0 (1995) → SSL 3.0 → TLS 1.0 → 1.2 → 1.3 | Kienthuc/02_GiaiThichCA_TLS_SSL.md - mục 6 |
| **Chức năng** | Mã hóa kết nối, xác thực danh tính, toàn vẹn dữ liệu | Google: "what is TLS" |
| **Phiên bản hiện tại** | TLS 1.2/1.3 là an toàn nhất | Google: "TLS 1.3 advantages" |

#### 1.2.2. TLS Handshake (1 chiều)

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Mục đích** | Xác thực Server + Thương lượng cipher + Tạo session key | Kienthuc/02 - mục 7 |
| **Các bước** | ClientHello → ServerHello → Certificate → KeyExchange → Finished | Kienthuc/02 - mục 8 (sơ đồ) |
| **Kết quả** | Session key AES được tạo, kết nối an toàn | Google: "TLS 1.2 handshake diagram" |
| **Hạn chế** | Chỉ Server xác thực với Client, Client không xác thực với Server | Kienthuc/03_MutualTLS.md - mục 1 |

#### 1.2.3. Mutual TLS (mTLS) - 2 chiều

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Định nghĩa** | Cả Client và Server đều phải xuất trình certificate | Kienthuc/03_MutualTLS.md - mục 1 |
| **So sánh TLS vs mTLS** | Sơ đồ so sánh: 1 chiều vs 2 chiều | Kienthuc/03 - mục 1 |
| **Các bước mTLS** | Thêm CertificateRequest + ClientCertificate so với TLS thường | Kienthuc/03 - mục 6 (sơ đồ 13 bước) |
| **Lợi ích** | Chống Man-in-the-Middle, xác thực thiết bị | Kienthuc/03 - mục 11 |
| **Ví dụ analog** | Passport (hộ chiếu), Security Guard (bảo vệ), Bank Vault (két sắt) | Kienthuc/03 - mục 2,3,4 |

> **Đây là phần QUAN TRỌNG nhất của đồ án**, nên viết kỹ và có hình ảnh minh họa.

### 1.3. Certificate Authority (CA)

#### 1.3.1. Public Key Infrastructure (PKI)

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Định nghĩa PKI** | Hệ thống quản lý khóa công khai và certificate | Google: "PKI là gì", "Public Key Infrastructure" |
| **Thành phần PKI** | CA (cấp cert), RA (kiểm tra), VA (xác thực), Certificate Store | Google: "PKI components" |

#### 1.3.2. Certificate

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Định nghĩa** | "CMND điện tử": chứa public key + thông tin chủ sở hữu | Kienthuc/02 - mục 3 |
| **Cấu trúc** | Subject, Issuer, Validity, Public Key, Signature, Extensions | Kienthuc/02 - mục 3 (sơ đồ cert) |
| **Các loại** | Root CA (tự ký), Intermediate (trung gian), Leaf (dùng thực tế) | Kienthuc/02 - mục 5 |
| **Certificate Chain** | Root → Intermediate → Leaf: chuỗi tin tưởng | Kienthuc/02 - mục 5 |

#### 1.3.3. CA (Certificate Authority) trong project

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Vai trò** | Cấp và ký certificate cho Server và Client | Kienthuc/02 - mục 4 |
| **CA riêng vs CA công cộng** | Tại sao không dùng Let's Encrypt? → Vì chạy trên LAN, không cần domain | Kienthuc/01 - mục 5 |
| **Root CA trong project** | RSA 4096 bit, tự ký, 10 năm hiệu lực | Code: CertificateAuthorityService.cs |
| **Quy trình cấp cert** | Client gửi CSR → CA kiểm tra → CA ký → Trả cert | Kienthuc/05 - mục 4 |

> **Từ khóa search**: "how PKI works", "self-signed CA vs public CA", "X.509 certificate structure"

### 1.4. TCP Socket Programming

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **Mô hình Client-Server** | Server listen, Client connect, 2 chiều gửi/nhận | Google: "TCP client server model" |
| **Socket là gì?** | Điểm cuối của kết nối mạng, mỗi socket = IP + Port | Kienthuc/01 - mục 3 |
| **Length-prefix protocol** | [4 bytes length][data]: giải quyết vấn đề TCP packet boundary | Code: TcpMessageHelper.cs |
| **Async/Await** | Xử lý nhiều client đồng thời, không block thread | Google: "async await TCP C#" |

### 1.5. DTO và Kiến trúc phân tầng

| Mục nhỏ | Nội dung cần có | Tìm ở đâu? |
|---------|----------------|-----------|
| **DTO là gì?** | Data Transfer Object - object chỉ chứa dữ liệu, không logic | Kienthuc/08_DTO_Communication.md - mục 1 |
| **Tại sao dùng DTO?** | An toàn hơn query DB trực tiếp (chống SQL Injection) | Kienthuc/08 - mục 3 |
| **Phân tầng** | Client (Presentation) → Server (Business) → DB (Data) | Kienthuc/01 - mục 3 |
| **So sánh** | DTO vs Entity vs Query trực tiếp | Kienthuc/08 - mục 8 |

---

## CHƯƠNG 2: PHÂN TÍCH VÀ THIẾT KẾ (7-10 trang)

### 2.1. Yêu cầu chức năng

| STT | Chức năng | Mô tả | Ưu tiên |
|-----|-----------|-------|---------|
| 1 | Đăng ký tài khoản | User tạo tài khoản mới, server hash password bằng BCrypt | Cao |
| 2 | Đăng nhập | User nhập username/password, xác thực qua server | Cao |
| 3 | Upload file | Chọn file, chia chunk, mã hóa AES, gửi từng chunk | Cao |
| 4 | Download file | Yêu cầu file, server gửi từng chunk, giải mã AES | Cao |
| 5 | Resume transfer | Khi mất kết nối, tiếp tục từ chunk cuối cùng | Cao |
| 6 | Multi-file upload | Chọn nhiều file, upload song song | Trung bình |
| 7 | Progress bar realtime | Hiển thị % từng file, tốc độ, ETA | Trung bình |
| 8 | Lịch sử truyền file | Xem các file đã upload/download | Thấp |

### 2.2. Yêu cầu phi chức năng

| Yêu cầu | Mô tả | Cách đáp ứng |
|----------|-------|-------------|
| **Bảo mật** | Xác thực, mã hóa, phân quyền | mTLS + AES/RSA + Server-only DB |
| **Hiệu năng** | Xử lý file lớn, nhiều client | Chunk 64KB, async/await |
| **Tin cậy** | Không mất dữ liệu khi mất kết nối | Resume transfer + DB state |
| **Khả năng mở rộng** | Thêm client dễ dàng | CA cấp cert tự động |

### 2.3. Kiến trúc hệ thống

#### 2.3.1. Sơ đồ kiến trúc tổng thể

Lấy từ Kienthuc/01 - mục 2, vẽ lại bằng draw.io hoặc PowerPoint.

Các thành phần:
- **FileTransfer.CA**: Port 9443, cấp certificate
- **FileTransfer.Server**: Port 9000, xử lý request, kết nối DB
- **FileTransfer.Client**: WPF UI, kết nối tới Server qua mTLS
- **FileTransfer.Shared**: DTO, AES helper, TcpMessageHelper
- **MySQL**: Port 3306, chỉ Server kết nối

#### 2.3.2. Sơ đồ luồng dữ liệu

Vẽ 2 sơ đồ:
- **Upload flow**: Client → mTLS → Server → AES decrypt → Disk → DB
- **Download flow**: Client request → Server đọc file → AES encrypt → mTLS → Client

Tham khảo Kienthuc/05 - mục 7, 8.

#### 2.3.3. Thiết kế Database (ERD)

| Bảng | Mục đích | Các cột chính |
|------|----------|--------------|
| **Users** | Lưu tài khoản | UserId, Username, PasswordHash (BCrypt), CreatedAt |
| **ClientSessions** | Lưu phiên đăng nhập | SessionId, UserId, ClientIp, ConnectedAt, IsOnline |
| **FileTransferStates** | Lưu trạng thái file cho resume | FileId, UserId, FileName, TotalChunks, ReceivedChunks, Status |
| **TransferHistories** | Lưu lịch sử | FileName, FileSize, TransferType, StartedAt, CompletedAt |

Tham khảo: Kienthuc/07_DatabaseArchitecture.md - mục 2, 3

### 2.4. Thiết kế giao thức

#### 2.4.1. NetworkMessage

```csharp
public class NetworkMessage {
    public MessageType Type;  // LOGIN, UPLOAD, DOWNLOAD, ...
    public string Payload;    // JSON serialized DTO
}
```

#### 2.4.2. Các DTO chính

| DTO | Mục đích | Các field |
|-----|----------|-----------|
| LoginRequestDto | Đăng nhập | Username, Password |
| BaseResponseDto | Kết quả | Success, Message |
| FileStartRequestDto | Bắt đầu upload | FileName, FileSize, TotalChunks |
| FileChunkDto | Một chunk file | FileId, ChunkIndex, ChunkData, IsLastChunk |
| ResumeCheckRequestDto | Kiểm tra resume | FileName, FileSize |
| ResumeCheckResponseDto | Kết quả resume | CanResume, FileId, ReceivedChunks |

Tham khảo: Kienthuc/08_DTO_Communication.md - mục 4

---

## CHƯƠNG 3: TRIỂN KHAI (8-10 trang)

### 3.1. FileTransfer.CA - Certificate Authority

| Mục | Chi tiết | Code quan trọng |
|-----|----------|----------------|
| **Khởi tạo Root CA** | RSA 4096, tự ký, 10 năm, lưu private key mã hóa DPAPI | CertificateAuthorityService.cs - GenerateRootCa() |
| **Xử lý CSR** | Nhận yêu cầu → Validate → Tạo cert → Ký → Trả về | CertificateAuthorityService.cs - SignCertificateAsync() |
| **Cấp certificate** | Client/Server gửi public key → CA gắn vào cert → Ký | Xem flow Kienthuc/05 - mục 4 |
| **Lưu trữ** | Index trong memory + file storage | CertificateRepository.cs |
| **Extensions** | SAN (IP/DNS), EKU (Server/Client Auth), Key Usage | Code: certReq.CertificateExtensions.Add(...) |

> **Cách viết**: Mô tả CA như "cục cảnh sát cấp CMND": tạo con dấu (Root CA), nhận đơn (CSR), đóng dấu (ký), trả CMND (certificate).

### 3.2. FileTransfer.Server - Server

| Mục | Chi tiết | Code quan trọng |
|-----|----------|----------------|
| **TcpServer** | Listen port 9000, accept client, spawn task | TcpServer.cs - StartAsync() |
| **mTLS Authentication** | SslStream, AuthenticateAsServerAsync, yêu cầu client cert | TcpServer.cs - HandleClientAsync() |
| **Xử lý request** | Parse NetworkMessage, switch MessageType, gọi Service | ProcessMessageAsync() |
| **Upload file** | Nhận chunk, AES decrypt, ghi disk, update DB | FileService.cs |
| **Download file** | Đọc file, AES encrypt, gửi chunk | FileService.cs |
| **Resume** | Kiểm tra FileTransferStates, trả số chunk đã nhận | FileTransferStateService.cs |
| **Auth** | Login/Register, BCrypt hash, tạo session | AuthService.cs |
| **WinForms UI** | Start/Stop server, log activity, dashboard | Form1.cs |

### 3.3. FileTransfer.Client - Client

| Mục | Chi tiết | Code quan trọng |
|-----|----------|----------------|
| **Kết nối mTLS** | TcpClient → SslStream → AuthenticateAsClientAsync | TcpClientService.cs |
| **Upload** | Đọc file 64KB → AES encrypt → Gửi chunk → Nhận ACK | MainWindow.xaml.cs |
| **Download** | Gửi request → Nhận chunk → AES decrypt → Ghi file | MainWindow.xaml.cs |
| **Resume** | Gửi ResumeCheckRequest → Nhận số chunk → Gửi tiếp từ đó | MainWindow.xaml.cs |
| **Progress bar** | Tính % từ chunkIndex/totalChunks, update UI | MainWindow.xaml (binding) |
| **Multi-file** | Upload nhiều file song song bằng async Task | MainWindow.xaml.cs |
| **WPF UI** | TextBox IP, ProgressBar, Button, DataGrid | MainWindow.xaml |

### 3.4. FileTransfer.Shared - Shared Library

| Mục | Chi tiết | File |
|-----|----------|------|
| **DTOs** | Tất cả class chứa dữ liệu giao tiếp | DTOs/*.cs |
| **MessageType** | Enum các loại message | Enums/MessageType.cs |
| **NetworkMessage** | Class đóng gói Type + Payload | Protocols/NetworkMessage.cs |
| **AesEncryptionHelper** | AES Encrypt/Decrypt, 256-bit CBC | Security/AesEncryptionHelper.cs |
| **TcpMessageHelper** | Ghi/đọc length-prefix message | Helpers/TcpMessageHelper.cs |
| **CertificateHelper** | Load cert, tạo CSR, gửi CA | Security/CertificateHelper.cs |
| **CertificateAgent** | Quản lý cert cho Client/Server | Security/CertificateAgent.cs |
| **CertificateValidation** | Validate certificate chain | Security/CertificateValidation.cs |

---

## CHƯƠNG 4: KẾT QUẢ VÀ ĐÁNH GIÁ (3-5 trang)

### 4.1. Kết quả đạt được

| Tính năng | Trạng thái | Ghi chú |
|-----------|-----------|---------|
| Đăng ký/đăng nhập (BCrypt) | ✅ Hoàn thành | Password hash, không lưu plaintext |
| mTLS authentication | ✅ Hoàn thành | Client và Server đều có cert |
| AES encryption chunks | ✅ Hoàn thành | Mỗi chunk 64KB được mã hóa |
| Upload file | ✅ Hoàn thành | Có progress bar |
| Download file | ✅ Hoàn thành | Chọn file từ danh sách |
| Resume transfer | ✅ Hoàn thành | Tiếp tục từ chunk dang dở |
| Multi-file upload | ✅ Hoàn thành | Upload song song |
| Server-only DB access | ✅ Hoàn thành | Client không kết nối DB |
| WinForms dashboard | ✅ Hoàn thành | Start/Stop, log, storage |

### 4.2. Kết quả demo

#### Test 1: Localhost (1 máy)

| File | Kích thước | Số chunks | Thời gian upload | Thời gian download |
|------|-----------|-----------|-----------------|-------------------|
| document.pdf | 10 MB | 160 | 35 giây | 25 giây |
| photo.jpg | 5 MB | 80 | 18 giây | 12 giây |
| video.mp4 | 100 MB | 1,600 | 5 phút 30 giây | 4 phút |

#### Test 2: LAN (2 máy)

| File | Kích thước | Thời gian | Ghi chú |
|------|-----------|-----------|---------|
| document.pdf | 10 MB | 32 giây | Ping 1ms |
| bigfile.iso | 500 MB | 12 phút | Ping 2ms |

#### Test 3: Resume

| Kịch bản | Kết quả |
|-----------|---------|
| Mất kết nối ở 30% → Kết nối lại | Tiếp tục từ chunk 2401/8000 ✅ |
| Mất kết nối ở 70% → Kết nối lại | Tiếp tục từ chunk 5600/8000 ✅ |

### 4.3. So sánh với giải pháp khác

| Tiêu chí | FTP | HTTP | Email | Đồ án này |
|----------|-----|------|-------|-----------|
| Mã hóa kết nối | ❌ Plaintext | ✅ HTTPS (1 chiều) | ✅ TLS | ✅ mTLS (2 chiều) |
| Xác thực client | ❌ User/pass plaintext | ❌ Không/Token | ✅ OAuth | ✅ Certificate + User/pass |
| File lớn | ✅ | ✅ | ❌ Max 25MB | ✅ Chunk 64KB |
| Resume | ❌ | ✅ Nếu server hỗ trợ | ❌ | ✅ |
| Multi-file | ✅ | ✅ | ✅ | ✅ |
| Bảo mật DB | ✅ Server-only | ✅ Server-only | ✅ Server-only | ✅ Server-only |
| **Đánh giá** | Thiếu bảo mật | Thiếu mTLS | Giới hạn file | **Tốt nhất** |

### 4.4. Hạn chế

1. **Chưa có tự động đồng bộ thư mục**: Phải upload từng file thủ công
2. **Chưa có Web UI**: Chỉ có WinForms/WPF, chưa chạy được trên mobile
3. **Quản lý certificate thủ công**: Hết hạn phải xin cấp lại
4. **Chưa có nén file**: File gốc dung lượng lớn, tốn băng thông
5. **Chưa có P2P**: File phải qua Server, không gửi trực tiếp Client-Client

---

## CHƯƠNG 5: KẾT LUẬN (1-2 trang)

### 5.1. Tổng kết

Đồ án đã xây dựng thành công ứng dụng truyền file với các đặc điểm nổi bật:

1. **Bảo mật 3 lớp**: mTLS xác thực + RSA trao đổi key + AES mã hóa dữ liệu
2. **Kiến trúc an toàn**: Server trung gian, client không truy cập DB
3. **Trải nghiệm tốt**: Progress bar realtime, resume, multi-file
4. **Công nghệ hiện đại**: .NET 8, async/await, EF Core, WPF

Đã đáp ứng đầy đủ các mục tiêu đề ra ban đầu.

### 5.2. Hướng phát triển

| Hướng | Mô tả | Công nghệ đề xuất |
|-------|-------|------------------|
| **Đồng bộ thư mục** | Auto-sync folder giữa client và server | FileSystemWatcher |
| **Web UI** | Quản lý server và upload/download qua web | Blazor/React |
| **Tự động gia hạn cert** | Tự động xin cert mới trước khi hết hạn | Background service |
| **P2P transfer** | Client-Client trực tiếp, server chỉ điều phối | Nat traversal |
| **Nén file** | Nén trước khi mã hóa và truyền | GZip/DeflateStream |
| **Mobile app** | Ứng dụng Android/iOS | MAUI/Xamarin |

---

## TÀI LIỆU THAM KHẢO

| STT | Tài liệu | Link |
|-----|----------|------|
| 1 | Microsoft .NET 8 Documentation | https://learn.microsoft.com/en-us/dotnet/ |
| 2 | SslStream Class | https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslstream |
| 3 | TLS 1.2 RFC 5246 | https://datatracker.ietf.org/doc/html/rfc5246 |
| 4 | TLS 1.3 RFC 8446 | https://datatracker.ietf.org/doc/html/rfc8446 |
| 5 | AES Standard FIPS 197 | https://csrc.nist.gov/publications/detail/fips/197/final |
| 6 | PKI Basics | https://www.pkiglobe.org/ |
| 7 | OWASP Transport Security | https://cheatsheetseries.owasp.org/cheatsheets/Transport_Layer_Protection_Cheat_Sheet.html |
| 8 | MySQL Documentation | https://dev.mysql.com/doc/ |
| 9 | Entity Framework Core | https://learn.microsoft.com/en-us/ef/core/ |
| 10 | Tài liệu Kienthuc/ | Thư mục Kienthuc/ trong project |

---

## PHỤ LỤC

| Phụ lục | Nội dung | Ghi chú |
|---------|----------|---------|
| **A** | Mã nguồn chính (in hoặc đính kèm) | Chỉ in class quan trọng |
| **B** | Hướng dẫn cài đặt nhanh | Tóm tắt từ Kienthuc/14 |
| **C** | Hướng dẫn demo | Tóm tắt từ Kienthuc/17 |
| **D** | Câu hỏi bảo vệ mẫu | Tham khảo DOCHIEU/11_CAU_HOI_BAO_VE/TOP_50_CAU_HOI.md |

---

## 💡 LƯU Ý KHI VIẾT

| Phần | Lưu ý |
|------|-------|
| **Chương 1** | Đừng copy lý thuyết sách giáo khoa. Viết NGẮN GỌN, tập trung vào phần nào LIÊN QUAN TRỰC TIẾP đến đồ án. Ví dụ: AES viết vì dùng để mã hóa chunk, RSA viết vì dùng để trao đổi key. |
| **Chương 2** | Nên vẽ hình (sơ đồ kiến trúc, ERD). Dùng draw.io, PowerPoint, hoặc chụp từ code. |
| **Chương 3** | Đây là phần "của mình" nhất. Cho code minh họa (không cần full). Giải thích tại sao code như vậy. |
| **Chương 4** | Có hình chụp màn hình app. Có số liệu cụ thể. Có so sánh. |
| **Hình thức** | Font: Times New Roman 13, line spacing 1.5, căn đều 2 bên. |

### 📊 PHÂN BỐ TRANG (ĐIỀU CHỈNH)

| Phần | Số trang khuyến nghị |
|------|---------------------|
| Mở đầu | 2-3 |
| Chương 1: Cơ sở lý thuyết | 7-10 |
| Chương 2: Phân tích & thiết kế | 7-10 |
| Chương 3: Triển khai | 8-10 |
| Chương 4: Kết quả & đánh giá | 3-5 |
| Chương 5: Kết luận | 1-2 |
| Tài liệu tham khảo | 1 |
| Phụ lục | 2-3 |
| **Tổng** | **30-40 trang** |