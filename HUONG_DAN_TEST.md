# 🧪 Hướng dẫn Test Project FileTransfer

## 📋 Tổng quan

Project này có thể test bằng **3 cách**:

| Cách | Yêu cầu | Mục đích |
|------|---------|----------|
| **Cách 1: 1 máy (localhost)** | 1 máy duy nhất | Test chức năng cơ bản, debug nhanh |
| **Cách 2: 1 máy giả lập 2 máy** | 1 máy +y ảo / 2 user | Test mạng LAN không cần thiết bị thứ 2 |
| **Cách 3: 2 thiết bị thật** | 2 máy cùng WiFi/LAN | Test thực tế |

---

## 🔧 Cách 1: Test trên 1 máy duy nhất (localhost)

**Phù hợp:** Test nhanh, debug, kiểm thử logic.

### Bước 1: Tạo certificate
```bash
tao_certificates.bat
```

### Bước 2: Build Solution trong Visual Studio
```
Build → Rebuild Solution
```

### Bước 3: Cấu hình Client connect tới `127.0.0.1`
File `FileTransfer.Client/App.config`:
```xml
<add key="ServerHost" value="127.0.1" />
<add key="ServerPort" value="5000" />
```

### Bước 4: Chạy
1. Mở **Server**: `FileTransfer.Server\bin\Debug\FileTransfer.Server.exe`
2. Click **Start** trong Server
3. Mở **Client**: `FileTransfer.Client\bin\Debug\FileTransfer.Client.exe`
4. Đăng nhập / kết nối

✅ **Test được:** Login, Upload, Download, List file, Push request  
❌ **Không test được:** Network latency, multi-client thực tế

---

## 🖥️ Cách 2: Giả lập 2 máy trên cùng 1 PC (KHÔNG cần thiết bị thứ 2)

### Phương án A: Mở 2 instance Client trên cùng PC

Đây là cách **đơn giản nhất** để test multi-client.

#### Bước 1: Tạo cert + Build (như Cách 1)

### Bước 2: Tạo 2 user khác nhau trong database
```sql
-- Vào MySQL
INSERT INTO users (username, password_hash, role) VALUES
  ('user1', '<bcrypt_hash>', 'user'),
  ('user2', '<bcrypt_hash>', 'user');
```

Hoặc dùng UI Server để tạo user mới.

#### Bước 3: Mở **2 cửa sổ Client** đồng thời
1. Chạy `FileTransfer.Client.exe` lần 1 → Đăng nhập `user1`
2. Chạy `FileTransfer.Client.exe` lần 2 → Đăng nhập `user2`
3. Cả 2 cùng connect tới Server `127.0.0.1`

✅ **Test được:** 
- Multi-client cùng lúc
- Push request từ user này sang user khác
- Concurrent upload/download
- Server xử lý nhiều connection

---

### Phương án B: Dùng 2 IP khác nhau trên cùng PC

Windows cho phép gán **nhiều IP** cho 1 card mạng.

#### Bước 1: Thêm IP ảo cho card mạng
Mở **CMD as Administrator**:
```cmd
netsh interface ipv4 add address "Wi-Fi" 192.168.1.100 255.255.255.0
```
> Thay `Wi-Fi` bằng tên card mạng của bạn (xem bằng `ipconfig`)

### Bước 2: Tạo lại certificate
```bash
cap_nhat_server_cert.bat
```
Script tự động lấy IP mới `192.168.1.100`.

#### Bước 3: Cấu hình
- **Server** lắng nghe `0.0.0.0:5000` (mặc định, không cần đổi)
- **Client** connect tới `192.168.1.100`

### Bước 4: Test
Khi xóa IP ảo:
```cmd
netsh interface ipv4 delete address "Wi-Fi" 192.168.100
```

---

### Phương án C: Dùng máy ảo (VirtualBox / Hyper-V / WSL)

### Bước 1: Cài máy ảo
- VirtualBox: tải Windows 10 ISO
- Hyper-V: bật trong Windows Features
- VMware Workstation Player (free)

#### Bước 2: Cấu hình máy ảo dùng **Bridged Network** (không phải NAT)
→ Máy ảo có IP riêng cùng dải với máy thật

#### Bước 3: Trên máy thật (Server)
```bash
tao_certificates.bat
# Build và chạy Server
```

#### Bước 4: Copy 3 file từ máy thật sang máy ảo:
- `Certificates/ca.cer`
- `Certificates/client.pfx`
- File project Client (build sẵn `FileTransfer.Client\bin\Debug\`)

#### Bước 5: Trên máy ảo, sửa `App.config`:
```xml
<add key="ServerHost" value="192.168.1.50" />
<!-- IP của máy thật -->
```

#### Bước 6: Chạy Client trên máy ảo

✅ **Test được:** Network thực tế, mTLS handshake qua mạng

---

## 🌐 Cách 3: Test với 2 thiết bị thật (cùng WiFi/LAN)

### Yêu cầu:
- 2 máy Windows cùng kết nối **1 WiFi/Router**
- Tắt firewall hoặc mở port 5000

### Bước 1: Trên máy SERVER

#### 1.1. Lấy IP LAN
```cmd
ipconfig
```
Tìm dòng `IPv4 Address` của card WiFi/Ethernet, ví dụ: `172.16.99.141`

#### 1.2. Tạo certificate (script tự động lấy IP)
```bash
tao_certificates.bat
```

#### 1.3. Mở port 5000 trong Windows Firewall
Mở **CMD as Admin**:
```cmd
netsh advfirewall firewall add rule name="FileTransfer Server" dir=in action=allow protocol=TCP localport=5000
```

#### 1.4. Build và chạy Server

### Bước 2: Copy file sang máy CLIENT

Copy 3 file từ má Server sang máy Client (qua USB / network share / Google Drive):

```
Certificates/ca.cer       ← BẮT BUỘC
Certificates/client.pfx   ← BẮT BUỘC
```

Đặt vào **đúng thư mục** trên máy Client:
```
project_Luat\Certificates\ca.cer
project_Luat\Certificates\client.pfx
```

### Bước 3: Trên máy CLIENT

#### 3.1. Sửa `FileTransfer.Client/App.config`:
```xml
<add key="ServerHost" value="172.16.99.141" />
<!-- IP LAN của máy Server -->
<add key="ServerPort" value="5000" />
```

#### 3.2. Build Solution
```
Visual Studio → Build → Rebuild Solution
```

#### 3.3. Chạy Client → Connect

### Bước 4: Testping (nếu lỗi)
Trên máy Client:
```cmd
ping 172.16.99.141
telnet 172.16.99.141 5000
```

Nếu `ping` không tới → kiểm tra:
- Cùng WiFi không?
- Firewall máy Server đã mở port 5000 chưa?
- Router có chặn isolation mode không?

---

## 🐛 Troubleshooting

### Lỗi 1: "Certificate is not signed by the trusted CA"
**Nguyên nhân:** `ca.cer` trên Client khác với CA đã ký Server cert.  
**Fix:** Copy lại `ca.cer` từ máy Server sang máy Client, build lại.

### Lỗi 2: "Certificate CN does not match expected hostname"
**Nguyên nhân:** IP đang connect không có trong subjectAltName của Server cert.  
**Fix:** Trên máy Server chạy `cap_nhat_server_cert.bat` để cập nhật IP, build lại.

### Lỗi 3: "The system cannot find the path specified"
**Nguyên nhân:** Không có file `server.pfx` / `client.pfx` trong `bin/Debug/Certificates/`.  
**Fix:** Chạy `tao_certificates.bat` rồi build lại trong Visual Studio.

### Lỗi 4: "Connection refused" / Timeout
**Nguyên nhân:** Firewall chặn / Server chưa chạy / IP sai.  
**Fix:**
- Trên Server: `netsh advfirewall firewall add rule name="FT" dir=in action=allow protocol=TCP localport=5000`
- Kiểm tra Server đang chạy vàã click "Start"
- Ping máy Server từ máy Client

### Lỗi 5: 2 thiết bị cùng WiFi nhưng không ping được
**Nguyên nhân:** Router bật **AP Isolation** (cách ly thiết bị).  
**Fix:**
- Vào router admin, tắt "AP Isolation" / "Client Isolation"
- Hoặc dùng dây mạng / hotspot từ điện thoại

---

## 💡 Khuyến nghị test cho đồ án

**Để demo trước hội đồng**, nên test theo thứ tự:

1. ✅ **Test localhost** trước (Cách 1) - đảm bảo logic OK
2. ✅ **Test 2 Client cùng máy** (Cách 2A) - đảm bảo multi-client OK
3. ✅ **Test 2 thiết bị thật** (Cách 3) - demo trên LAN

**Khi demo:**
- Dùng **hotspot điện thoại** làm WiFi → tránh tường lửa trường học
- Backup sẵn certificate đã hoạt động vào USB
- Kiểm tra trước 1 ngày