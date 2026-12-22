# Ch04 — EF Core, PostgreSQL và Full API: EduHub Database (starter)

Bài tập Ch04, đánh giá theo HĐ1.3 (Bài tập chương). Đọc đề bài đầy đủ ở `../de-bai.html` và rubric ở `../rubric.html`.
CLO liên quan: CLO1, CLO2, CLO4 (và CLO5, CLO7 qua quy trình Pull Request và tự nghiên cứu).

Trạng thái: đã hoàn thành cả 6 nhiệm vụ.

## Chạy

```bash
docker compose up -d                       # PostgreSQL 16 (DB_PORT=5433 nếu cổng 5432 đã bị chiếm)
dotnet build
dotnet test
dotnet run --project EduHub.API --urls http://localhost:5000     # Swagger: http://localhost:5000/swagger
```

Migration `Init` đã có sẵn trong repo; ở Development ứng dụng tự migrate và seed khi khởi động (tắt bằng `Database__AutoMigrate=false`).

Nếu đổi `DB_PORT`, ghi đè connection string trước khi chạy API, ví dụ PowerShell:

```powershell
$env:DB_PORT = "5434"; docker compose up -d
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5434;Database=eduhub;Username=postgres;Password=secret"
```

Khi cần tạo thêm migration: `dotnet tool install --global dotnet-ef`.

## Các nhiệm vụ đã làm

| Nhiệm vụ | Việc cần làm | Nơi làm |
|---|---|---|
| 1. EF Core, PostgreSQL, migration, seeding (20đ) | `OnModelCreating`, `SeedAsync`, `AddDbContext`, tự động migrate khi khởi động, migration `Init` | `EduHubDbContext.cs`, `Program.cs` |
| 2. Repository và Unit of Work (15đ) | `EfUnitOfWork`, các hàm truy vấn của repository, DI | `Repositories/*.cs` |
| 3. CRUD, DTO, validation, phân trang (25đ) | `SearchAsync` (filter, order, skip/take), `EventService`, `ClubService`, `GetEventsQueryHandler`, validation trong `Requests.cs` | `EduHub.Application`, `Requests.cs` |
| 4. Registration API (15đ) | đăng ký, hủy, danh sách đăng ký, các test Moq | `RegisterForEventCommand.cs`, `RegistrationQueries.cs`, `EfRegistrationRepository.cs`, `EduHub.Tests` |
| 5. Dapper cho báo cáo (10đ) | câu SQL và `QueryAsync` | `DapperEventReportQuery.cs` |
| 6. ProblemDetails và Serilog (15đ) | `GlobalExceptionHandler`, `AddProblemDetails`, cấu hình Serilog, log có cấu trúc | `GlobalExceptionHandler.cs`, `Program.cs`, `appsettings.json` |

## Ghi chú thiết kế

**1. Vì sao có `IEventRepository` nhưng không tạo `IMemberRepository` hay generic `IRepository<T>`?**

Repository được tạo theo nhu cầu của use case. Event có CRUD, tìm kiếm và phân trang nên cần repository riêng. Với Member, bài này chỉ cần kiểm tra thành viên có tồn tại khi đăng ký, nên một hàm `MemberExistsAsync` trong `IRegistrationRepository` là đủ. Khi có API quản lý thành viên thì mới nên thêm `IMemberRepository`.

`IRepository<T>` gần như lặp lại `DbSet<T>`, trong khi các truy vấn thật sự cần (lọc theo club, đếm đăng ký còn hiệu lực) vẫn phải viết riêng. Nó cũng buộc mọi entity có đủ các thao tác, kể cả thao tác không nên có: đăng ký chỉ được hủy chứ không được xóa.

**2. `IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work?**

- Lý do giữ: lớp Application không phụ thuộc EF Core, và test có thể mock để kiểm tra `SaveChangesAsync` được gọi đúng một lần.
- Lý do bỏ: đây là một lớp bọc mỏng quanh `DbContext`, thêm một interface và một lớp phải bảo trì. Dự án nhỏ dùng thẳng `DbContext` sẽ gọn hơn.

Bài này giữ lại vì có unit test cho handler, và `EfUnitOfWork` còn là nơi đổi lỗi trùng unique index thành `ConflictException` (409).

**Giới hạn đã biết**

- Đăng ký đã hủy vẫn giữ dòng, và unique index `(MemberId, EventId)` tính cả dòng đó, nên thành viên đã hủy không đăng ký lại được cùng sự kiện (trả 409).
- Kiểm tra sức chứa và thêm đăng ký là hai bước riêng, nên hai thành viên khác nhau đăng ký chỗ cuối cùng một lúc vẫn có thể vượt sức chứa. Muốn chặn hẳn cần khóa dòng sự kiện hoặc transaction mức `Serializable`.

## Quy trình nộp bài

Làm trên nhánh `feature/ch04-<mssv>`, mỗi tính năng một commit theo Conventional Commits (ví dụ `feat(db): add EF Core mappings and Init migration`), rồi mở Pull Request về `main`, mô tả đủ what, why, how to test.
