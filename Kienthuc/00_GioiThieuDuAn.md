# 🎯 00 - Giới Thiệu Đề Tài

## Ứng Dụng Truyền File Thời Gian Thực Bảo Mật Bằng CA + TLS/SSL + AES/RSA

---

## 📋 MỤC LỤC

- [1. Giới thiệu tổng quan](#1-giới-thiệu-tổng-quan)
- [2. Bài toán thực tế](#2-bài-toán-thực-tế)
- [3. Giải pháp của đồ án](#3-giải-pháp-của-đồ-án)
- [4. Các thành phần chính](#4-các-thành-phần-chính)
- [5. Công nghệ sử dụng](#5-công-nghệ-sử-dụng)
- [6. Ví dụ đời thường](#6-ví-dụ-đời-thường)
- [7. Tại sao project này quan trọng?](#7-tại-sao-project-này-quan-trọng)
- [8. Ai sẽ dùng hệ thống này?](#8-ai-sẽ-dùng-hệ-thống-này)
- [9. Tổng kết](#9-tổng-kết)

---

## 1. Giới thiệu tổng quan

Đây là một **ứng dụng truyền file** (gửi/nhận file) qua mạng LAN hoặc Internet, được **bảo mật** bằng nhiều lớp:

- **CA (Certificate Authority)**: Như một "căn cước công dân" cho máy tính
- **TLS/SSL (mutual TLS)**: Như một "đường hầm bọc thép" cho dữ liệu
- **AES/RSA**: Như một "két sắt" cho từng file

> **Nói đơn giản**: Hệ thống này giống như một dịch vụ chuyển phát nhanh siêu bảo mật. 
> - Chỉ người có CMND hợp lệ (certificate) mới được gửi/nhận hàng
> - Hàng hóa (file) được đóng trong thùng thép (mã hóa)
> - Có camera giám sát toàn bộ quá trình (log)
> - Nếu mất kết nối giữa chừng, có thể gửi tiếp từ chỗ dừng (resume)

---

## 2. Bài toán thực tế

### 💡 Tình huống 1: Công ty có nhiều chi nhánh

Một công ty có 3 chi nhánh ở Hà Nội, Đà Nẵng, TP.HCM. Nhân viên cần gửi file báo cáo cho nhau qua Internet. 

**Vấn đề:**
- Gửi qua email: file quá lớn (500MB - 2GB) không gửi được
- Gửi qua USB: mất thời gian di chuyển
- Gửi qua phần mềm miễn phí: không an toàn, bị đánh cắp dữ liệu
- Gửi qua cloud: sợ lộ thông tin công ty

### 💡 Tình huống 2: Bệnh viện gửi hồ sơ bệnh án

Bác sĩ cần gửi hình ảnh X-quang, MRI (rất nặng, vài GB) cho đồng nghiệp ở bệnh viện khác.

**Vấn đề:**
- Dữ liệu y tế cực kỳ nhạy cảm, cần bảo mật tuyệt đối
- File rất lớn, không gửi qua email được
- Cần chắc chắn người nhận đúng là bác sĩ (xác thực)

### 💡 Tình huống 3: Team phát triển phần mềm

Lập trình viên cần gửi bản build (file .exe, .dll) cho nhau qua mạng nội bộ.

**Vấn đề:**
- File build thường vài trăm MB
- Cần gửi nhiều file cùng lúc
- Nếu mạng yếu, gửi được nửa chừng bị đứt thì phải gửi lại từ đầu rất mất thời gian

---

## 3. Giải pháp của đồ án

Hệ thống này giải quyết TẤT CẢ các vấn đề trên bằng cách:

| Vấn đề | Giải pháp |
|--------|-----------|
| File quá lớn | Truyền qua TCP socket, chia nhỏ file thành từng chunk (64KB) |
| Bảo mật | Mã hóa AES-256 từng chunk, kết hợp RSA để trao đổi key an toàn |
| Xác thực người dùng | Mutual TLS - cả client và server đều phải xuất trình "chứng minh thư" |
| Mất kết nối | Resume transfer - tiếp tục từ chunk cuối cùng đã gửi thành công |
| Gửi nhiều file | Multi-file transfer - chọn nhiều file gửi cùng lúc, mỗi file một luồng riêng |
| Server quản lý tập trung | Chỉ server mới được kết nối database, client không có quyền truy cập |

---

## 4. Các thành phần chính

Hệ thống gồm **4 project** chính:

```text
FileTransferSolution.sln
│
├── 📁 FileTransfer.CA          # Trung tâm cấp chứng chỉ số
├── 📁 FileTransfer.Server      # Server trung tâm
├── 📁 FileTransfer.Client      # Client (người dùng)
└── 📁 FileTransfer.Shared      # Thư viện dùng chung
```

### 🔷 FileTransfer.CA - Certificate Authority

- **Vai trò**: Giống như "cục cảnh sát cấp căn cước công dân"
  - Tạo ra "chứng chỉ gốc" (Root CA) - như con dấu quốc gia
  - Cấp chứng chỉ cho Server và Client - như cấp CMND
  - Ký xác nhận certificate - như đóng dấu xác thực

### 🔷 FileTransfer.Server - Server trung tâm

- **Vai trò**: Giống như "bưu điện trung tâm"
  - Xác thực client bằng certificate (kiểm tra CMND)
  - Nhận file từ client gửi lên
  - Gửi file cho client yêu cầu
  - Quản lý tài khoản người dùng
  - Lưu lịch sử giao dịch vào database
  - Chỉ SERVER mới được chạm vào database

### 🔷 FileTransfer.Client - Ứng dụng người dùng

- **Vai trò**: Giống như "ứng dụng bưu điện trên điện thoại"
  - Đăng nhập bằng tài khoản server cấp
  - Chọn file để tải lên/xuống
  - Xem tiến trình real-time
  - Resume khi mất kết nối
  - Gửi nhiều file cùng lúc

### 🔷 FileTransfer.Shared - Thư viện dùng chung

- **Vai trò**: Giống như "sách hướng dẫn chung"
  - Định nghĩa các loại tin nhắn (DTO)
  - Hàm mã hóa AES/RSA
  - Hàm helper để gửi/nhận dữ liệu qua TCP
  - Dùng chung cho cả Client và Server

---

## 5. Công nghệ sử dụng

| Công nghệ | Mục đích | Giải thích đơn giản |
|-----------|----------|---------------------|
| **C# .NET 8** | Ngôn ngữ lập trình | Công cụ để xây dựng ứng dụng |
| **TCP Socket** | Kết nối mạng | Ống dẫn để truyền dữ liệu |
| **SslStream** | Bảo mật kết nối | Lớp bọc thép bên ngoài ống dẫn |
| **Mutual TLS** | Xác thực 2 chiều | Cả 2 bên đều phải chứng minh danh tính |
| **CA** | Cấp chứng chỉ | Trung tâm cấp căn cước công dân điện tử |
| **AES-256** | Mã hóa dữ liệu | Két sắt cho từng phần của file |
| **RSA-4096** | Trao đổi khóa | Gửi chìa khóa két sắt một cách an toàn |
| **MySQL** | Lưu trữ dữ liệu | Kho lưu hồ sơ, lịch sử |
| **DTO** | Trao đổi thông tin | Phong bì có chuẩn mực để gửi dữ liệu |
| **Async/Await** | Xử lý bất đồng bộ | Làm nhiều việc cùng lúc không chờ đợi |

---

## 6. Ví dụ đời thường

### 🏦 Ví dụ: Ngân hàng

Hãy tưởng tượng bạn muốn chuyển tiền cho người khác:

| Bước | Ngân hàng thực tế | Hệ thống này |
|------|-------------------|--------------|
| 1 | Bạn đến ngân hàng, xuất trình CMND | Client gửi certificate cho server |
| 2 | Nhân viên kiểm tra CMND thật hay giả | Server kiểm tra certificate có hợp lệ không |
| 3 | Bạn đăng nhập tài khoản | Client gửi username/password |
| 4 | Bạn điền số tài khoản người nhận | Client chọn file cần gửi |
| 5 | Nhân viên chuyển tiền | Server nhận file và lưu vào database |
| 6 | Bạn nhận biên lai | Client nhận thông báo thành công |
| 7 | Giao dịch được ghi lại | Lịch sử được lưu vào database |

### 🏢 Ví dụ: Tòa nhà văn phòng

| Bước | Tòa nhà thực tế | Hệ thống |
|------|-----------------|----------|
| 1 | Bạn đến tòa nhà, xuất trình thẻ nhân viên | Client kết nối tới server, gửi certificate |
| 2 | Bảo vệ kiểm tra thẻ, quét mã vạch | Server kiểm tra certificate qua CA |
| 3 | Bạn quẹt thẻ vào cửa | TLS handshake thành công |
| 4 | Bạn vào thang máy, lên tầng | Bắt đầu truyền file |
| 5 | Bạn vào phòng, đóng cửa | File được mã hóa AES |
| 6 | Bạn làm việc | File được truyền từng phần |
| 7 | Bạn ra về, cửa tự động khóa | Kết thúc phiên truyền file |

---

## 7. Tại sao project này quan trọng?

### 🔐 Bảo mật là số 1

Trong thời đại mà tin tặc có thể đánh cắp mọi thứ:
- **Email không an toàn**: Email có thể bị chặn đọc
- **Cloud không riêng tư**: Google Drive, Dropbox có thể bị hack
- **USB dễ mất**: Mang theo virus, dễ thất lạc

Hệ thống này đảm bảo:
- ✅ **Chỉ người được cấp certificate mới vào được**
- ✅ **Dữ liệu được mã hóa, tin tặc xem cũng không hiểu**
- ✅ **Server quản lý tập trung, client không thể tự ý sửa database**

### 🌐 Mọi lúc mọi nơi

- Chạy được trên **LAN** (mạng nội bộ)
- Chạy được trên **Internet** (nếu mở port)
- Không cần cài đặt phức tạp

### 📦 File lớn không là vấn đề

- Chia file thành chunk 64KB
- Tự động resume nếu đứt mạng
- Gửi nhiều file cùng lúc không ảnh hưởng nhau

---

## 8. Ai sẽ dùng hệ thống này?

| Người dùng | Mục đích |
|------------|----------|
| **Nhân viên văn phòng** | Gửi file nội bộ trong công ty |
| **IT Admin** | Quản lý và cấp quyền cho người dùng |
| **Bác sĩ** | Gửi hồ sơ bệnh án, hình ảnh y tế |
| **Lập trình viên** | Gửi bản build, source code |
| **Sinh viên** | Gửi bài tập, đồ án cho nhau |
| **Người tiếp quản đồ án** | Đây là tài liệu DÀNH CHO BẠN! |

---

## 9. Tổng kết

### ✅ Những gì bạn đã học được:

1. Đây là **ứng dụng truyền file bảo mật** qua mạng
2. Gồm **4 thành phần**: CA, Server, Client, Shared
3. Dùng **CA + TLS/SSL** để xác thực
4. Dùng **AES/RSA** để mã hóa dữ liệu
5. Có **resume**, **real-time progress**, **multi-file**
6. Client **KHÔNG** được truy cập database trực tiếp

### 🎯 Tiếp theo:

Sau khi hiểu tổng quan, bạn hãy đọc tiếp:
- **[01_KienTrucTongQuan.md](01_KienTrucTongQuan.md)** - Kiến trúc tổng thể hệ thống
- **[02_GiaiThichCA_TLS_SSL.md](02_GiaiThichCA_TLS_SSL.md)** - CA và TLS/SSL là gì?

### 📝 Từ khóa cần nhớ:

| Thuật ngữ | Ý nghĩa |
|-----------|---------|
| **CA** | Certificate Authority - Trung tâm cấp chứng chỉ |
| **TLS/SSL** | Giao thức bảo mật cho kết nối mạng |
| **Mutual TLS** | Cả 2 bên đều xác thực lẫn nhau |
| **AES** | Thuật toán mã hóa đối xứng (nhanh, mạnh) |
| **RSA** | Thuật toán mã hóa bất đối xứng (dùng trao đổi khóa) |
| **Chunk** | Mảnh nhỏ của file (64KB) |
| **Resume** | Tiếp tục truyền từ chỗ dừng |
| **DTO** | Data Transfer Object - Vật chứa dữ liệu |
| **Socket** | Điểm cuối của kết nối mạng |

---

> **💡 Lời khuyên**: Nếu bạn chưa hiểu gì về bảo mật, đừng lo! Hãy đọc từ từ từng file. Mỗi file sẽ giải thích một khái niệm từ cơ bản nhất. Đây là tài liệu được viết CHO NGƯỜI MỚI HOÀN TOÀN.