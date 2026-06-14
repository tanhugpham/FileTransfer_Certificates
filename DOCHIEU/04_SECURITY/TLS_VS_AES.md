# 🔄 TLS vs AES - Tại sao cần cả hai?

## Câu hỏi thường gặp

> "Đã có TLS mã hóa toàn bộ kết nối, tại sao còn phải AES mã hóa file?"

Đây là một câu hỏi rất hay. Câu trả lời nằm ở **Defense in Depth** (Phòng thủ theo chiều sâu).

## So sánh chi tiết

| Tiêu chí | TLS (mTLS) | AES-256 |
|----------|-----------|---------|
| **Mục đích** | Mã hóa **kênh truyền** | Mã hóa **dữ liệu** |
| **Phạm vi** | Toàn bộ TCP stream | Từng chunk file |
| **Thời điểm** | Khi kết nối | Khi upload |
| **Key** | Tạo mới mỗi kết nối | Cố định (trong config) |
| **Bảo vệ** | Trên đường truyền | Cả trên đường truyền và lưu trữ |
| **Phụ thuộc** | Certificate | Key bí mật |

## Kịch bản tấn công

### Kịch bản 1: Chỉ có TLS, không AES

```
Client                              Server
  │                                   │
  │── TLS Handshake ────────────────►│
  │   (Kết nối an toàn)              │
  │                                   │
  │── Upload file (plaintext) ──────►│
  │   File được bảo vệ trên mạng     │
  │                                   │
  │                                   │── Server lưu file xuống ổ cứng
  │                                   │── File là plaintext! ❌
```

**Vấn đề:** File trên ổ cứng server không được mã hóa. Nếu ai đó truy cập được vào server, họ đọc được file.

### Kịch bản 2: Cả TLS và AES

```
Client                              Server
  │                                   │
  │── TLS Handshake ────────────────►│
  │                                   │
  │── Upload file ──────────────────►│
  │   Chunk → AES.Encrypt            │
  │   → TLS.Encrypt → gửi            │
  │                                   │── TLS.Decrypt
  │                                   │── AES.Decrypt
  │                                   │── Lưu file plaintext
```

**Vấn đề vẫn còn?** Server lưu file dạng plaintext sau khi giải mã AES.

### Kịch bản 3: TLS bị tấn công (MITM)

```
Attacker                                  │
  │                                       │
  │── Giả mạo Certificate ──────────────►│
  │   (Nếu CA bị lộ)                     │
  │                                       │
  │── Upload file (đã AES) ────────────►│
  │   Attacker thấy dữ liệu đã mã hóa    │
  │   → Không đọc được                   │ ✅
```

Nếu chỉ có TLS, attacker đọc được file. Nhưng có AES, attacker chỉ thấy dữ liệu đã mã hóa.

## Luồng mã hóa thực tế

```
File gốc: [Hello World] (11 bytes)
        │
        ▼
AES.Encrypt
        │
        ├── IV (16 bytes ngẫu nhiên)
        ├── Dữ liệu đã mã hóa
        │
        ▼
[IV + EncryptedData] = 27 bytes
        │
        ▼
Gửi qua TLS Stream
        │
        ├── TLS tự động mã hóa TOÀN BỘ 27 bytes
        │
        ▼
Server nhận được
        │
        ├── TLS giải mã → [IV + EncryptedData]
        ├── AES.Decrypt với IV từ đầu
        │
        ▼
File gốc: [Hello World] ✅
```

## Tại sao Defense in Depth quan trọng?

Hãy tưởng tượng một căn nhà có 2 lớp cửa:

```
Căn nhà của bạn
┌─────────────────────────────┐
│                             │
│  ┌─── LỚP 1: CỔNG (TLS) ──┐│
│  │   Ngăn chặn kẻ lạ        ││
│  │   Bảo vệ bên ngoài       ││
│  └──────────────────────────┘│
│                             │
│  ┌─── LỚP 2: CỬA (AES) ───┐│
│  │   Bảo vệ bên trong      ││
│  │   Dự phòng khi cổng hỏng ││
│  └──────────────────────────┘│
│                             │
└─────────────────────────────┘
```

Nếu một lớp bị phá, lớp kia vẫn bảo vệ bạn.

## Kết luận

| Câu hỏi | Trả lời |
|----------|---------|
| Có thể bỏ TLS không? | ❌ Không. TLS bảo vệ toàn bộ kết nối |
| Có thể bỏ AES không? | ❌ Không. AES là lớp bảo vệ thứ hai |
| Cần cả hai? | ✅ **Bắt buộc.** Defense in Depth |