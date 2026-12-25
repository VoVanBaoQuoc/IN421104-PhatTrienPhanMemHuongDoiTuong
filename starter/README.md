# Ch04 — EF Core, PostgreSQL và Full API: EduHub Database

Bài tập Ch04 (HĐ1.3) đã hoàn thành đầy đủ **6/6 nhiệm vụ (100/100 điểm)**.
CLO liên quan: CLO1, CLO2, CLO4 (và CLO5, CLO7 qua quy trình Pull Request và tự nghiên cứu).

## Cấu trúc

```text
EduHub.Domain          Entities (Member, Club, Event, Registration) + interface repository + IUnitOfWork
EduHub.Application     Service/Handler, DTO + mapping, PagedResult/PageRequest, AppException, IEventReportQuery
EduHub.Infrastructure  EduHubDbContext (Fluent API + SeedAsync), EF repositories, EfUnitOfWork,
                       DapperEventReportQuery (SQL thuần), Migrations/Init
EduHub.API             Controllers, Requests (validation), GlobalExceptionHandler (ProblemDetails), Serilog
EduHub.Tests           xUnit + Moq + SQLite in-memory (22 test)
```

## Tóm tắt các nhiệm vụ đã hoàn thành

| Nhiệm vụ | Trạng thái | Nội dung chính |
|---|---|---|
| 1. EF Core, PostgreSQL, migration, seeding (20đ) | Hoàn thành | Fluent API (`members`, `clubs`, `events`, `registrations`), unique index `(StudentId)`, `(Email)`, `(MemberId, EventId)`, `SeedAsync` idempotent, migration `Init`, tự migrate ở Development |
| 2. Repository và Unit of Work (15đ) | Hoàn thành | `EfUnitOfWork`, `EfClubRepository`, `EfEventRepository`, `EfRegistrationRepository`, `async/await` và `CancellationToken` toàn chuỗi |
| 3. CRUD, DTO, validation, phân trang (25đ) | Hoàn thành | `IQueryable` (`filter → order → skip/take`), `ClubService`, `EventService`, `GetEventsQueryHandler`, DataAnnotations + `[FutureDate]` |
| 4. Registration API (15đ) | Hoàn thành | Đăng ký (404 → 404 → 409 → 400), hủy đăng ký (đổi trạng thái `Cancelled`), danh sách kèm `Member`, 6 test Moq |
| 5. Dapper cho báo cáo (10đ) | Hoàn thành | `DapperEventReportQuery` (`JOIN clubs`, `LEFT JOIN registrations`, `GROUP BY`, `HAVING COUNT(...) >= @minRegistered`) |
| 6. ProblemDetails và Serilog (15đ) | Hoàn thành | `GlobalExceptionHandler` (RFC 9457, `traceId`, ẩn lỗi 500 ngoài Development), cấu hình Serilog và message template có cấu trúc |

## Chạy và kiểm thử

```bash
# Khởi động PostgreSQL 16 (đặt DB_PORT=5433 nếu cổng 5432 đã bị chiếm)
docker compose up -d

# Build và chạy toàn bộ 22 unit/integration test (SQLite in-memory + Moq, không cần PostgreSQL thật)
dotnet build EduHub.sln
dotnet test EduHub.sln

# Chạy API (Development tự migrate và seed dữ liệu mẫu)
dotnet run --project EduHub.API --urls http://localhost:5000
# Swagger UI: http://localhost:5000/swagger
```

## Danh sách Endpoint

| Method | Route | Mã trạng thái |
|---|---|---|
| `GET` | `/api/clubs?search=&page=&pageSize=` | `200` (PagedResult) |
| `GET`, `PUT`, `DELETE` | `/api/clubs/{id}` | `200` / `404`, `204` |
| `POST` | `/api/clubs` | `201` / `400` |
| `GET` | `/api/events?clubId=&search=&page=&pageSize=` | `200` (PagedResult) |
| `GET`, `PUT`, `DELETE` | `/api/events/{id}` | `200` / `400` / `404`, `204` |
| `POST` | `/api/events` | `201` / `400` |
| `POST` | `/api/events/{eventId}/registrations` | `201` / `400` / `404` / `409` |
| `GET` | `/api/events/{eventId}/registrations` | `200` / `404` |
| `DELETE` | `/api/events/{eventId}/registrations/{registrationId}` | `204` / `404` |
| `GET` | `/api/reports/events?minRegistered=` | `200` (Dapper) |

## Ghi chú thiết kế

1. **Vì sao dự án có `IEventRepository` nhưng không tạo `IMemberRepository` hay generic `IRepository<T>`?**
   - `Event`, `Club`, `Registration` là các aggregate có luật nghiệp vụ và truy vấn đặc thù (lọc, phân trang, đếm đăng ký còn hiệu lực, join kèm thông tin thành viên), cần trừu tượng hóa để tầng Application dễ kiểm thử bằng Moq và không phụ thuộc EF Core.
   - `Member` trong phạm vi Chương 4 chỉ cần kiểm tra tồn tại khi đăng ký sự kiện (đã có `MemberExistsAsync` trong `IRegistrationRepository`), nên tạo thêm `IMemberRepository` sẽ dư thừa.
   - Generic `IRepository<T>` chỉ bọc lại `DbSet<T>` mà không thêm giá trị nghiệp vụ nào, lại khó biểu diễn các truy vấn chuyên biệt của từng aggregate.

2. **`IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work? Nêu một lý do giữ và một lý do bỏ.**
   - **Lý do giữ**: Giúp tầng Application giữ được ranh giới Clean Architecture (chỉ phụ thuộc abstraction ở Domain, không cần tham chiếu EF Core), dễ mock `SaveChangesAsync` trong unit test và đảm bảo handler gom nhiều thay đổi để lưu đúng một lần trong cùng transaction.
   - **Lý do bỏ**: Với dự án nhỏ hoặc nhóm chấp nhận coupling nhẹ với EF Core, `DbContext` vốn đã cài đặt sẵn mẫu Unit of Work nên thêm lớp bọc `EfUnitOfWork` tạo thêm mã lặp (indirection) không thật sự cần thiết.
