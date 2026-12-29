# Ch06 — Testing, Docker và CI/CD (EduHub Production-Ready)

![CI](https://github.com/VoVanBaoQuoc/IN421104-PhatTrienPhanMemHuongDoiTuong/actions/workflows/ci.yml/badge.svg)

Bài làm Chương 6 — **Testing, Docker và CI/CD: EduHub Production-Ready (HĐ1.3)**.

- **Sinh viên:** Võ Văn Bảo Quốc — MSSV `0024419350`
- **Lớp:** `DHCNTT24E-IT`
- **Học phần:** IN4211 — Phát triển phần mềm hướng đối tượng
- **Kết quả kiểm thử:** `44/44` test đạt (`0` lỗi, `0` bỏ qua) — độ phủ dòng `78.30%` (`433/553`), độ phủ nhánh `53.33%`

## Danh sách nhiệm vụ đã hoàn thành

### Nhiệm vụ 1 — Unit test (`EduHub.Tests`, coverage từ 50%)

- [x] `Clubs/CreateClubCommandTests.cs` (`CreateClub_WithValidName_SavesAndReturnsClub`, `CreateClub_WhenNameEmpty_ThrowsValidationException` với `[Theory]`)
- [x] `Events/CreateEventCommandTests.cs` (`CreateEvent_WithValidData_ReturnsEvent`, `CreateEvent_WithNegativeCapacity_ThrowsException`, `CreateEvent_WhenClubNotFound_ThrowsKeyNotFound`)
- [x] `Events/CheckInTests.cs` (`Verify_FirstTime_SetsIsVerifiedTrue`, `Verify_SecondTime_ThrowsInvalidOperation`, `CreateEvent_WhenNameEmpty_ThrowsArgumentException`)
- [x] `Registrations/RegisterForEventTests.cs` (`Register_WhenEventNotFull_CreatesRegistration`, `Register_WhenEventFull_ThrowsException`, `Register_Duplicate_ThrowsException`, `Register_WhenEventNotFound_ThrowsKeyNotFound`)

### Nhiệm vụ 2 — Integration test

- [x] `Integration/ClubsApiTests.cs`: `GET /api/clubs` (200 có token, 401 thiếu token), `POST /api/clubs` (201 Admin hợp lệ, 403 Member, 400 tên rỗng), `GET /api/clubs/{id}` không tồn tại (404), `GET /healthz` (200 công khai)

### Nhiệm vụ 3 — Dockerfile

- [x] `EduHub.API/Dockerfile`: multi-stage (`sdk:10.0-alpine` để restore/publish, `aspnet:10.0-alpine` để runtime)

### Nhiệm vụ 4 — Docker Compose

- [x] `docker-compose.yml`: đọc biến môi trường từ `.env` (`${DB_PASSWORD}`, `env_file: .env`), thêm `healthcheck` cho `api` (`/healthz`) và `postgres` (`pg_isready`), cấu hình `depends_on` với `condition: service_healthy`

### Nhiệm vụ 5 — GitHub Actions

- [x] `.github/workflows/ci.yml`: thêm job `push-image` (`needs: build-test`, chỉ chạy khi push lên `main`, `permissions: contents: read, packages: write`, chuẩn hóa lowercase `REPO_OWNER` cho tag `ghcr.io`)
- [x] Thêm huy hiệu CI vào đầu README

## Lệnh thường dùng

```bash
# Test + coverage
dotnet test EduHub.sln --collect:"XPlat Code Coverage" --results-directory ./coverage

# Báo cáo HTML (cần cài reportgenerator)
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"./coverage/**/coverage.cobertura.xml" -targetdir:"./coverage/html" -reporttypes:Html

# Docker
docker build -f EduHub.API/Dockerfile -t eduhub-api .
# .env.example có DB_PASSWORD và JwtSettings__Secret (khoá JWT >= 32 ký tự)
cp .env.example .env
docker compose up -d --build
curl http://localhost:8080/healthz
```

## Nộp bài

Làm trên nhánh riêng, commit theo Conventional Commits, mở Pull Request về `main` với mô tả what, why, how to test.
