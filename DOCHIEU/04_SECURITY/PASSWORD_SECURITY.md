# 🔒 Password Security với BCrypt

## Vấn đề: Lưu mật khẩu thế nào?

Nếu lưu mật khẩu dạng plaintext (chữ thường), khi database bị hack:
- Attacker đọc được toàn bộ mật khẩu
- User dùng cùng mật khẩu ở nhiều nơi → bị lộ toàn bộ

**Giải pháp:** Hash mật khẩu trước khi lưu.

## Hash là gì?

Hash là một hàm toán học một chiều:
- Input: mật khẩu → Output: chuỗi hash
- **Không thể** từ chuỗi hash suy ngược lại mật khẩu gốc

```
"matkhau123" → Hash → "a7d8f3e2b1c9..."
```

## BCrypt là gì?

BCrypt là thuật toán hash được thiết kế đặc biệt cho mật khẩu.

### Đặc điểm:
1. **Có Salt**: Tự động tạo chuỗi ngẫu nhiên thêm vào mật khẩu
2. **Chậm**: Cố tình chậm để chống Brute Force
3. **Adaptive**: Có thể tăng độ khó theo thời gian

## Salt là gì?

Salt là một chuỗi ngẫu nhiên được thêm vào mật khẩu trước khi hash.

```
Không Salt:
"abc123" → Hash → "7a8b9c..." (giống nhau mọi lần)

Có Salt:
"abc123" + "xYz9" → Hash → "f1e2d3..." (lần 1)
"abc123" + "Km2p" → Hash → "8c7b6a..." (lần 2)
```

**Lợi ích:** Nếu 2 user có cùng mật khẩu, hash vẫn khác nhau.

## BCrypt trong dự án

File: `FileTransfer.Server/Services/AuthService.cs`

### Luồng đăng ký

```
User gửi: username = "luat", password = "abc123"
        │
        ▼
AuthService.RegisterAsync()
        │
        ├── BCrypt.HashPassword("abc123")
        │   → Kết quả: "$2a$11$K9xZ8yW7v6u5t4r3s2q1pO..."
        │     ├── $2a → Thuật toán BCrypt
        │     ├── 11 → Cost factor (độ khó)
        │     ├── 22 ký tự Salt
        │     └── 31 ký tự Hash
        │
        └── Lưu vào Database:
            Users.Username = "luat"
            Users.PasswordHash = "$2a$11$K9xZ8yW7v..."
```

### Luồng đăng nhập

```
User gửi: username = "luat", password = "abc123"
        │
        ▼
AuthService.LoginAsync()
        │
        ├── Tìm user trong DB: Users.Where(u == "luat")
        │
        ├── Lấy PasswordHash từ DB
        │   = "$2a$11$K9xZ8yW7v..."
        │
        ├── BCrypt.Verify("abc123", passwordHash)
        │   → Kiểm tra mật khẩu nhập vào với hash
        │   → Nếu đúng: Login thành công
        │   → Nếu sai: "Sai mật khẩu"
        │
        └── Lưu session: ClientSessions.Add(username, ip)
```

### Code thực tế

```csharp
// Đăng ký
public async Task<BaseResponseDto> RegisterAsync(string username, string password)
{
    var user = new User
    {
        Username = username,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password), // ← Hash
        CreatedAt = DateTime.Now
    };
    db.Users.Add(user);
    await db.SaveChangesAsync();
    return new BaseResponseDto { Success = true, Message = "Đăng ký thành công" };
}

// Đăng nhập
public async Task<BaseResponseDto> LoginAsync(string username, string password, string ip)
{
    var user = db.Users.FirstOrDefault(u => u.Username == username);
    if (user == null)
        return new BaseResponseDto { Success = false, Message = "Sai tài khoản" };

    bool valid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash); // ← Verify
    if (!valid)
        return new BaseResponseDto { Success = false, Message = "Sai mật khẩu" };

    // Lưu session
    var session = new ClientSession { Username = username, IpAddress = ip };
    db.ClientSessions.Add(session);
    await db.SaveChangesAsync();
    
    return new BaseResponseDto { Success = true, Message = "Đăng nhập thành công" };
}
```

## Tại sao không dùng Hash thường (MD5, SHA)?

| Thuật toán | Thời gian hash | An toàn? |
|-----------|:---:|:--------:|
| MD5 | 0.001ms | ❌ Có thể đảo ngược |
| SHA-1 | 0.005ms | ❌ Dễ bị tấn công |
| SHA-256 | 0.01ms | ⚠️ Quá nhanh |
| **BCrypt** | **100ms** | ✅ **An toàn** |

BCrypt chậm hơn MD5 khoảng **100,000 lần**, khiến cho việc thử hàng triệu mật khẩu trở nên bất khả thi.

## Kết luận

- BCrypt là tiêu chuẩn công nghiệp cho password hashing
- Dự án sử dụng `BCrypt.Net-Next` - thư viện phổ biến nhất cho .NET
- Password không bao giờ được lưu ở dạng có thể đọc được