# 🤝 Mutual TLS (mTLS) - Xác Thực Hai Chiều

## TLS là gì?

TLS (Transport Layer Security) là giao thức bảo mật phổ biến nhất trên Internet. Nó được dùng để:
- Mã hóa dữ liệu giữa Client và Server
- Xác thực danh tính của Server
- Đảm bảo dữ liệu không bị thay đổi trên đường truyền

**HTTPS** chính là HTTP + TLS.

## Mutual TLS là gì?

Trong TLS thông thường, chỉ **Server** được xác thực (Client kiểm tra certificate của Server).

Trong **Mutual TLS (mTLS)**, **CẢ HAI** đều được xác thực:
- Server kiểm tra certificate của Client
- Client kiểm tra certificate của Server

```
TLS thông thường:
Client ───────► Server (có certificate)
  │                 │
  │  Chỉ Server     │
  │  được xác thực  │

mTLS (Mutual TLS):
Client (có cert) ◄──► Server (có cert)
  │                       │
  │  Cả hai đều           │
  │  được xác thực        │
```

## Kiến trúc Certificate

```
┌─────────────────────────────┐
│       CA (Certificate       │
│       Authority)            │
│  - Tự ký (Self-Signed)     │
│  - Cấp phát certificate     │
└─────────────┬───────────────┘
              │ Ký
     ┌────────┴────────┐
     ▼                 ▼
┌─────────┐     ┌─────────┐
│ Server  │     │ Client  │
│ Cert    │     │ Cert    │
│         │     │         │
│ server. │     │ client. │
│ pfx     │     │ pfx     │
└─────────┘     └─────────┘
```

## Luồng Handshake mTLS

```
Client                          Server
  │                               │
  │──── 1. TCP Connect ──────────►│
  │                               │
  │──── 2. ClientHello ──────────►│
  │   Gửi các thuật toán hỗ trợ   │
  │                               │
  │◄─── 3. ServerHello ───────────│
  │   Chọn thuật toán             │
  │◄─── Gửi Server Certificate ───│
  │◄─── Yêu cầu Client Cert ─────│
  │                               │
  │──── 4. Gửi Client Cert ──────►│
  │                               │
  │──── 5. Kiểm tra Server Cert ─►│
  │   - Hết hạn?                  │
  │   - Self-signed?              │
  │   - Chain hợp lệ?             │
  │   - Subject Name đúng?         │
  │                               │
  │◄─── 6. Kiểm tra Client Cert ──│
  │   - Hết hạn?                  │
  │   - Self-signed?              │
  │   - Chain hợp lệ?             │
  │                               │
  │──── 7. TLS Established ──────►│
  │   Kết nối an toàn             │
  │                               │
```

## Certificate Validation

Dự án kiểm tra certificate ở 4 khía cạnh:

### 1. Hết hạn (Expiry)
```csharp
public static void ValidateCertificateNotExpired(X509Certificate2 cert)
{
    if (DateTime.Now > cert.NotAfter || DateTime.Now < cert.NotBefore)
        throw new Exception("Certificate đã hết hạn");
}
```

### 2. Self-Signed
```csharp
public static void ValidateNotSelfSigned(X509Certificate2 cert)
{
    if (cert.Subject == cert.Issuer)
        throw new Exception("Certificate tự ký không được chấp nhận");
}
```

### 3. Chain of Trust
```csharp
public static void ValidateCertificateChain(X509Certificate2 cert, X509Certificate2 caCert)
{
    using (var chain = new X509Chain())
    {
        chain.ChainPolicy.ExtraStore.Add(caCert);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        
        if (!chain.Build(cert))
            throw new Exception("Certificate chain không hợp lệ");
    }
}
```

### 4. Subject Name (Client kiểm tra Server)
```csharp
public static void ValidateSubjectName(X509Certificate2 cert, string expectedHostname)
{
    // Kiểm tra CN trong certificate trùng với hostname
}
```

## File liên quan

| File | Vai trò |
|------|---------|
| `Shared/Security/CertificateHelper.cs` | Load certificate từ file .pfx |
| `Shared/Security/CertificateValidation.cs` | 4 bước kiểm tra certificate |
| `Server/Networking/TcpServer.cs` | TLS Handshake phía Server |
| `Client/Networking/TcpClientService.cs` | TLS Handshake phía Client |

## Ưu điểm của mTLS

1. **Bảo mật cao hơn TLS thông thường**
2. **Chỉ có Client có certificate mới kết nối được**
3. **Ngăn chặn MITM (Man-in-the-Middle)**
4. **Phù hợp cho ứng dụng nội bộ / IoT**

## Nhược điểm

1. **Khó triển khai**: Cần quản lý certificate cho mỗi Client
2. **Chi phí**: Certificate hết hạn cần gia hạn
3. **Phức tạp**: Cần CA riêng để cấp phát

## Kết luận

mTLS là lựa chọn phù hợp cho ứng dụng file transfer này vì:
- Tính bảo mật cao
- Yêu cầu xác thực hai chiều
- Phù hợp với môi trường doanh nghiệp