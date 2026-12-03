# Auth API — QLKTX

Base URL: `http://localhost:5024` (local) hoặc `http://localhost:5000` (Docker).
Prefix: `/api/auth`. Swagger: `/swagger` (chỉ bật ở Development).

## Quy ước response

API cấu hình `PropertyNamingPolicy = null` nên JSON trả về dùng **PascalCase**.

```json
{
  "IsSuccess": true,
  "Error": null,
  "ErrorCode": null,
  "Value": { }
}
```

Lỗi nghiệp vụ trả HTTP 400 (404 với `/me` khi không tìm thấy user) và `ErrorCode`:

| ErrorCode | Ý nghĩa |
|---|---|
| `INVALID_CREDENTIALS` | Sai tên đăng nhập/mật khẩu |
| `ACCOUNT_LOCKED` | Tài khoản bị khóa (`IsActive = false`) |
| `INVALID_REFRESH_TOKEN` | Refresh token sai/hết hạn/đã thu hồi |
| `EMAIL_EXISTS` | Email đã được đăng ký |
| `ROLE_NOT_FOUND` | Thiếu role `SinhVien` trong DB |
| `INVALID_RESET_TOKEN` | Token reset sai/hết hạn |
| `INVALID_CURRENT_PASSWORD` | Mật khẩu hiện tại không đúng |
| `USER_NOT_FOUND` | User không tồn tại |

## JWT

- Thuật toán: HS256 (`Jwt:SigningKey`), Access Token 15 phút, Refresh Token 7 ngày (rotating).
- Claims: `sub` (userId), `email`, `unique_name` (userName), `fullName`, `role`, `studentCode`, `permission[]`, `jti`, `exp`.
- API bật `MapInboundClaims = false`; `JwtBearer` dùng `NameClaimType = unique_name`, `RoleClaimType = role` → policy `RequireRole("Admin" | "BQL_KTX" | "SinhVien")` đọc claim `role`.
- Refresh token lưu dạng BCrypt hash trong bảng `UserTokens`; mỗi lần refresh sẽ thu hồi token cũ.

## Endpoints

### POST /api/auth/login — công khai

```json
{ "userName": "admin", "password": "Admin@123", "rememberMe": false }
```

`userName` nhận cả username hoặc email. Trả `Value.AccessToken`, `Value.RefreshToken`, `Value.User`.

### POST /api/auth/refresh — công khai

```json
{ "refreshToken": "<token>" }
```

Trả cặp token mới; token cũ không dùng lại được.

### POST /api/auth/register — công khai

```json
{
  "email": "sv01@student.edu.vn",
  "password": "Student@123",
  "fullName": "Nguyễn Văn A",
  "phoneNumber": "0900000000",
  "studentCode": "SV001",
  "department": "CNTT",
  "className": "CNTT01"
}
```

Tạo user role `SinhVien`, `userName = email`. Mật khẩu tối thiểu 6 ký tự.

### POST /api/auth/forgot-password — công khai

```json
{ "email": "sv01@student.edu.vn" }
```

Luôn trả thành công (không tiết lộ email tồn tại). Token reset hết hạn sau 1 giờ.
**Chưa gửi email** — cần cấu hình SMTP (TODO trong `AuthService.ForgotPasswordAsync`).

### POST /api/auth/reset-password — công khai

```json
{ "token": "<reset token>", "newPassword": "NewPass@123" }
```

### POST /api/auth/change-password — Bearer

```json
{ "currentPassword": "Admin@123", "newPassword": "NewAdmin@456" }
```

Thu hồi toàn bộ refresh token của user.

### POST /api/auth/logout — Bearer

```json
{ "refreshToken": "<token>" }
```

Thu hồi refresh token được gửi lên.

### GET /api/auth/me — Bearer

Trả profile hiện tại (`Id`, `UserName`, `Email`, `FullName`, `RoleName`, ...), đọc từ DB.

Kiểm thử nhanh:

```bash
TOKEN=$(curl -s -X POST http://localhost:5024/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"userName":"admin","password":"Admin@123"}' | node -e "let s='';process.stdin.on('data',d=>s+=d).on('end',()=>console.log(JSON.parse(s).Value.AccessToken))")

curl -s http://localhost:5024/api/auth/me -H "Authorization: Bearer $TOKEN"
```

## Cấu hình

| Key | Mô tả |
|---|---|
| `Jwt:Issuer` / `Jwt:Audience` | Chuẩn token |
| `Jwt:SigningKey` | Khoá HS256, tối thiểu 32 ký tự (env `Jwt__SigningKey`) |
| `Jwt:AccessTokenExpiryMinutes` | Mặc định 15 |
| `Jwt:RefreshTokenExpiryDays` | Mặc định 7 |
| `Seed:AdminUserName` / `Seed:AdminEmail` | Tài khoản admin tạo lần đầu (mặc định `admin` / `admin@qlktx.local`) |
| `Seed:AdminPassword` | Nếu đặt, hệ thống seed admin khi chưa tồn tại. Development mặc định `Admin@123`; Production phải set env `Seed__AdminPassword` |

## Chưa triển khai

- Rate limiting cho endpoint auth (5 req/phút theo checklist bảo mật)
- Gửi email reset mật khẩu
- Email confirmation (`IsEmailConfirmed` hiện chỉ seed admin = true)
- Thuật toán hash: đang dùng BCrypt (checklist ghi Argon2id)
