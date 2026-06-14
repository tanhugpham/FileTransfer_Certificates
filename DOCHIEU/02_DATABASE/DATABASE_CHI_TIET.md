# 🗄 Database và Entity Framework

## Công nghệ

- **Database:** PostgreSQL (hosted trên Render Cloud)
- **ORM:** Entity Framework Core 3.1.32
- **Connection:** Pomelo.EntityFrameworkCore.MySql

## Các bảng

### 1. Users

Lưu thông tin người dùng.

```sql
CREATE TABLE Users (
    Id SERIAL PRIMARY KEY,
    Username VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,    -- BCrypt hash
    CreatedAt TIMESTAMP DEFAULT NOW()
);
```

### 2. ClientSessions

Lưu lịch sử đăng nhập.

```sql
CREATE TABLE ClientSessions (
    Id SERIAL PRIMARY KEY,
    Username VARCHAR(255) NOT NULL,
    IpAddress VARCHAR(45) NOT NULL,
    LoggedInAt TIMESTAMP DEFAULT NOW()
);
```

### 3. TransferHistories

Lưu lịch sử upload/download.

```sql
CREATE TABLE TransferHistories (
    Id SERIAL PRIMARY KEY,
    Username VARCHAR(255) NOT NULL,
    FileName VARCHAR(255) NOT NULL,
    FileSize BIGINT NOT NULL,
    TransferType VARCHAR(50) NOT NULL,  -- 'Upload', 'Download', 'DownloadShared'
    Status VARCHAR(50) NOT NULL,
    TransferredAt TIMESTAMP DEFAULT NOW()
);
```

### 4. FileTransferStates

Lưu trạng thái upload để hỗ trợ Resume.

```sql
CREATE TABLE FileTransferStates (
    Id SERIAL PRIMARY KEY,
    FileId VARCHAR(255) NOT NULL UNIQUE,   -- MD5 hash của file
    FileName VARCHAR(255) NOT NULL,
    TotalBytes BIGINT NOT NULL,
    BytesReceived BIGINT NOT NULL DEFAULT 0,
    LastChunkIndex INT NOT NULL DEFAULT -1,
    IsCompleted BOOLEAN DEFAULT FALSE,
    UpdatedAt TIMESTAMP DEFAULT NOW()
);
```

### 5. SharedFiles

Lưu mã chia sẻ file.

```sql
CREATE TABLE SharedFiles (
    Id SERIAL PRIMARY KEY,
    ShareCode VARCHAR(255) NOT NULL UNIQUE,
    OwnerUsername VARCHAR(255) NOT NULL,
    FileName VARCHAR(255) NOT NULL,
    AllowedUsername VARCHAR(255),       -- NULL = ai cũng download được
    CreatedAt TIMESTAMP DEFAULT NOW()
);
```

## Quan hệ giữa các bảng

```
Users (1) ──── (N) TransferHistories
  │                   │
  │                   └── Mỗi user có nhiều lịch sử
  │
  ├── (N) ClientSessions
  │       └── Mỗi user có nhiều phiên đăng nhập
  │
  ├── (N) FileTransferStates
  │       └── Mỗi user có nhiều file đang upload
  │
  └── (N) SharedFiles
          └── Mỗi user có thể tạo nhiều mã chia sẻ
```

## Entity Framework

### AppDbContext

**File:** `FileTransfer.Server/Database/AppDbContext.cs`

```csharp
public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<ClientSession> ClientSessions { get; set; }
    public DbSet<TransferHistory> TransferHistories { get; set; }
    public DbSet<FileTransferState> FileTransferStates { get; set; }
    public DbSet<SharedFile> SharedFiles { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        string connStr = ConfigurationManager
            .ConnectionStrings["PostgreSqlConnection"]
            .ConnectionString;
        options.UseMySql(connStr, ServerVersion.AutoDetect(connStr));
    }
}
```

### Connection String

Trong `App.config`:

```xml
<connectionStrings>
    <add name="PostgreSqlConnection"
         connectionString="Server=host;Port=5432;Database=filetransfer;
                           Uid=username;Password=password;" />
</connectionStrings>
```

## Luồng sử dụng Database

### Login
```
User login
  → AuthService.LoginAsync()
    → AppDbContext.Users.FirstOrDefault(u == username)
    → BCrypt.Verify(password, hash)
    → AppDbContext.ClientSessions.Add(session)
    → SaveChangesAsync()
```

### Upload complete
```
File upload xong
  → FileTransferStateService.SaveProgressAsync()
    → AppDbContext.FileTransferStates.AddOrUpdate
    → SaveChangesAsync()
  → TransferHistoryService.SaveAsync()
    → AppDbContext.TransferHistories.Add
    → SaveChangesAsync()
```

## Ưu điểm

1. **PostgreSQL**: Mạnh mẽ, ổn định, mã nguồn mở
2. **EF Core**: ORM phổ biến, dễ sử dụng
3. **Resume Upload**: FileTransferStates lưu trạng thái chi tiết
4. **Audit Trail**: TransferHistories ghi lại mọi hoạt động

## Nhược điểm

1. **Không có Migration tự động**: Schema tạo thủ công qua SQL script
2. **In-memory offers**: Push offer không được persist (mất khi restart)
3. **Connection string plaintext**: Password database trong config file