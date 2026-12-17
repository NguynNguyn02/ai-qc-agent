# AiQc (C# backend base)

Bộ khung backend ASP.NET Core (.NET 8) theo Clean Architecture + CQRS (MediatR), EF Core SQL Server, JWT, Serilog. Không chứa nghiệp vụ, chỉ có module mẫu `Topic` để copy khi thêm tính năng.

## Dùng cho dự án mới

Đổi tên `AiQc` thành tên dự án (ví dụ `MyShop`):

```bash
# Linux / Git Bash
find . -depth -name '*AiQc*' -execdir bash -c 'mv "$1" "${1//AiQc/MyShop}"' _ {} \;
grep -rlI AiQc . --exclude-dir=.git | xargs sed -i 's/AiQc/MyShop/g'
```

## Cấu trúc

| Project | Vai trò |
|---|---|
| `AiQc.Api` | Controller, Program.cs (JWT, Swagger, Serilog, CORS, health check) |
| `AiQc.Application` | Command / Query / Handler (MediatR, CQRS), DTO, validation (FluentValidation) |
| `AiQc.Domain` | Entity, cấu hình EF Core, interface repository |
| `AiQc.Infrastructure` | `AppDbContext` (EF Core + SQL Server), repository, event store, Redis, RabbitMQ (MassTransit), Consul |
| `AiQc.Core` | Thư viện dùng chung: base `Entity` / `AuditableEntity` (CreatedBy, CreatedDate, ModifiedBy, ModifiedDate), IRepository, UnitOfWork, mediator, exception filter, phân trang/lọc, idempotent API, distributed lock, Telegram log sink |

Mỗi project tự đăng ký DI qua class `StartupApplication : IStartupApplication`, được `StartupBase` tìm và chạy tự động.

## Chạy thử

1. Cài .NET 8 SDK và SQL Server.
2. Copy `src/AiQc.Api/appsettings.Development.example.json` thành `appsettings.Development.json`, điền connection string và `Jwt:Key` (file này đã nằm trong `.gitignore`).
3. Tạo database: chạy lần lượt các file trong `database/scripts/` (mỗi thay đổi schema là một file SQL mới, đánh số tăng dần). Hoặc dùng EF migrations:
   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef migrations add Init -p src/AiQc.Infrastructure -s src/AiQc.Api -c AppDbContext
   dotnet ef database update -p src/AiQc.Infrastructure -s src/AiQc.Api -c AppDbContext
   ```
   Bảng `StoredEvent` (event store) cần tạo trong database của `EventStoreConnection`.
4. `dotnet run --project src/AiQc.Api` rồi mở http://localhost:5080/swagger

Redis, RabbitMQ và Consul đều là tuỳ chọn: để trống `Redis:Server`, `RabbitConfig:RabbitEnabled=false`, `ConsulOptions:ConsulAddress` rỗng thì app vẫn chạy. Lưu ý thuộc tính `[Idempotent]` chỉ dùng được khi đã cấu hình Redis.

## Thêm một tính năng mới (theo mẫu Topic)

1. Domain: `Models/Xxx.cs` (kế thừa `AuditableEntity, IAggregateRoot`; gọi `SetCreated` / `SetModified` trong handler), `Models/Configurations/XxxConfiguration.cs`, `Interfaces/IXxxRepository.cs`
2. Infrastructure: `Repository/XxxRepository.cs` (kế thừa `BaseRepository<Xxx>`), thêm `DbSet<Xxx>` vào `AppDbContext`, đăng ký repository trong `StartupApplication`
3. Application: `Commands/Xxx/*Command.cs`, `Queries/Xxx/*Query.cs`, `Dtos/XxxDto.cs`
4. Api: `Controllers/XxxController.cs` (kế thừa `BaseController`), `ViewModels/Xxx/*Request.cs`
