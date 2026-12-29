# Bài tập Ch05 — Authentication và Security: JWT + QR Check-in

Đề bài đầy đủ: `../de-bai.html`. Rubric: `../rubric.html`. Đánh giá HĐ1.3 (Bài tập chương), CLO2, CLO4, CLO5, CLO7.

Đã hoàn thành đầy đủ **TODO 1.1 – 6.9** (6/6 nhiệm vụ) và bổ sung kiểm thử đơn vị cho `JwtTokenService`, `CheckInService`, `LogoutAsync` và payload QR không hợp lệ.

## Cách chạy và kiểm thử

```bash
docker compose up -d postgres            # PostgreSQL 16, DB "eduhub", mật khẩu mặc định "secret"
dotnet build EduHub.sln                  # 0 lỗi, 0 cảnh báo
dotnet test EduHub.sln                   # 22 test passed, 0 failed
dotnet user-secrets set "JwtSettings:Secret" "chuoi-ngau-nhien-it-nhat-32-ky-tu-abcdef" --project EduHub.API
dotnet run --project EduHub.API          # mở /swagger
```

Có thể thay user-secrets bằng biến môi trường `JwtSettings__Secret` (xem `.env.example`). **Không commit secret thật.**

## Tóm tắt các nhiệm vụ đã hoàn thành

| Nhiệm vụ | TODO | Nội dung chính |
|---|---|---|
| 1. Argon2id | 1.1 – 1.8 | `Argon2PasswordHasher` (64 MB, 4 vòng lặp, 2 luồng, salt 16 byte, `FixedTimeEquals`), đăng ký `IPasswordHasher` và `IPasswordHasher<AppUser>` (`IdentityArgon2Hasher`) sau `AddIdentityCore` |
| 2. JWT access + refresh | 2.1 – 2.14 | `JwtTokenService` (secret ≥ 32 byte, HMAC-SHA256, `sub`/`email`/`role`/`permission`/`jti`), `LoginCommandHandler`, `RefreshCommandHandler` (rotation + phát hiện dùng lại token cũ → thu hồi cả phiên), `AuthController`, `JwtBearer` (`MapInboundClaims = false`, `ClockSkew = Zero`) |
| 3. Identity, role, claim, Policy | 3.1 – 3.11 | `AccountRepository.CreateMemberAsync`, policy `AdminOnly` và `CanIssueQr`, `[Authorize]` trên `ClubsController` và `EventsController`, `AddIdentityCore` + `AddAuthorization` |
| 4. QR check-in | 4.1 – 4.11 | `QrTokenService` (`base64url(json).base64url(HMAC-SHA256)`, kiểm tra chữ ký trước hạn 15 phút), `CheckInService` (5 bước kiểm tra: tồn tại sự kiện → QR → đăng ký → trùng → lưu) |
| 5. CORS, HTTPS, secret | 5.1 – 5.3 | CORS `EduHubWeb` giới hạn origin theo cấu hình (đặt trước `UseAuthentication`), `UseHsts` + `UseHttpsRedirection` ngoài Development |
| 6. Kiểm thử | 6.1 – 6.9 + bổ sung | Hoàn thành đủ 9 test TODO cùng các test bổ sung cho `JwtTokenService`, `CheckInService`, `LogoutAsync`, và payload QR sai định dạng (22 test) |

## Danh sách Endpoint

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
| `POST` | `/api/events/{id}/checkin` | Đăng nhập (`200`, `400` QR sai/hết hạn/sai sự kiện, `403` chưa đăng ký, `409` trùng) |
