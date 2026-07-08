# 🔐 02 - Giải Thích CA, TLS, SSL

## Certificate Authority, TLS Handshake, và Bảo Mật Kết Nối

---

## 📋 MỤC LỤC

- [1. Mở đầu - Câu chuyện về bức thư bí mật](#1-mở-đầu---câu-chuyện-về-bức-thư-bí-mật)
- [2. Public Key và Private Key](#2-public-key-và-private-key)
- [3. Certificate là gì?](#3-certificate-là-gì)
- [4. CA - Certificate Authority](#4-ca---certificate-authority)
- [5. Root CA và Certificate Chain](#5-root-ca-và-certificate-chain)
- [6. TLS vs SSL](#6-tls-vs-ssl)
- [7. TLS Handshake](#7-tls-handshake)
- [8. Sơ đồ TLS Handshake](#8-sơ-đồ-tls-handshake)
- [9. Log mẫu TLS Handshake](#9-log-mẫu-tls-handshake)
- [10. Tại sao phải dùng CA?](#10-tại-sao-phải-dùng-ca)
- [11. Nếu bỏ CA thì sao?](#11-nếu-bỏ-ca-thì-sao)
- [12. Common Mistakes](#12-common-mistakes)
- [13. Thuật ngữ cần nhớ](#13-thuật-ngữ-cần-nhớ)
- [14. Tổng kết](#14-tổng-kết)

---

## 1. Mở đầu - Câu chuyện về bức thư bí mật

### 📜 Câu chuyện 1: Hộp thư có khóa

Hãy tưởng tượng bạn muốn gửi một bức thư bí mật cho người bạn:

```
Cách thông thường:
  Bạn viết thư → Bỏ vào phong bì → Gửi bưu điện → Bạn nhận
  (Ai cũng có thể mở phong bì ra đọc)

Cách an toàn hơn:
  Bạn viết thư → Bỏ vào hộp sắt có khóa → Gửi → Chỉ bạn mới có chìa
  (Vấn đề: Làm sao gửi chìa khóa cho người nhận?)
```

**Vấn đề then chốt**: Làm sao để gửi "chìa khóa" một cách an toàn?

### 📜 Câu chuyện 2: Hai ổ khóa

Giải pháp: Dùng **2 ổ khóa**!

```text
Bước 1: Bạn nhận gửi một cái hộp mở (không khóa) cho bạn
         Trong hộp có một ổ khóa đang mở (public key)

Bước 2: Bạn bỏ thư vào hộp, khóa lại bằng ổ khóa đó
         → Chỉ người có chìa (private key) mới mở được

Bước 3: Bạn gửi hộp đã khóa đi
         → Dù có bị chặn giữa đường, không ai mở được

Bước 4: Người nhận dùng chìa (private key) mở hộp, đọc thư
```

Đây chính là **nguyên lý của mã hóa bất đối xứng** (asymmetric encryption)!

---

## 2. Public Key và Private Key

### 🔑 Khái niệm cốt lõi

Mỗi người/thực thể có **MỘT CẶP KHÓA**:

| Loại khóa | Tên gọi | Ví dụ | Có thể chia sẻ? |
|-----------|---------|-------|-----------------|
| 🔓 **Public Key** | Khóa công khai | Như ổ khóa của hộp thư | ✅ Có, cho ai cũng được |
| 🔒 **Private Key** | Khóa bí mật | Như chìa khóa của hộp thư | ❌ KHÔNG, phải giữ kín |

### 🎯 Công dụng của cặp khóa

**1. Mã hóa (Encryption)** - Ai đó gửi dữ liệu cho bạn:
```
Người gửi:  Dùng PUBLIC KEY của bạn → Mã hóa dữ liệu → Gửi đi
Bạn:        Nhận dữ liệu đã mã hóa → Dùng PRIVATE KEY → Giải mã
```

**2. Ký số (Digital Signature)** - Bạn chứng minh mình là ai:
```
Bạn:        Lấy dữ liệu → Ký bằng PRIVATE KEY → Gửi kèm chữ ký
Người nhận: Nhận dữ liệu + Chữ ký → Dùng PUBLIC KEY của bạn → Xác minh
```

### 🏠 Ví dụ đời thường

```text
Giống như:
- Public Key = Địa chỉ nhà của bạn (ai cũng biết)
- Private Key = Chìa khóa cửa nhà bạn (chỉ bạn có)

Ai cũng có thể gửi thư đến địa chỉ nhà bạn (mã hóa bằng public key)
Nhưng CHỈ BẠN mới mở cửa vào nhà được (giải mã bằng private key)
```

---

## 3. Certificate là gì?

### 📜 Định nghĩa đơn giản

**Certificate** (Chứng chỉ số) = **"Căn cước công dân điện tử"**

Giống như CMND của bạn:
```
CMND giấy:              Certificate điện tử:
├─ Ảnh thẻ              ├─ Public Key
├─ Họ tên               ├─ Common Name (tên máy chủ)
├─ Ngày sinh            ├─ Organization (tổ chức)
├─ Ngày cấp             ├─ Valid From (hiệu lực từ)
├─ Ngày hết hạn         ├─ Valid To (hiệu lực đến)
├─ Nơi cấp              ├─ Issuer (do ai cấp)
└─ Con dấu              └─ Chữ ký số của CA
```

### 🏗️ Cấu trúc của một Certificate

```text
┌─────────────────────────────────────────────────┐
│                 CERTIFICATE                      │
├─────────────────────────────────────────────────┤
│  Version: 3                                      │
│  Serial Number: 0x4A8B9C1D2E3F...               │
│  Signature Algorithm: SHA256-RSA                 │
│                                                  │
│  ISSUER:                                         │
│    CN = FileTransfer Root CA                     │
│    O = FileTransfer                              │
│    C = VN                                        │
│                                                  │
│  SUBJECT:                                        │
│    CN = Server01                                 │
│    O = FileTransfer                              │
│                                                  │
│  VALIDITY:                                       │
│    Not Before: 2024-01-01                        │
│    Not After : 2025-01-01                        │
│                                                  │
│  PUBLIC KEY:                                     │
│    Algorithm: RSA                                │
│    Key Size: 2048 bits                           │
│    Key Data: [2048-bit key...]                   │
│                                                  │
│  EXTENSIONS:                                     │
│    Subject Alternative Name:                     │
│        DNS: server01.example.com                 │
│        IP: 192.168.1.100                         │
│    Key Usage: Digital Signature, Key Encipherment│
│    Extended Key Usage: Server Authentication     │
│                                                  │
│  SIGNATURE: [Chữ ký số của CA]                   │
└─────────────────────────────────────────────────┘
```

### 🔍 Các trường quan trọng

| Trường | Ý nghĩa | Ví dụ |
|--------|---------|-------|
| **Subject** | Chủ thể - người được cấp cert | `CN=MyServer, O=Company` |
| **Issuer** | Người cấp cert | `CN=FileTransfer Root CA` |
| **Validity** | Thời hạn hiệu lực | 1 năm, 10 năm |
| **Public Key** | Khóa công khai của chủ thể | RSA 2048-bit |
| **Signature** | Chữ ký của CA xác nhận cert thật | Được ký bằng private key của CA |

---

## 4. CA - Certificate Authority

### 🏛️ Định nghĩa

**CA (Certificate Authority)** = "Cục Cảnh Sát Cấp CMND Điện Tử"

CA là một tổ chức **đáng tin cậy** có nhiệm vụ:
1. Tạo ra **Root Certificate** (con dấu quốc gia)
2. **Xác minh danh tính** của người xin cấp certificate
3. **Ký** vào certificate để xác nhận "cái này thật"
4. **Thu hồi** certificate nếu cần

### 🏢 Ví dụ CA trong thực tế

| CA Nổi tiếng | Vai trò | Giá |
|-------------|---------|-----|
| **Let's Encrypt** | CA miễn phí cho Internet | Miễn phí |
| **DigiCert** | CA thương mại lớn | $300+/năm |
| **GlobalSign** | CA doanh nghiệp | $200+/năm |
| **🔴 FileTransfer CA** | CA RIÊNG của project này | Tự tạo, free |

### 🏠 FileTransfer CA hoạt động thế nào?

```text
┌─────────────────────────────────────────────────────┐
│                   FileTransfer CA                    │
│  (Port 9443)                                        │
│                                                     │
│  1. Khởi tạo:                                       │
│     - Tạo Root CA key (RSA 4096 bit)                │
│     - Tự ký Root Certificate (10 năm)               │
│     - Lưu private key (mã hóa DPAPI)                │
│                                                     │
│  2. Khi có yêu cầu cấp cert:                        │
│     - Nhận CSR (Certificate Signing Request)        │
│     - Kiểm tra thông tin                            │
│     - Dùng Root CA private key để ký                 │
│     - Trả về signed certificate                     │
│                                                     │
│  3. Quản lý:                                        │
│     - Theo dõi cert đã cấp                          │
│     - Log tất cả hoạt động                          │
│     - Lưu trữ an toàn                               │
└─────────────────────────────────────────────────────┘
```

### 📝 Quy trình xin cấp Certificate

```text
Client/Server                          CA
    │                                  │
    │ 1. Tạo cặp key (RSA)            │
    │    (Public Key + Private Key)    │
    │                                  │
    │ 2. Tạo CSR (Certificate          │
    │    Signing Request)              │
    │    - Gửi public key              │
    │    - Gửi thông tin               │
    │      (Tên, tổ chức, IP)          │
    │═════════════════════════════════►│
    │                                  │
    │                                  │ 3. Kiểm tra thông tin
    │                                  │ 4. Ký bằng Root CA key
    │                                  │ 5. Tạo certificate
    │                                  │
    │◄═════════════════════════════════│
    │ 6. Nhận certificate              │
    │ 7. Lưu vào máy                   │
    │ 8. Dùng cho TLS handshake       │
    │                                  │
```

---

## 5. Root CA và Certificate Chain

### 🌳 Certificate Chain là gì?

Không chỉ có **1** certificate. Có cả một **chuỗi** (chain):

```text
┌─────────────────────────────────────┐
│     ROOT CA (Self-Signed)           │
│                                     │
│  - Tự nó ký cho chính nó            │
│  - Độ tin cậy TUYỆT ĐỐI            │
│  - 10 năm hiệu lực                  │
│  - Được cài đặt sẵn trong hệ thống  │
│  - Private key cực kỳ bảo mật       │
└──────────────────┬──────────────────┘
                   │ Ký (Sign)
                   ▼
┌─────────────────────────────────────┐
│     INTERMEDIATE CA (Tùy chọn)      │
│                                     │
│  - Được Root CA ký                  │
│  - Dùng để cấp certificate thực tế  │
│  - Bảo vệ Root CA (không dùng trực  │
│    tiếp)                            │
└──────────────────┬──────────────────┘
                   │ Ký (Sign)
                   ▼
┌─────────────────────────────────────┐
│     LEAF CERTIFICATE (Server/Client)│
│                                     │
│  - Certificate thực tế dùng hàng    │
│    ngày                             │
│  - 1 năm hiệu lực                   │
│  - Được dùng trong TLS handshake    │
│  - Server OR Client Authentication  │
└─────────────────────────────────────┘
```

### 🏢 Ví dụ: Công ty bảo vệ

```text
Root CA = Giám đốc công ty (ký toàn bộ, rất hiếm khi dùng)
  ↓
Intermediate CA = Trưởng phòng bảo vệ (được giám đốc ủy quyền)
  ↓
Leaf Certificate = Thẻ nhân viên bảo vệ (dùng hàng ngày)
```

### 🔐 Tại sao phải có Chain?

**Bảo vệ Root CA**: Nếu private key của Root CA bị lộ, TOÀN BỘ hệ thống sụp đổ!

```text
Nếu dùng Root CA trực tiếp:
  Root Private Key bị lộ → Kẻ xấu tự ký certificate → Giả mạo mọi thứ
  → Thảm họa!

Nếu dùng Chain (Root → Intermediate → Leaf):
  Leaf private key bị lộ → Chỉ ảnh hưởng 1 certificate
  Intermediate private key bị lộ → Có thể revoke, cấp lại
  Root private key an toàn (không dùng hàng ngày)
```

---

## 6. TLS vs SSL

### 🔍 Định nghĩa

| Giao thức | Tên đầy đủ | Ra mắt | Trạng thái |
|-----------|-----------|--------|------------|
| **SSL 2.0** | Secure Sockets Layer | 1995 | ❌ Đã lỗi thời, mất an toàn |
| **SSL 3.0** | Secure Sockets Layer | 1996 | ❌ Đã lỗi thời, mất an toàn |
| **TLS 1.0** | Transport Layer Security | 1999 | ❌ Không nên dùng |
| **TLS 1.1** | Transport Layer Security | 2006 | ❌ Không nên dùng |
| **TLS 1.2** | Transport Layer Security | 2008 | ✅ An toàn, phổ biến |
| **TLS 1.3** | Transport Layer Security | 2018 | ✅ An toàn nhất, nhanh nhất |

### 🎯 Project này dùng TLS nào?

**.NET 8 mặc định dùng TLS 1.2 hoặc TLS 1.3** tùy vào hệ điều hành.

```csharp
// Trong code, SslStream tự động chọn phiên bản tốt nhất
var sslStream = new SslStream(
    innerStream: networkStream,
    leaveInnerStreamOpen: false,
    userCertificateSelectionCallback: SelectLocalCertificate,
    userCertificateValidationCallback: ValidateServerCertificate
);
```

### 📝 Lưu ý quan trọng

> **SSL và TLS thực chất là cùng một giao thức, chỉ khác phiên bản.** 
> Khi bạn nghe "SSL", thực ra người ta đang nói về TLS.
> "TLS/SSL" là cách gọi chung cho cả hai.

---

## 7. TLS Handshake

### 🤝 Định nghĩa

**TLS Handshake** là "cái bắt tay" giữa Client và Server trước khi truyền dữ liệu thật.

Giống như:
```
Bạn gặp người lạ:
  1. "Xin chào, tôi là A"        → ClientHello
  2. "Chào A, tôi là B"          → ServerHello
  3. "Đây là CMND của tôi"       → Certificate
  4. "Đây là CMND của tôi"       → Certificate (mTLS)
  5. "OK, tin tưởng nhau rồi"    → Finished
  6. "Bắt đầu nói chuyện nhé"    → Application Data
```

### 🎯 Mục đích của TLS Handshake

1. **Xác thực** (Authentication): Chứng minh danh tính
2. **Thương lượng** (Negotiation): Thống nhất thuật toán mã hóa
3. **Tạo session key**: Key TẠM THỜI cho phiên này

---

## 8. Sơ đồ TLS Handshake

### 📋 TLS Handshake 1 chiều (Server chỉ cho Client)

```text
Client                               Server
  │                                    │
  │ 1. ClientHello                     │
  │    - TLS version                   │
  │    - Cipher suites (AES, ChaCha)   │
  │    - Random number                 │
  │═══════════════════════════════════►│
  │                                    │
  │ 2. ServerHello                     │
  │    - Chọn TLS version              │
  │    - Chọn cipher suite             │
  │    - Random number                 │
  │◄═══════════════════════════════════│
  │                                    │
  │ 3. Server sends Certificate       │
  │    - Server's certificate          │
  │      (Public key + CA signature)   │
  │◄═══════════════════════════════════│
  │                                    │
  │ 4. ServerHelloDone                 │
  │◄═══════════════════════════════════│
  │                                    │
  │ 5. ClientKeyExchange              │
  │    - Tạo PreMasterSecret           │
  │    - Mã hóa bằng Server's Public   │
  │      Key                           │
  │═══════════════════════════════════►│
  │                                    │
  │ 6. ChangeCipherSpec                │
  │    - "Từ giờ dùng key mới nhé"    │
  │═══════════════════════════════════►│
  │                                    │
  │ 7. Client Finished                │
  │    - Dữ liệu đã mã hóa            │
  │═══════════════════════════════════►│
  │                                    │
  │ 8. ChangeCipherSpec                │
  │◄═══════════════════════════════════│
  │                                    │
  │ 9. Server Finished                │
  │◄═══════════════════════════════════│
  │                                    │
  │ === SECURE CONNECTION ESTABLISHED ===
  │  (Dùng session key cho AES)        │
  │                                    │
```

### 📋 TLS Handshake 2 chiều (mTLS) - Project này dùng

```text
Client                               Server
  │                                    │
  │ === GIỐNG TLS 1 CHIỀU ===        │
  │ 1. ClientHello                     │
  │═══════════════════════════════════►│
  │ 2. ServerHello                     │
  │◄═══════════════════════════════════│
  │ 3. Server sends Certificate       │
  │◄═══════════════════════════════════│
  │                                    │
  │ 4. Server requests Client         │
  │    Certificate (CertificateRequest)│
  │    → "Bạn cũng phải xuất trình     │
  │       CMND của bạn!"               │
  │◄═══════════════════════════════════│
  │                                    │
  │ 5. Client sends Certificate       │
  │    → "Đây là CMND của tôi"        │
  │═══════════════════════════════════►│
  │                                    │
  │ 6. Client verifies Server's cert  │
  │    Server verifies Client's cert  │
  │    → Cả 2 cùng kiểm tra lẫn nhau  │
  │                                    │
  │ 7. ClientKeyExchange              │
  │═══════════════════════════════════►│
  │ 8. ChangeCipherSpec               │
  │═══════════════════════════════════►│
  │ 9. ClientFinished                 │
  │═══════════════════════════════════►│
  │ 10. ChangeCipherSpec               │
  │◄═══════════════════════════════════│
  │ 11. ServerFinished                 │
  │◄═══════════════════════════════════│
  │                                    │
  │ === MUTUAL TLS SECURE ===         │
  │  (Cả 2 đều đã xác thực lẫn nhau)  │
  │                                    │
```

---

## 9. Log mẫu TLS Handshake

### 📝 Log khi kết nối thành công (FileTransfer Server)

```text
[10:30:15] INFO: TCP Client connected from 192.168.1.50:54321
[10:30:15] INFO: Starting TLS handshake with Client 'Client01'
[10:30:15] DEBUG: TLS version negotiated: TLS 1.2
[10:30:15] DEBUG: Cipher suite: TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384
[10:30:15] INFO: Server sent certificate: CN=TransferServer, O=FileTransfer
[10:30:15] INFO: Server requested client certificate (CertificateRequest)
[10:30:15] INFO: Received client certificate: CN=Client01, O=FileTransfer
[10:30:15] INFO: Validating client certificate against CA...
[10:30:15] DEBUG: Client certificate issuer: CN=FileTransfer Root CA
[10:30:15] DEBUG: Certificate chain built successfully
[10:30:15] DEBUG: Root CA certificate found in trusted store
[10:30:15] INFO: ✅ Client certificate validated successfully
[10:30:15] DEBUG: Session key established (AES-256-GCM)
[10:30:15] INFO: ✅ TLS handshake complete. Secure channel established.
[10:30:15] INFO: Client 'Client01' authenticated via mTLS
```

### 📝 Log khi kết nối THẤT BẠI

```text
[10:31:00] WARN: TCP Client connected from 192.168.1.99:12345
[10:31:00] INFO: Starting TLS handshake with unknown client
[10:31:00] ERROR: ❌ TLS handshake failed!
[10:31:00] ERROR: RemoteCertificateNotValid - 
         The certificate provided by the client is not valid.
[10:31:00] ERROR: Details: The certificate chain was not trusted.
         The root CA certificate is not installed.
[10:31:00] WARN: Connection from 192.168.1.99 closed.
```

---

## 10. Tại sao phải dùng CA?

### 🔐 Lý do 1: Xác thực danh tính

```text
KHÔNG có CA:                           CÓ CA:
                                        
"Tôi là Server"                         "Tôi là Server" + Certificate
  ↑                                       ↑
  Ai cũng có thể nói vậy                Chỉ Server có certificate
  → Không thể tin tưởng                   thật mới nói được
  → Dễ bị giả mạo                         → Có thể tin tưởng
```

### 🔐 Lý do 2: Ngăn chặn Man-in-the-Middle

```text
KHÔNG có CA:
  Client ←→ [Hacker] ←→ Server
               ↑
          Hacker đứng giữa, giả làm Server với Client,
          giả làm Client với Server
          → Đọc hết dữ liệu!

CÓ CA (mTLS):
  Client ←→ [Hacker] ←→ Server
               ↑
          Hacker KHÔNG có certificate thật
          → Client từ chối kết nối
          → Server từ chối kết nối
```

### 🔐 Lý do 3: Proof of Private Key Ownership

Khi CA cấp certificate, CA **không chỉ cấp không**. CA kiểm tra:
1. Bạn có private key không? (Bằng cách yêu cầu bạn tạo CSR)
2. Bạn có quyền sở hữu domain/IP đó không?

Điều này gọi là **Proof of Possession** (bằng chứng sở hữu).

---

## 11. Nếu bỏ CA thì sao?

### 🚫 Kịch bản 1: Không có CA, không có certificate

```text
Client                                  Server
  │                                       │
  │ "Kết nối TCP"                        │
  │═════════════════════════════════════►│
  │ "Gửi password"                       │
  │═════════════════════════════════════►│
  │ "OK, đăng nhập"                      │
  │◄══════════════════════════════════════│
  │                                       │
  │ [Hacker đang ngồi giữa đường]        │
  │ [Sniff toàn bộ dữ liệu]             │
  │ [Password của bạn bị lộ]             │
```

### 🚫 Kịch bản 2: Dùng certificate nhưng không có CA

```text
Server tự tạo certificate:
  - Không ai kiểm tra
  - Không ai xác nhận
  - Certificate "tự chế"

Vấn đề: Nếu certificate không được CA ký, làm sao biết nó thật?
→ Giống như bạn tự in CMND cho mình
```

### 🚫 Kịch bản 3: Chỉ có TLS 1 chiều (Server cert)

```text
Client kiểm tra Server: ✅ OK
Nhưng Server không kiểm tra Client:
  - Bất kỳ ai cũng có thể kết nối
  - Hacker kết nối, gửi file độc hại
  - Server không biết ai đang kết nối

Đây là lý do project này dùng MUTUAL TLS!
```

---

## 12. Common Mistakes

### ❌ Lỗi 1: "NotSignatureValid"

```text
Error: Chain building failed: NotSignatureValid

Nguyên nhân:
  - Certificate đã bị sửa đổi
  - CA private key không khớp với certificate
  - Certificate bị hỏng

Cách fix:
  - Xin cấp lại certificate mới từ CA
  - Kiểm tra checksum file certificate
```

### ❌ Lỗi 2: "Certificate expired"

```text
Error: The certificate is expired

Nguyên nhân:
  - Certificate hết hạn (mặc định 1 năm)
  - Server/Client không cập nhật certificate mới

Cách fix:
  - Xin cấp certificate mới từ CA
  - Cập nhật certificate trên máy
```

### ❌ Lỗi 3: "Untrusted root"

```text
Error: The root CA is not trusted

Nguyên nhân:
  - Root CA certificate chưa được cài đặt
  - Root CA certificate bị xóa

Cách fix:
  - Cài đặt Root CA certificate vào Trusted Root Store
  - Kiểm tra certificate store
```

### ❌ Lỗi 4: "Hostname mismatch"

```text
Error: The hostname does not match the certificate

Nguyên nhân:
  - Kết nối tới IP khác với IP trong certificate
  - Dùng localhost nhưng cert chỉ cho 192.168.1.x

Cách fix:
  - Cấp lại certificate với đúng IP/DNS
  - Hoặc kết nối đúng với IP trong certificate
```

---

## 13. Thuật ngữ cần nhớ

| Thuật ngữ | Giải thích đơn giản |
|-----------|---------------------|
| **Public Key** | Ổ khóa - ai cũng có thể dùng để khóa hộp |
| **Private Key** | Chìa khóa - chỉ mình bạn có |
| **Certificate** | CMND điện tử - chứng minh danh tính |
| **CA** | Cục cảnh sát cấp CMND điện tử |
| **Root CA** | Con dấu quốc gia - nguồn gốc của tin tưởng |
| **CSR** | Đơn xin cấp CMND |
| **Signature** | Chữ ký số - xác nhận thật |
| **Chain** | Chuỗi tin tưởng: Root → Intermediate → Leaf |
| **TLS** | Giao thức bắt tay bảo mật |
| **Handshake** | Cái bắt tay - quá trình thiết lập kết nối an toàn |
| **Session Key** | Key tạm cho phiên làm việc |
| **Cipher Suite** | Bộ thuật toán mã hóa |
| **mTLS** | Bắt tay 2 chiều - cả 2 bên đều xác thực |

---

## 14. Tổng kết

### ✅ Những gì bạn đã học được:

1. **Public/Private Key**: Cặp khóa bất đối xứng
2. **Certificate**: CMND điện tử
3. **CA**: Trung tâm cấp và xác thực certificate
4. **Root CA**: Nguồn gốc của sự tin tưởng
5. **Certificate Chain**: Chuỗi tin tưởng
6. **TLS vs SSL**: Giao thức bảo mật
7. **TLS Handshake**: Quá trình bắt tay 13 bước
8. **Tại sao cần CA**: Xác thực, chống giả mạo, proof of ownership

### 🎯 Chuẩn bị cho bài tiếp theo:

Bài tiếp theo **[03_MutualTLS.md](03_MutualTLS.md)** sẽ giải thích CHI TIẾT về Mutual TLS:
- Tại sao mTLS quan trọng
- Passport analogy
- Cách mTLS hoạt động trong project
- Mã nguồn mẫu

### 💡 Ghi nhớ

> **Internet không an toàn. CA và TLS là những gì làm cho nó an toàn.**
> 
> Không có CA, bạn không thể biết bạn đang nói chuyện với ai.
> Không có TLS, bạn không thể nói chuyện riêng tư.
> Cả hai đều cần thiết như không khí để thở trong thế giới số.