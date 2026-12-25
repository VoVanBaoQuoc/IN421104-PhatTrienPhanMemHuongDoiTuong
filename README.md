# EduHub Chương 4: EF Core, PostgreSQL, Dapper, ProblemDetails & Serilog

- **Học phần**: IN4211 — Phát triển phần mềm hướng đối tượng
- **Giảng viên**: ThS. Nguyễn Tuấn Kiệt
- **Sinh viên**: Võ Văn Bảo Quốc — **MSSV**: `0024419350`
- **Lớp**: `DHCNTT24E-IT`

---

## 1. Tóm tắt kết quả thực hiện (6/6 nhiệm vụ — 100 điểm)

| Nhiệm vụ | Trạng thái | Chi tiết thực hiện |
|---|---|---|
| **1. EF Core, PostgreSQL, Migration & Seeding** (20đ) | Hoàn thành | Fluent API cho `members`, `clubs`, `events`, `registrations`; unique index `StudentId`, `Email`, `(MemberId, EventId)`; `Capacity` mặc định `100`; cascade FK; `SeedAsync` idempotent (3 clubs, 2 events, 3 members); migration `Init`; tự động migrate ở Development |
| **2. Repository & Unit of Work** (15đ) | Hoàn thành | `EfUnitOfWork`, `EfClubRepository`, `EfEventRepository`, `EfRegistrationRepository`; `async/await` và `CancellationToken` toàn chuỗi |
| **3. CRUD, DTO, Validation & Phân trang** (25đ) | Hoàn thành | `IQueryable` (`filter → order → skip/take`), `ClubService`, `EventService`, `GetEventsQueryHandler`, DataAnnotations + `[FutureDate]` trong `Requests.cs` |
| **4. Registration API & Unit Tests** (15đ) | Hoàn thành | Kiểm tra đúng thứ tự `404` (event) → `404` (member) → `409` (trùng) → `400` (đầy); hủy đăng ký đổi sang `Cancelled`; 6 test Moq |
| **5. Dapper cho báo cáo** (10đ) | Hoàn thành | `DapperEventReportQuery` (`JOIN clubs`, `LEFT JOIN registrations`, `GROUP BY`, `HAVING COUNT(...) >= @minRegistered`) tham số hóa chống SQL injection |
| **6. ProblemDetails & Serilog** (15đ) | Hoàn thành | `GlobalExceptionHandler` chuẩn RFC 9457 (`application/problem+json`, `traceId`, ẩn lỗi 500 ngoài Development); cấu hình Serilog và message template có cấu trúc |

---

## 2. Hướng dẫn chạy và kiểm thử

```bash
# Khởi động PostgreSQL 16 (đặt DB_PORT=5433 nếu cổng 5432 đã bị chiếm)
docker compose -f starter/docker-compose.yml up -d

# Build và chạy toàn bộ 22 test (Moq + SQLite in-memory, không cần PostgreSQL thật)
dotnet build starter/EduHub.sln
dotnet test starter/EduHub.sln

# Chạy API (tự động chạy migration Init và seed dữ liệu mẫu ở Development)
dotnet run --project starter/EduHub.API --urls http://localhost:5000
# Swagger UI: http://localhost:5000/swagger
```

---

## 3. Danh sách Endpoint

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

---

## 4. Ghi chú thiết kế

1. **Vì sao dự án có `IEventRepository` nhưng không tạo `IMemberRepository` hay generic `IRepository<T>`?**
   - `Event`, `Club`, `Registration` là các aggregate có luật nghiệp vụ và truy vấn đặc thù (lọc, phân trang, đếm đăng ký còn hiệu lực, join kèm thông tin thành viên), cần trừu tượng hóa để tầng Application dễ kiểm thử bằng Moq và không phụ thuộc EF Core.
   - `Member` trong phạm vi Chương 4 chỉ cần kiểm tra tồn tại khi đăng ký sự kiện (đã có `MemberExistsAsync` trong `IRegistrationRepository`), nên tạo thêm `IMemberRepository` sẽ dư thừa.
   - Generic `IRepository<T>` chỉ bọc lại `DbSet<T>` mà không thêm giá trị nghiệp vụ nào, lại khó biểu diễn các truy vấn chuyên biệt của từng aggregate.

2. **`IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work? Nêu một lý do giữ và một lý do bỏ.**
   - **Lý do giữ**: Giúp tầng Application giữ được ranh giới Clean Architecture (chỉ phụ thuộc abstraction ở Domain, không cần tham chiếu EF Core), dễ mock `SaveChangesAsync` trong unit test và đảm bảo handler gom nhiều thay đổi để lưu đúng một lần trong cùng transaction.
   - **Lý do bỏ**: Với dự án nhỏ hoặc nhóm chấp nhận coupling nhẹ với EF Core, `DbContext` vốn đã cài đặt sẵn mẫu Unit of Work nên thêm lớp bọc `EfUnitOfWork` tạo thêm mã lặp (indirection) không thật sự cần thiết.
