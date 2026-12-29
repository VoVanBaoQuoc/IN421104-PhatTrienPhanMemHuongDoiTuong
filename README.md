# EduHub Chương 5: Argon2id, JWT, Identity/Policy, OWASP & QR Check-in

- **Học phần**: IN4211 — Phát triển phần mềm hướng đối tượng
- **Giảng viên**: ThS. Nguyễn Tuấn Kiệt
- **Sinh viên**: Võ Văn Bảo Quốc — **MSSV**: `0024419350`
- **Lớp**: `DHCNTT24E-IT`

---

## 1. Tóm tắt kết quả thực hiện (TODO 1.1 – 6.9)

| Nhiệm vụ | Trạng thái | Chi tiết thực hiện |
|---|---|---|
| **1. Argon2id** (15đ) | Hoàn thành | `Argon2PasswordHasher` (64 MB, 4 vòng lặp, 2 luồng, salt 16 byte, `FixedTimeEquals`), đăng ký `IPasswordHasher` và `IdentityArgon2Hasher` sau `AddIdentityCore` |
| **2. JWT access + refresh** (25đ) | Hoàn thành | `JwtTokenService` (secret ≥ 32 byte, HS256, `sub`/`email`/`role`/`permission`/`jti`), `LoginCommandHandler`, `RefreshCommandHandler` (xoay vòng + phát hiện dùng lại token cũ → thu hồi cả phiên), `AuthController`, `JwtBearer` (`MapInboundClaims = false`, `ClockSkew = Zero`) |
| **3. Identity, role, claim & Policy** (20đ) | Hoàn thành | `AccountRepository.CreateMemberAsync`, policy `AdminOnly` và `CanIssueQr`, `[Authorize]` trên `ClubsController`/`EventsController`, `AddIdentityCore` + `AddAuthorization` |
| **4. QR check-in** (20đ) | Hoàn thành | `QrTokenService` (`base64url(json).base64url(HMAC-SHA256)`, kiểm tra chữ ký trước hạn 15 phút), `CheckInService` (5 bước kiểm tra theo đúng thứ tự) |
| **5. CORS, HTTPS & quản lý secret** (10đ) | Hoàn thành | CORS `EduHubWeb` giới hạn origin theo cấu hình (trước `UseAuthentication`), `UseHsts` + `UseHttpsRedirection` ngoài Development, không commit secret thật |
| **6. Kiểm thử** (10đ) | Hoàn thành | Đủ 9 test TODO + các test bổ sung (`JwtTokenService`, `CheckInService`, `LogoutAsync`, payload QR sai định dạng) — **22/22 pass** |

---

## 2. Hướng dẫn chạy và kiểm thử

```bash
docker compose -f starter/docker-compose.yml up -d postgres
dotnet user-secrets set "JwtSettings:Secret" "chuoi-ngau-nhien-it-nhat-32-ky-tu-abcdef" --project starter/EduHub.API
dotnet build starter/EduHub.sln
dotnet test starter/EduHub.sln
dotnet run --project starter/EduHub.API   # Swagger: /swagger
```

Có thể thay user-secrets bằng biến môi trường `JwtSettings__Secret` (xem `starter/.env.example`). Không commit secret thật.

---

## 3. Danh sách Endpoint

| Method | URL | Quyền |
|---|---|---|
| `POST` | `/api/auth/register` | Công khai (Identity kiểm tra mật khẩu mạnh & trùng email) |
| `POST` | `/api/auth/login` | Công khai → `{ accessToken, refreshToken, expiresIn, tokenType }` |
| `POST` | `/api/auth/refresh` | Công khai (cần refresh token) → cặp token mới, thu hồi token cũ |
| `POST` | `/api/auth/logout` | Thu hồi refresh token (`204`) |
| `GET` | `/api/auth/me` | Đăng nhập (`401` nếu thiếu/sai token) |
| `GET` | `/api/clubs`, `/api/events` | Đăng nhập (`401`) |
| `POST`/`DELETE` | `/api/clubs`, `DELETE /api/events/{id}` | Policy `AdminOnly` (`403` với `Member`) |
| `POST` | `/api/events/{id}/register` | Đăng nhập |
| `POST` | `/api/events/{id}/generate-qr` | Policy `CanIssueQr` (`Admin` hoặc claim `permission = qr.issue`) |
| `POST` | `/api/events/{id}/checkin` | Đăng nhập (`200`, `400`, `403`, `409`) |
