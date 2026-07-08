# 🔑 04 - AES/RSA Hybrid Encryption

## Mã hóa lai - Kết hợp sức mạnh của AES và RSA

---

## 📋 MỤC LỤC

- [1. Mở đầu - Vấn đề trao đổi khóa](#1-mở-đầu---vấn-đề-trao-đổi-khóa)
- [2. AES - Mã hóa đối xứng](#2-aes---mã-hóa-đối-xứng)
- [3. RSA - Mã hóa bất đối xứng](#3-rsa---mã-hóa-bất-đối-xứng)
- [4. So sánh AES vs RSA](#4-so-sánh-aes-vs-rsa)
- [5. Hybrid Encryption](#5-hybrid-encryption)
- [6. Tại sao dùng cả AES và RSA?](#6-tại-sao-dùng-cả-aes-và-rsa)
- [7. Flow Hybrid Encryption trong FileTransfer](#7-flow-hybrid-encryption-trong-filetransfer)
- [8. Code mẫu - AES Encryption](#8-code-mẫu---aes-encryption)
- [9. Code mẫu - RSA Key Exchange](#9-code-mẫu---rsa-key-exchange)
- [10. Secure Channel Establishment](#10-secure-channel-establishment)
- [11. Tại sao RSA cho identity, AES cho data?](#11-tại-sao-rsa-cho-identity-aes-cho-data)
- [12. Nếu chỉ dùng 1 loại mã hóa thì sao?](#12-nếu-chỉ-dùng-1-loại-mã-hóa-thì-sao)
- [13. Common Mistakes](#13-common-mistakes)
- [14. Tổng kết](#14-tổng-kết)

---

## 1. Mở đầu - Vấn đề trao đổi khóa

### 📦 Câu chuyện: Gửi quà bí mật

Bạn muốn gửi một món quà bí mật cho người bạn ở xa. Bạn có:

- **Hộp sắt**: Có thể khóa để bảo vệ quà (giống mã hóa)
- **Khóa vàng**: Khóa mạnh, nhưng RẤT NẶNG (giống RSA)
- **Khóa bạc**: Khóa nhẹ, NHANH, nhưng phải có bản sao (giống AES)

```text
Vấn đề:
  Nếu dùng khóa vàng (RSA): 
    - An toàn tuyệt đối
    - Nhưng mỗi lần khóa/mở tốn rất nhiều thời gian
    - Không thể gửi quà lớn (file lớn)
  
  Nếu dùng khóa bạc (AES):
    - Rất nhanh, gửi được quà lớn
    - Nhưng phải gửi bản sao khóa cho bạn
    - Nếu gửi khóa bình thường, ai cũng có thể copy

Giải pháp:
  Dùng CẢ HAI!
  
  Bước 1: Bạn gửi hộp sắt (chưa khóa) cho người bạn
  Bước 2: Người bạn bỏ khóa bạc vào hộp, khóa bằng khóa vàng của bạn
  Bước 3: Bạn mở hộp bằng khóa vàng của mình, lấy khóa bạc ra
  Bước 4: Bạn và người bạn đều có khóa bạc giống nhau
  Bước 5: Cả 2 dùng khóa bạc để gửi quà cho nhau
```

**Đây chính là HYBRID ENCRYPTION!**

---

## 2. AES - Mã hóa đối xứng

### 🔍 Định nghĩa

**AES (Advanced Encryption Standard)** là thuật toán mã hóa **đối xứng**:
- **Một key** dùng cho cả mã hóa và giải mã
- Cực kỳ NHANH (có thể mã hóa GB dữ liệu/giây)
- Được chính phủ Hoa Kỳ phê chuẩn

### 🏠 Ví dụ đời thường

```text
AES giống như một két sắt có ổ khóa thường:

  Bạn khóa két bằng chìa khóa → Gửi két đi
  Người nhận có chìa giống hệt → Mở két

  ✅ Nhanh, đơn giản
  ❌ Vấn đề: Làm sao gửi chìa khóa an toàn?
```

### ⚙️ Cách AES hoạt động

```text
MÃ HÓA AES:

┌──────────┐    ┌─────────────────┐    ┌──────────┐
│          │    │                 │    │          │
│  File    │───►│  AES Encrypt    │───►│  Encrypted│
│  "Hello" │    │  (với Key K)    │    │  Data     │
│          │    │                 │    │  "x7F3..."│
└──────────┘    └─────────────────┘    └──────────┘
                      │
                      │ Key K (phải giống nhau)
                      ▼
┌──────────┐    ┌─────────────────┐    ┌──────────┐
│          │    │                 │    │          │
│  File    │◄───│  AES Decrypt    │◄───│  Encrypted│
│  "Hello" │    │  (với Key K)    │    │  Data     │
│          │    │                 │    │  "x7F3..."│
└──────────┘    └─────────────────┘    └──────────┘
```

### 📊 Thông số AES trong project

| Thông số | Giá trị | Giải thích |
|----------|---------|------------|
| **Key Size** | 256 bit (32 bytes) | Cực kỳ an toàn |
| **Block Size** | 128 bit (16 bytes) | Tiêu chuẩn AES |
| **Mode** | CBC | Cipher Block Chaining |
| **Padding** | PKCS7 | Đệm cho block cuối |
| **IV** | 128 bit (16 bytes) | Vector khởi tạo |

---

## 3. RSA - Mã hóa bất đối xứng

### 🔍 Định nghĩa

**RSA (Rivest–Shamir–Adleman)** là thuật toán mã hóa **bất đối xứng**:
- Có **2 key**: Public Key (công khai) + Private Key (bí mật)
- CHẬM hơn AES rất nhiều (100-1000 lần)
- Dùng để mã hóa key, KHÔNG dùng để mã hóa dữ liệu lớn

### 🏠 Ví dụ đời thường

```text
RSA giống như hộp thư có 2 ổ khóa:

  Ổ khóa 1 (Public Key): Ai cũng có thể khóa hộp
  Ổ khóa 2 (Private Key): Chỉ bạn mới mở được

  ✅ An toàn: Không cần gửi chìa khóa
  ❌ CHẬM: Khóa/mở rất lâu (không dùng cho file lớn)
```

### ⚙️ Cách RSA hoạt động

```text
MÃ HÓA RSA:

┌──────────┐    ┌─────────────────┐    ┌─────────────────┐
│          │    │                 │    │                 │
│  AES Key │───►│  RSA Encrypt    │───►│  Encrypted Key │
│  (32B)   │    │  (Public Key)   │    │  (256B)         │
│          │    │                 │    │                 │
└──────────┘    └─────────────────┘    └─────────────────┘
                                                │
                                                ▼
                                       ┌─────────────────┐
                                       │                 │
                                       │  RSA Decrypt    │
                                       │  (Private Key)  │
                                       │                 │
                                       └─────────────────┘
                                                │
                                                ▼
                                       ┌─────────────────┐
                                       │                 │
                                       │  AES Key        │
                                       │  (32B)          │
                                       │                 │
                                       └─────────────────┘
```

### 📊 Thông số RSA trong project

| Thông số | Giá trị | Giải thích |
|----------|---------|------------|
| **Key Size** | 2048-4096 bit | Key càng lớn càng an toàn |
| **Signature** | SHA256 | Thuật toán hash để ký |
| **Padding** | OAEP/PKCS1 | Chống tấn công padding |

---

## 4. So sánh AES vs RSA

### 📋 Bảng so sánh chi tiết

| Tiêu chí | AES | RSA |
|----------|-----|-----|
| **Loại** | Đối xứng (1 key) | Bất đối xứng (2 keys) |
| **Tốc độ** | ⚡ Rất nhanh (~1GB/giây) | 🐢 Chậm (~1MB/giây) |
| **An toàn** | ✅ Rất an toàn (256-bit) | ✅ Rất an toàn (2048-bit) |
| **Dùng cho** | Dữ liệu lớn (file, stream) | Key nhỏ, chữ ký số |
| **Key size** | 128-256 bit | 2048-4096 bit |
| **Vấn đề** | Phải chia sẻ key | Chậm, giới hạn dữ liệu |

### 🏎️ Ví dụ tốc độ

```text
Mã hóa file 1GB:
  AES-256:  ~1-2 giây  ✅✅✅
  RSA-2048: ~30-60 phút ❌❌❌

Mã hóa key AES (32 bytes):
  AES:     Không áp dụng
  RSA:     ~0.01 giây ✅
```

### 💡 Kết luận

> **AES để mã hóa file, RSA để mã hóa KEY của AES**
> 
> Đây là lý do gọi là **HYBRID ENCRYPTION** (mã hóa lai)

---

## 5. Hybrid Encryption

### 🎯 Định nghĩa

**Hybrid Encryption** là kết hợp:
- **RSA**: Mã hóa AES Key (an toàn, dù chậm vì key nhỏ)
- **AES**: Mã hóa dữ liệu thật (nhanh, dù phải chia sẻ key)

### 📋 Sơ đồ Hybrid Encryption

```text
HYBRID ENCRYPTION - TỔNG THỂ:

╔═══════════════════════════════════════════════════╗
║                   NGƯỜI GỬI                      ║
║                                                   ║
║  1. Tạo AES Key ngẫu nhiên (32 bytes)             ║
║                                                   ║
║  2. Mã hóa FILE bằng AES Key:                     ║
║     File ──AES_Encrypt(K_aes)──► Encrypted_File   ║
║                                                   ║
║  3. Mã hóa AES Key bằng RSA Public Key của Server:║
║     K_aes ──RSA_Encrypt(Pub_Server)──► Enc_Key    ║
║                                                   ║
║  4. Gửi: Encrypted_File + Enc_Key                 ║
╚═══════════════════════════════════════════════════╝
                           │
                           ▼
╔═══════════════════════════════════════════════════╗
║                   NGƯỜI NHẬN (SERVER)            ║
║                                                   ║
║  5. Nhận: Encrypted_File + Enc_Key                ║
║                                                   ║
║  6. Giải mã AES Key bằng RSA Private Key:         ║
║     Enc_Key ──RSA_Decrypt(Pri_Server)──► K_aes    ║
║                                                   ║
║  7. Giải mã FILE bằng AES Key:                    ║
║     Encrypted_File ──AES_Decrypt(K_aes)──► File   ║
║                                                   ║
║  ✅ File gốc đã được khôi phục                    ║
╚═══════════════════════════════════════════════════╝
```

### 🎬 Ví dụ thực tế với số liệu

```text
GIẢ SỬ:
  File: document.pdf (10MB)
  AES Key: x7F3A9B2C... (32 bytes)
  Server RSA Public Key: [2048-bit key]

QUÁ TRÌNH GỬI:
  1. Tạo AES Key: x7F3A9B2C...    (0.001s)
  2. AES Encrypt document.pdf     (0.05s)  ⚡ Nhanh!
  3. RSA Encrypt AES key           (0.02s)  ⚡ Nhanh vì key nhỏ!
  4. Gửi lên mạng                  (2s)
                                    ──────────
  Tổng cộng:                       ~2.07s ✅

NẾU DÙNG RSA CHO TOÀN BỘ FILE:
  1. RSA Encrypt document.pdf     (300s = 5 phút) ❌❌❌
  2. Gửi lên mạng                  (2s)
                                    ──────────
  Tổng cộng:                       ~302s = 5 phút ❌
```

---

## 6. Tại sao dùng cả AES và RSA?

### 🤔 Vấn đề: Nếu chỉ dùng AES

```text
Client                          Server
  │                               │
  │ "Đây là AES Key: XYZ"        │
  │──────────────────────────────►│
  │                               │
  │ [Hacker ngồi giữa đường]     │
  │ [Đọc được AES Key: XYZ]      │
  │                               │
  │ "File đã mã hóa: abc123..."  │
  │──────────────────────────────►│
  │                               │
  │ [Hacker giải mã file]        │
  │ [File bị lộ!]                │
```

**Kết luận**: AES key gửi plaintext → Tin tặc có key → Giải mã hết file!

### 🤔 Vấn đề: Nếu chỉ dùng RSA

```text
Client                          Server
  │                               │
  │ Mã hóa file 1GB bằng RSA...  │
  │ Mất 30 phút                  │
  │ CPU 100%                     │
  │                               │
  │ Không khả thi!               │
```

**Kết luận**: RSA quá chậm cho file lớn!

### ✅ Giải pháp: Hybrid Encryption

```text
LỚP 1: RSA bảo vệ AES Key
  AES Key được mã hóa bằng RSA Public Key của Server
  → Chỉ Server mới giải mã được (bằng Private Key)
  → Tin tặc không có Private Key → Không lấy được AES Key

LỚP 2: AES mã hóa dữ liệu
  File thật được mã hóa bằng AES (cực nhanh)
  → Dù có lấy được dữ liệu, cũng không giải mã được (không có key)

KẾT HỢP:
  ✅ RSA: An toàn (vì chỉ mã hóa key nhỏ)
  ✅ AES: Nhanh (vì mã hóa dữ liệu lớn)
  ✅ Cả 2: Bảo mật + Hiệu suất
```

---

## 7. Flow Hybrid Encryption trong FileTransfer

### 📋 Toàn bộ flow

```text
FILETRANSFER HYBRID ENCRYPTION FLOW:

┌────────────────────────────────────────────────────────────────┐
│  BƯỚC 1: SETUP (KHI KẾT NỐI LẦN ĐẦU)                       │
│                                                                │
│  Client                          Server                        │
│    │                               │                           │
│    │ 1. mTLS Handshake            │  (đã học ở bài 03)       │
│    │══════════════════════════════►│                           │
│    │                               │                           │
│    │ 2. Client tạo AES Key        │                           │
│    │    (32 bytes ngẫu nhiên)      │                           │
│    │                               │                           │
│    │ 3. Client mã hóa AES Key     │                           │
│    │    bằng RSA Public Key       │                           │
│    │    của Server (lấy từ cert)  │                           │
│    │                               │                           │
│    │ 4. Gửi AES Key đã mã hóa    │                           │
│    │══════════════════════════════►│                           │
│    │                               │                           │
│    │                               │ 5. Server giải mã AES Key│
│    │                               │    bằng RSA Private Key  │
│    │                               │                           │
│    │                               │ 6. Lưu AES Key tạm thời  │
│    │                               │    cho phiên này         │
│    │                               │                           │
│  === CẢ 2 ĐỀU CÓ CÙNG AES KEY ===                             │
│                                                                │
├────────────────────────────────────────────────────────────────┤
│  BƯỚC 2: TRUYỀN FILE (MỖI CHUNK ĐƯỢC MÃ HÓA AES)           │
│                                                                │
│  Client:                                                       │
│    File ──chia chunk 64KB──► Chunk_1, Chunk_2, ... Chunk_N    │
│                              │         │              │        │
│                              ▼         ▼              ▼        │
│                         AES_Enc  AES_Enc  ...  AES_Enc        │
│                              │         │              │        │
│                              ▼         ▼              ▼        │
│                         Enc_C1    Enc_C2    ...    Enc_CN      │
│                              │         │              │        │
│  Server:                                                       │
│                         Enc_C1    Enc_C2    ...    Enc_CN      │
│                              │         │              │        │
│                              ▼         ▼              ▼        │
│                         AES_Dec  AES_Dec  ...  AES_Dec        │
│                              │         │              │        │
│                              ▼         ▼              ▼        │
│                         Chunk_1   Chunk_2  ...   Chunk_N       │
│                              │         │              │        │
│                              └────┬────┘──────────────┘        │
│                                   ▼                            │
│                              File gốc hoàn chỉnh               │
└────────────────────────────────────────────────────────────────┘
```

---

## 8. Code mẫu - AES Encryption

### 📄 AesEncryptionHelper.cs

```csharp
// File: FileTransfer.Shared/Security/AesEncryptionHelper.cs

public static class AesEncryptionHelper
{
    /// <summary>
    /// Mã hóa dữ liệu bằng AES-256 CBC
    /// </summary>
    public static byte[] Encrypt(byte[] plainData, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.KeySize = 256;      // 256-bit key
        aes.BlockSize = 128;    // 128-bit block
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        
        aes.Key = key;          // Key 32 bytes
        aes.IV = iv;            // IV 16 bytes
        
        using var ms = new MemoryStream();
        using var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write);
        
        cs.Write(plainData, 0, plainData.Length);
        cs.FlushFinalBlock();
        
        return ms.ToArray();
    }
    
    /// <summary>
    /// Giải mã dữ liệu bằng AES-256 CBC
    /// </summary>
    public static byte[] Decrypt(byte[] encryptedData, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.BlockSize = 128;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        
        aes.Key = key;
        aes.IV = iv;
        
        using var ms = new MemoryStream(encryptedData);
        using var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
        using var result = new MemoryStream();
        
        cs.CopyTo(result);
        return result.ToArray();
    }
    
    /// <summary>
    /// Mã hóa file chunk (64KB) trước khi gửi
    /// </summary>
    public static FileChunkDto EncryptChunk(FileChunkDto chunk, byte[] aesKey, byte[] iv)
    {
        return new FileChunkDto
        {
            FileId = chunk.FileId,
            ChunkIndex = chunk.ChunkIndex,
            ChunkData = Encrypt(chunk.ChunkData, aesKey, iv),
            IsLastChunk = chunk.IsLastChunk
        };
    }
}
```

---

## 9. Code mẫu - RSA Key Exchange

### 📄 Code cho việc trao đổi key

```csharp
// === PHÍA CLIENT: Tạo và mã hóa AES Key ===

public class ClientKeyExchange
{
    private byte[] _aesKey;
    private byte[] _iv;
    
    /// <summary>
    /// Tạo AES Key ngẫu nhiên cho phiên này
    /// </summary>
    public (byte[] Key, byte[] IV) GenerateAesKey()
    {
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.GenerateKey();
        aes.GenerateIV();
        
        _aesKey = aes.Key;
        _iv = aes.IV;
        
        return (aes.Key, aes.IV);
    }
    
    /// <summary>
    /// Mã hóa AES Key bằng RSA Public Key của Server
    /// </summary>
    public byte[] EncryptAesKeyWithRsa(X509Certificate2 serverCert)
    {
        using var rsa = serverCert.GetRSAPublicKey();
        
        // Mã hóa AES Key bằng RSA
        byte[] encryptedKey = rsa.Encrypt(_aesKey, RSAEncryptionPadding.OaepSHA256);
        byte[] encryptedIV = rsa.Encrypt(_iv, RSAEncryptionPadding.OaepSHA256);
        
        // Kết hợp encrypted key + iv
        return Combine(encryptedKey, encryptedIV);
    }
}

// === PHÍA SERVER: Giải mã AES Key ===

public class ServerKeyExchange
{
    private readonly X509Certificate2 _serverCert;
    
    /// <summary>
    /// Giải mã AES Key bằng RSA Private Key của Server
    /// </summary>
    public (byte[] Key, byte[] IV) DecryptAesKey(byte[] encryptedData)
    {
        using var rsa = _serverCert.GetRSAPrivateKey();
        
        // Tách encrypted key và iv
        var (encryptedKey, encryptedIV) = Split(encryptedData);
        
        // Giải mã bằng RSA Private Key
        byte[] aesKey = rsa.Decrypt(encryptedKey, RSAEncryptionPadding.OaepSHA256);
        byte[] aesIV = rsa.Decrypt(encryptedIV, RSAEncryptionPadding.OaepSHA256);
        
        return (aesKey, aesIV);
    }
}
```

---

## 10. Secure Channel Establishment

### 🏗️ Toàn bộ quá trình thiết lập kênh an toàn

```text
KÊNH AN TOÀN FILETRANSFER - 3 LỚP BẢO VỆ:

┌──────────────────────────────────────────────────────────────┐
│  LỚP 1: TRANSPORT LAYER (mTLS)                             │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  TLS 1.2/1.3 - Mã hóa TOÀN BỘ luồng dữ liệu           │ │
│  │  - Client ↔ Server: Xác thực lẫn nhau (cert)          │ │
│  │  - Dữ liệu trên đường truyền được mã hóa TLS          │ │
│  │  - Ngăn chặn sniff, MITM                               │ │
│  └────────────────────────────────────────────────────────┘ │
│                           │                                  │
│                           ▼                                  │
│  LỚP 2: KEY EXCHANGE (RSA)                                 │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Client tạo AES Key → Mã hóa bằng RSA Public Key      │ │
│  │  → Gửi lên Server → Server giải mã bằng RSA Private   │ │
│  │  → Cả 2 có cùng AES Key                                │ │
│  └────────────────────────────────────────────────────────┘ │
│                           │                                  │
│                           ▼                                  │
│  LỚP 3: DATA ENCRYPTION (AES)                              │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Mỗi chunk 64KB được mã hóa AES trước khi gửi         │ │
│  │  → Dữ liệu được bảo vệ thêm 1 lớp nữa                 │ │
│  │  → Ngay cả khi TLS bị phá, AES vẫn bảo vệ             │ │
│  └────────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────┘
```

### 🛡️ Tại sao cần cả 3 lớp?

```text
TẤN CÔNG                           LỚP 1 (mTLS)  LỚP 2 (RSA)  LỚP 3 (AES)
─────────────────────────────────  ─────────────  ──────────── ────────────
Sniff dữ liệu trên đường truyền     ✅ Chặn được  ✅ Chặn được  ✅ Chặn được  
Man-in-the-Middle                   ✅ Chặn được  ❌            ❌
Giả mạo Client                      ✅ Chặn được  ❌            ❌
TLS bị phá vỡ                       ❌            ✅ Chặn được  ✅ Chặn được
RSA key bị lộ                       ❌            ❌            ✅ Chặn được
AES key bị lộ                       ❌            ❌            ❌

Kết luận: 3 lớp bảo vệ 3 điểm khác nhau → Bảo mật toàn diện
```

---

## 11. Tại sao RSA cho identity, AES cho data?

### 🤔 Câu hỏi cốt lõi

> **Tại sao không dùng RSA để mã hóa toàn bộ file?**
> **Tại sao không dùng AES để xác thực danh tính?**

### 🎯 RSA dùng cho Identity

RSA có cặp khóa **bất đối xứng** (public + private), phù hợp cho:

**1. Xác thực danh tính (Authentication)**:
```text
Nếu bạn có Private Key → Bạn là chủ sở hữu
Chỉ cần ký một message bằng Private Key → Ai cũng có thể xác minh
→ Dùng cho Certificate, Digital Signature
```

**2. Trao đổi khóa an toàn (Key Exchange)**:
```text
Bạn gửi AES Key cho người khác:
  - Mã hóa AES Key bằng Public Key của họ
  - Chỉ họ mới có Private Key để giải mã
  → AES Key được gửi an toàn
```

### 🎯 AES dùng cho Data

AES chỉ có **1 key** (đối xứng), nhưng **CỰC NHANH**:

```text
So sánh tốc độ mã hóa:
  AES-256:   ~1 GB/giây (dùng cho file lớn)
  RSA-2048:  ~1 MB/giây (dùng cho key nhỏ)

Với file 1GB:
  AES:  ~1 giây     ✅
  RSA:  ~17 phút    ❌
```

### 💡 Kết luận

| Mục đích | Thuật toán | Lý do |
|----------|-----------|-------|
| **Xác thực danh tính** | 🔑 RSA | Có 2 keys, public để xác minh |
| **Trao đổi khóa** | 🔑 RSA | Mã hóa key nhỏ an toàn |
| **Mã hóa dữ liệu** | 🔒 AES | Cực nhanh, phù hợp file lớn |

---

## 12. Nếu chỉ dùng 1 loại mã hóa thì sao?

### 🚫 Kịch bản 1: Chỉ dùng AES

```text
Client                              Server
  │                                   │
  │ "AES Key = ABC123"               │
  │─────────────────────────────────►│  [Gửi key plaintext!]
  │                                   │
  │ [Hacker đọc được key]            │
  │ [Hacker giải mã toàn bộ file]    │
  │                                   │
  Kết quả: Bảo mật = 0              │
```

### 🚫 Kịch bản 2: Chỉ dùng RSA

```text
Client: Mã hóa file 1GB bằng RSA...
         CPU 100%
         Mất 30 phút
         
  Client                            Server
    │                                 │
    │─── 30 phút sau ──►             │
    │ File (đã mã hóa RSA)           │
    │───────────────────────────────►│
    │                                 │
    │ Server giải mã RSA...          │
    │ Mất thêm 30 phút               │
    │ CPU 100%                       │
    │                                 │
  Kết quả: Mất 1 tiếng cho 1 file  │
           Không khả thi!             │
```

---

## 13. Common Mistakes

### ❌ Lỗi 1: Hardcode AES Key

```csharp
// SAI - Key hardcode trong code
private static readonly byte[] Key = { 21, 12, 43, ... }; // CỐ ĐỊNH!
private static readonly byte[] IV = { 11, 22, 33, ... };  // CỐ ĐỊNH!

// ĐÚNG - Key được tạo động mỗi phiên
var aesKey = new byte[32];
RandomNumberGenerator.Fill(aesKey); // NGẪU NHIÊN mỗi lần!
```

**Tại sao sai?**
- Key cố định → Hacker dịch ngược code → Lấy key → Giải mã hết file!
- Key phải được tạo MỚI cho mỗi phiên kết nối

### ❌ Lỗi 2: Dùng RSA với key quá nhỏ

```csharp
// SAI - RSA 1024 bit (không còn an toàn)
using var rsa = RSA.Create(1024);

// ĐÚNG - RSA 2048 bit (an toàn)
using var rsa = RSA.Create(2048);

// TỐT NHẤT - RSA 4096 bit (dùng cho Root CA)
using var rsa = RSA.Create(4096);
```

### ❌ Lỗi 3: Quên IV (Initialization Vector)

```csharp
// SAI - Dùng IV cố định
aes.IV = new byte[16] { 0, 0, 0, ... }; // CÙNG IV → Kết quả mã hóa giống nhau!

// ĐÚNG - IV ngẫu nhiên mỗi lần
aes.GenerateIV(); // KHÁC IV → Kết quả mã hóa KHÁC nhau dù cùng dữ liệu!
```

**Tại sao IV quan trọng?**
- Nếu cùng key + cùng IV → Cùng plaintext cho cùng ciphertext
- Hacker có thể nhận biết các file giống nhau
- IV phải ngẫu nhiên và khác nhau mỗi lần

### ❌ Lỗi 4: Padding Oracle Attack

```csharp
// Dễ bị tấn công nếu thông báo lỗi padding
try {
    aes.Decrypt(data);
} catch (CryptographicException ex) {
    // "Padding is invalid" - Hacker biết padding sai!
    Log(ex.Message); // ❌ Không nên lộ thông tin!
}

// An toàn: Không phân biệt lỗi padding vs lỗi khác
try {
    aes.Decrypt(data);
} catch {
    return null; // ✅ Không lộ thông tin
}
```

---

## 14. Tổng kết

### ✅ Những gì bạn đã học được:

1. **AES**: Mã hóa đối xứng - NHANH, dùng cho dữ liệu lớn
2. **RSA**: Mã hóa bất đối xứng - AN TOÀN, dùng cho key nhỏ
3. **Hybrid Encryption**: Kết hợp AES + RSA
4. **RSA cho identity**: Xác thực, chứng minh danh tính
5. **AES cho data**: Mã hóa nội dung file
6. **3 lớp bảo vệ**: mTLS → RSA → AES
7. **Common Mistakes**: Hardcode key, IV cố định, key quá nhỏ

### 🎯 Bài tiếp theo:

**[05_LuongHoatDongHeThong.md](05_LuongHoatDongHeThong.md)** - Luồng hoạt động tổng thể của hệ thống

### 💡 Ghi nhớ

> **Hybrid Encryption là "nguyên lý vàng" trong bảo mật:**
> - Dùng RSA để trao đổi AES Key an toàn
> - Dùng AES để mã hóa dữ liệu nhanh
> - Không bao giờ chỉ dùng 1 loại cho mọi thứ
>
> 🏠 Ví dụ cuối cùng: 
> RSA là két sắt ngân hàng (an toàn, nặng, đắt)
> AES là tủ khóa nhà bạn (nhanh, tiện, rẻ)
> Bạn dùng két sắt để gửi chìa tủ khóa, rồi dùng tủ khóa hàng ngày!