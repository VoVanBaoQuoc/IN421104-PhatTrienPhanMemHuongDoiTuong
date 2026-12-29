# EduHub Chương 6: Testing, Docker và CI/CD (Production-Ready)

![CI](https://github.com/VoVanBaoQuoc/IN421104-PhatTrienPhanMemHuongDoiTuong/actions/workflows/ci.yml/badge.svg)

- **Học phần**: IN4211 — Phát triển phần mềm hướng đối tượng
- **Giảng viên**: ThS. Nguyễn Tuấn Kiệt
- **Sinh viên**: Võ Văn Bảo Quốc — **MSSV**: `0024419350`
- **Lớp**: `DHCNTT24E-IT`

---

## 1. Tóm tắt kết quả thực hiện (Nhiệm vụ 1 – 5)

| Nhiệm vụ | Trạng thái | Chi tiết thực hiện |
|---|---|---|
| **1. Unit test** (25đ) | Hoàn thành | `CreateClubCommandTests`, `CreateEventCommandTests`, `CheckInTests`, `RegisterForEventTests` (xUnit + Moq + FluentAssertions, test hành vi và kiểm tra `Verify`) |
| **2. Integration test** (15đ) | Hoàn thành | `ClubsApiTests` với `WebApplicationFactory<Program>`: `GET /api/clubs` (200/401), `POST /api/clubs` (201/403/400), `GET /api/clubs/{id}` (404), `GET /healthz` (200) |
| **3. Dockerfile** (15đ) | Hoàn thành | `starter/EduHub.API/Dockerfile` multi-stage (`sdk:10.0-alpine` để restore/publish, `aspnet:10.0-alpine` để runtime) |
| **4. Docker Compose** (15đ) | Hoàn thành | `starter/docker-compose.yml` đọc biến môi trường từ `.env` (`${DB_PASSWORD}`, `env_file: .env`), thêm `healthcheck` cho `api` (`/healthz`) và `postgres` (`pg_isready`), `depends_on` với `condition: service_healthy` |
| **5. GitHub Actions** (20đ) | Hoàn thành | `.github/workflows/ci.yml` và `starter/.github/workflows/ci.yml`: `build-test` (restore, build, test + coverage artifact) → `push-image` lên `ghcr.io` (chỉ khi push vào `main`, lowercase `REPO_OWNER`) |

- **Kết quả kiểm thử:** `44/44` test đạt (`0` lỗi, `0` bỏ qua)
- **Độ phủ mã nguồn (coverage):** line coverage **`78.30%`** (`433/553`), branch coverage **`53.33%`** (vượt yêu cầu ≥ 50%)

---

## 2. Hướng dẫn chạy và kiểm thử

```bash
# Biên dịch và chạy test kèm đo coverage
dotnet build starter/EduHub.sln -c Release
dotnet test starter/EduHub.sln --no-build -c Release --collect:"XPlat Code Coverage" --results-directory ./coverage

# Chạy toàn bộ hệ thống bằng Docker Compose
cp starter/.env.example starter/.env
docker compose -f starter/docker-compose.yml up -d --build
curl http://localhost:8080/healthz
# Swagger: http://localhost:8080/swagger
```

Không commit file `.env` hoặc secret thật.
