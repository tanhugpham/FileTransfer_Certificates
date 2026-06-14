# 🔑 AES-256 Encryption - Mã Hóa File

## AES là gì?

AES (Advanced Encryption Standard) là một thuật toán mã hóa đối xứng (symmetric encryption). **Đối xứng** có nghĩa là:

- Cùng một key được dùng để **Encrypt** (mã hóa) và **Decrypt** (giải mã)
- Key phải được giữ bí mật
- AES-256 nghĩa là key dài 256 bit

## Tại sao dùng AES?

| Ưu điểm | Giải thích |
|---------|------------|
| **Tốc độ** | Mã hóa nhanh, phù hợp với file lớn |
| **Bảo mật** | AES-256 chưa từng bị phá vỡ |
| **Tiêu chuẩn** | Được NSA và chính phủ Hoa Kỳ phê duyệt |
| **Phổ biến** | Được hỗ trợ sẵn trong .NET |

## AES trong dự án

File: `FileTransfer.Shared/Security/AesEncryptionHelper.cs`

### Kiến trúc

```
File gốc (100MB)
        │
        ▼
Chia thành chunks (64KB mỗi chunk)
        │
        ├── Chunk 1 → AES.Encrypt → Gửi lên Server
        ├── Chunk 2 → AES.Encrypt → Gửi lên Server
        ├── Chunk 3 → AES.Encrypt → Gửi lên Server
        └── ...
```

### Code

```csharp
public static class AesEncryptionHelper
{
    // Đọc key từ App.config
    private static byte[] GetKey()
    {
        string base64 = ConfigurationManager.AppSettings["AesKey"];
        return Convert.FromBase64String(base64);
    }

    // Mã hóa một chunk
    public static byte[] Encrypt(byte[] plainData)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = GetKey();
            aes.GenerateIV(); // Tạo IV ngẫu nhiên cho mỗi chunk

            using (MemoryStream ms = new MemoryStream())
            {
                // Ghi IV vào đầu stream
                ms.Write(aes.IV, 0, aes.IV.Length);

                using (CryptoStream cs = new CryptoStream(
                    ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(plainData, 0, plainData.Length);
                }

                return ms.ToArray();
            }
        }
    }

    // Giải mã một chunk
    public static byte[] Decrypt(byte[] encryptedData)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = GetKey();

            // Đọc IV từ đầu stream
            byte[] iv = new byte[aes.IV.Length];
            Array.Copy(encryptedData, iv, iv.Length);
            aes.IV = iv;

            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(
                    ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(encryptedData, iv.Length, encryptedData.Length - iv.Length);
                }

                return ms.ToArray();
            }
        }
    }
}
```

### Giải thích code

1. **GetKey()**: Đọc AES key từ App.config (dạng Base64)
2. **Encrypt()**:
   - Tạo IV (Initialization Vector) ngẫu nhiên cho mỗi chunk
   - Ghi IV vào đầu dữ liệu đã mã hóa
   - Dùng AES.CreateEncryptor() để mã hóa
3. **Decrypt()**:
   - Đọc IV từ đầu dữ liệu
   - Dùng AES.CreateDecryptor() để giải mã

### IV là gì?

IV (Initialization Vector) là một giá trị ngẫu nhiên được thêm vào đầu mỗi chunk. Mục đích:

- Cùng một dữ liệu nhưng mỗi lần mã hóa ra kết quả khác nhau
- Ngăn chặn tấn công bằng cách so sánh các bản mã

## Luồng Upload với AES

```
Client                              Server
  │                                   │
  │── FileStart ────────────────────►│
  │                                   │
  │── FileChunk 1 ──────────────────►│
  │   Dữ liệu gốc                     │
  │   → AesEncrypt                   │
  │   → Gửi qua TLS                  │
  │                                   │── AesDecrypt
  │                                   │── Ghi vào ổ cứng
  │◄── Chunk OK ─────────────────────│
  │                                   │
  │── FileChunk 2 ...                │
  │                                   │
  │── FileComplete ────────────────►│
  │                                   │
```

## Key Management

Key AES được lưu trong `App.config`:

```xml
<add key="AesKey" value="base64_encoded_32_byte_key_here" />
```

**Lưu ý**: Đây là dạng cấu hình cơ bản. Trong production, nên dùng Azure Key Vault hoặc Windows Certificate Store.

## So sánh: AES vs TLS

| Tiêu chí | AES | TLS |
|----------|-----|-----|
| Loại | Mã hóa dữ liệu | Mã hóa kết nối |
| Phạm vi | Từng chunk file | Toàn bộ TCP stream |
| Key | 1 key cho tất cả | Key tự động tạo mỗi kết nối |
| Tốc độ | Nhanh | Chậm hơn một chút |
| Mục đích | Bảo vệ file | Bảo vệ kênh truyền |