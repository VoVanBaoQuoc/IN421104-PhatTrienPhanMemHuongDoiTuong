# Ch03 — Clean Architecture + REST API: EduHub Skeleton

Bài tập Ch03 (HĐ1.3) đã hoàn thành đầy đủ **TODO 1–8**, **test thứ 5**, và **phần bonus `MembersController` (+10 điểm)**.

## Cấu trúc

```text
EduHub.Domain/          Entity (Club, Member) + interface repository (không phụ thuộc lớp nào)
EduHub.Application/     Handler của từng use case cho Clubs và Members (phụ thuộc Domain)
EduHub.Infrastructure/  InMemoryClubRepository, InMemoryMemberRepository (static + lock)
EduHub.API/             ClubsController, MembersController, Swagger UI, DI trong Program.cs
EduHub.Tests/           Unit test lớp Application với xUnit và Moq (13 test)
```

## Tóm tắt phần đã hoàn thành

| TODO | Tệp | Nội dung |
|---|---|---|
| 1a–1e | `EduHub.Infrastructure/Repositories/InMemoryClubRepository.cs` | Đủ 5 phương thức CRUD với `static` + `lock` |
| — | `EduHub.Infrastructure/Repositories/InMemoryMemberRepository.cs` | Bổ sung `lock` an toàn đa luồng |
| 2–5 | `EduHub.Application/Clubs/*.cs` | 4 handler (`GetClubs`, `GetClubById`, `CreateClub`, `DeleteClub`) kèm kiểm tra tên rỗng và tối đa 50 ký tự |
| Bonus | `EduHub.Application/Members/*.cs` | 4 handler cho `Member` (kiểm tra đầu vào, chuẩn hoá email, chặn trùng email) |
| 6–7 | `EduHub.API/Program.cs` | Đăng ký DI `AddScoped` cho 2 repository + 8 handler, cấu hình `SwaggerDoc("v1", Title = "EduHub API")` |
| 8a–8i | `EduHub.API/Controllers/ClubsController.cs` | 4 endpoint REST `/api/clubs` đúng status code (`200`, `201`, `204`, `400`, `404`) |
| Bonus | `EduHub.API/Controllers/MembersController.cs` | 4 endpoint REST `/api/members` (`200`, `201`, `204`, `400`, `404`, `409`) |
| Test | `EduHub.Tests/` | Giữ nguyên 4 test gốc, bổ sung test cho `GetClubById`, `DeleteClub` và các handler của `Member` (13/13 pass) |

## Danh sách Endpoint

| Method | Route | Mã trạng thái |
|---|---|---|
| `GET` | `/api/clubs` | `200 OK` |
| `GET` | `/api/clubs/{id}` | `200 OK` / `404 Not Found` |
| `POST` | `/api/clubs` | `201 Created` (+ `Location`) / `400 Bad Request` |
| `DELETE` | `/api/clubs/{id}` | `204 No Content` / `404 Not Found` |
| `GET` | `/api/members` | `200 OK` |
| `GET` | `/api/members/{id}` | `200 OK` / `404 Not Found` |
| `POST` | `/api/members` | `201 Created` / `400 Bad Request` / `409 Conflict` |
| `DELETE` | `/api/members/{id}` | `204 No Content` / `404 Not Found` |

## Chạy và kiểm thử

```bash
dotnet build EduHub.sln            # 0 lỗi, 0 cảnh báo
dotnet test EduHub.sln             # 13 passed, 0 failed
dotnet run --project EduHub.API    # Swagger: http://localhost:5000/swagger
```
