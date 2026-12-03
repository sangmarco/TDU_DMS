# QLKTX - Hệ thống Quản lý Ký túc xá

Hệ thống quản lý ký túc xá được xây dựng theo kiến trúc **Modular Monolith** với .NET 8, PostgreSQL, React (Student Portal) và ASP.NET Core MVC (Admin Portal).

## 🏗️ Kiến trúc

```
┌─────────────────────────────────────────────────────────────┐
│  Single VM (Docker)                                         │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌────────────────┐  │
│  │  Admin   │ │ Student  │ │ SignalR  │ │ Background Jobs│  │
│  │   MVC    │ │   SPA    │ │   Hub    │ │    (Hangfire)  │  │
│  └────┬─────┘ └────┬─────┘ └────┬─────┘ └───────┬────────┘  │
│       └────────────┼────────────┼───────────────┘            │
│                    ▼                                        │
│         ┌─────────────────────┐                             │
│         │   9 Modules         │                             │
│         │ (Auth, Room, Reg,   │                             │
│         │  Contract, Billing, │                             │
│         │  Maintenance,       │                             │
│         │  Notification,      │                             │
│         │  Reporting, System) │                             │
│         └──────────┬──────────┘                             │
│                    ▼                                        │
│         ┌─────────────────────┐                             │
│         │   PostgreSQL 16     │                             │
│         └─────────────────────┘                             │
└─────────────────────────────────────────────────────────────┘
```

## 📦 Các Module

| Module | Chức năng |
|--------|-----------|
| **Auth** | JWT Authentication, Refresh Token, RBAC, Password Reset |
| **Room** | Quản lý Khu, Loại phòng, Phòng, Thiết bị, Trạng thái phòng |
| **Registration** | Kỳ đăng ký, Đăng ký ở, Phê duyệt, Phân phòng |
| **Contract** | Tạo/Ký/Gia hạn/Chấm dứt hợp đồng, Quản lý tiền đặt cọc |
| **Billing** | Hóa đơn định kỳ, thanh toán sandbox (VNPAY/MoMo mới ở mức cấu hình), biên lai |
| **Maintenance** | Yêu cầu bảo trì, Phân công, Theo dõi, Đánh giá |
| **Notification** | Real-time SignalR, Email fallback, Quản lý thông báo |
| **Reporting** | Doanh thu, Tỷ lấp đầy, Công nợ, Xuất Excel/PDF |
| **System** | Audit log, Health check (project scaffold, chưa có UI cấu hình) |

## 🚀 Quick Start

### Yêu cầu
- .NET 8 SDK
- PostgreSQL 16
- Docker & Docker Compose (khuyến nghị)

### Chạy với Docker Compose

```bash
cd docker
cp .env.example .env
# Chỉnh sửa .env với cấu hình của bạn
docker-compose up -d
```

Truy cập:
- Admin: http://localhost:3000
- API: http://localhost:5000/swagger
- Hangfire: http://localhost:5000/hangfire

### Chạy Local Development

```bash
# 1. Khởi động PostgreSQL
docker run -d --name qlktx-db \
  -e POSTGRES_DB=qlktx \
  -e POSTGRES_USER=qlktx \
  -e POSTGRES_PASSWORD=qlktx123 \
  -p 5432:5432 \
  postgres:16

# 2. Apply migration (API/Admin tự chạy MigrateAsync khi khởi động,
#    hoặc chạy thủ công)
cd src/QLKTX.Api/QLKTX.Api
DOTNET_ROLL_FORWARD=LatestMajor dotnet ef database update \
  --project ../../QLKTX.Infrastructure/QLKTX.Infrastructure

# 3. Chạy API (http://localhost:5024, Swagger: /swagger)
cd src/QLKTX.Api/QLKTX.Api
dotnet run

# 4. Chạy Admin (terminal khác, http://localhost:5140)
cd src/QLKTX.Admin/QLKTX.Admin
dotnet run
```

Tài khoản Admin mặc định ở môi trường Development (seed từ `appsettings.Development.json`,
chỉ tạo khi chưa tồn tại): `admin` / `Admin@123`.
Ở Production, đặt biến môi trường `Seed__AdminPassword` để tạo admin lần đầu (không có giá trị mặc định).

## 📁 Cấu trúc Project

```
QLKTX.slnx
├── src/
│   ├── QLKTX.Api/                 # ASP.NET Core Web API (Entry point)
│   ├── QLKTX.Admin/               # Admin MVC (Razor)
│   ├── QLKTX.Core/                # Domain Layer (Entities, Interfaces, Events)
│   ├── QLKTX.Infrastructure/      # Data Access (EF Core, Repositories)
│   ├── QLKTX.Application/         # Application Layer (Services, DTOs, Validators)
│   ├── QLKTX.Modules.Auth/        # Auth Module
│   ├── QLKTX.Modules.Room/        # Room Module
│   ├── QLKTX.Modules.Registration/# Registration Module
│   ├── QLKTX.Modules.Contract/    # Contract Module
│   ├── QLKTX.Modules.Billing/     # Billing Module
│   ├── QLKTX.Modules.Maintenance/ # Maintenance Module
│   ├── QLKTX.Modules.Notification/# Notification Module
│   ├── QLKTX.Modules.Reporting/   # Reporting Module
│   └── QLKTX.Modules.System/      # System Module
├── tests/
├── docker/
│   ├── Dockerfile.api
│   ├── Dockerfile.admin
│   ├── docker-compose.yml
│   └── nginx.conf
└── docs/
    └── design/qlktx-dormitory-management/
        ├── design.json
        └── DESIGN.md
```

## 🔧 Cấu hình

### Biến môi trường quan trọng (.env)

```env
# Database
DB_PASSWORD=your_secure_password

# JWT
JWT_SIGNING_KEY=your-super-secret-signing-key-at-least-32-characters-long

# VNPAY
VNPAY_TMN_CODE=your_tmn_code
VNPAY_HASH_SECRET=your_hash_secret

# MoMo
MOMO_PARTNER_CODE=your_partner_code
MOMO_ACCESS_KEY=your_access_key
MOMO_SECRET_KEY=your_secret_key

# URLs
ADMIN_URL=https://admin.yourdomain.com
STUDENT_URL=https://student.yourdomain.com

# Rate limiting (request/phút)
RATE_LIMIT_GLOBAL=100
RATE_LIMIT_AUTH=5
```

### appsettings.json (Development)

Xem `src/QLKTX.Api/QLKTX.Api/appsettings.Development.json` và `src/QLKTX.Admin/QLKTX.Admin/appsettings.Development.json`

## 🧪 Testing

```bash
# Chạy tất cả tests
dotnet test QLKTX.slnx --configuration Release

# Chạy với coverage
dotnet test QLKTX.slnx --collect:"XPlat Code Coverage"

# Chỉ unit tests
dotnet test tests/QLKTX.UnitTests/QLKTX.UnitTests.csproj
```

Nếu máy chỉ cài runtime .NET mới hơn (vd .NET 10), đặt `DOTNET_ROLL_FORWARD=LatestMajor` khi chạy test/EF tool.

Unit tests hiện có: **105 test** trong `tests/QLKTX.UnitTests` (Auth, Room/Registration/Contract, Billing, Maintenance, Reporting, Audit log — dùng EF InMemory).

### Load test

```bash
# Python stdlib (đăng nhập 1 lần rồi bắn mix health/dashboard/rooms/areas)
QLKTX_LOAD_USER=admin QLKTX_LOAD_PASS=*** \
  python loadtests/loadtest_api.py --duration 20 --workers 10

# hoặc k6 (cần cài k6)
k6 run -e BASE_URL=http://localhost:5024 -e K6_TOKEN=<jwt> loadtests/k6-api.js
```

Khi đo tải, nâng `RateLimiting__GlobalPermitLimit` (mặc định 100/phút sẽ trả `429`).

## 📚 API Documentation

Swagger UI: http://localhost:5024/swagger (local) hoặc http://localhost:5000/swagger (Docker)

### Endpoints chính

| Module | Endpoints |
|--------|-----------|
| Auth | `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/register` |
| Room | `GET/POST/PUT/DELETE /api/rooms`, `GET /api/areas`, `GET /api/room-types` |
| Registration | `POST /api/registrations`, `PUT /api/registrations/{id}/review` |
| Contract | `POST /api/contracts`, `PUT /api/contracts/{id}/sign` |
| Billing | `GET /api/invoices`, `POST /api/invoices/{id}/pay` |
| Maintenance | `POST /api/maintenance`, `PUT /api/maintenance/{id}/assign` |

## 🔐 Authentication & Authorization

- **JWT (HS256)** với Access Token 15 phút, Refresh Token 7 ngày (rotating, thu hồi được)
- **RBAC**: Admin, BQL_KTX, SinhVien
- **Policy-based**: Resource-based authorization cho sinh viên
- **Cookie + JWT** cho Admin MVC, **JWT** cho Student SPA
- **Rate limiting**: login/refresh/register/forgot/reset 5 req/phút/IP, toàn API 100 req/phút/IP (trả `429`)
- **Security headers**: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, HSTS ở Production
- **Audit log**: mọi mutation ghi `AuditLogs` (action, entity, user, IP, UA, old/new values; không lưu mật khẩu/token)

## 📊 Monitoring & Observability

- **Logging**: Serilog (Console + File, rolling theo ngày)
- **Health Checks**: `/health`, `/health/ready` (kiểm tra database), `/health/live`
- **Audit log**: bảng `AuditLogs` cho mọi mutation
- **Hangfire Dashboard**: `/hangfire` (chỉ Admin/BQL)
- (OpenTelemetry/Sentry/Seq: cấu hình sẵn vị trí trong `.env.example`, chưa bật trong code)

## 🚢 Deployment

### Production (Single VM)

```bash
# Trên server
git clone <repo>
cd docker
cp .env.example .env
# Edit .env (DB_PASSWORD, JWT_SIGNING_KEY, SEED_ADMIN_PASSWORD, RATE_LIMIT_*)

# nginx cần TLS cert; tạo self-signed cho môi trường test:
mkdir -p certs
openssl req -x509 -nodes -days 365 \
  -subj "/CN=localhost" \
  -keyout certs/server.key -out certs/server.crt

docker compose up -d --build
```

Truy cập: Admin `http://localhost:3000`, API `http://localhost:5000/health`, Nginx `https://localhost` (self-signed cần `-k`).
Compose chạy `ASPNETCORE_ENVIRONMENT=Production` nên Swagger tắt; API/Admin container có HEALTHCHECK dùng `/health/ready`.

### Backup Database

```bash
# Tự động hàng ngày lúc 3:00 AM qua Hangfire
# Hoặc thủ công:
docker exec qlktx-postgres pg_dump -U qlktx qlktx | gzip > backup_$(date +%F).sql.gz
```

## 📝 Development Guidelines

### Git Workflow
```
main (protected)
  ↑
  ├── develop
  │     ├── feature/auth-module
  │     ├── feature/room-module
  │     └── ...
  ├── release/v1.0.0
  └── hotfix/...
```

### Commit Convention (Conventional Commits)
```
feat(auth): add JWT token generation
fix(room): correct occupancy calculation
docs: update API documentation
refactor(billing): extract invoice generation service
test(auth): add unit tests for token refresh
chore: update dependencies
```

### Coding Standards
- **C#**: Nullable enabled, Implicit usings, .editorconfig
- **Architecture**: Clean Architecture, Domain-Driven Design
- **Patterns**: Repository, Unit of Work, MediatR, Mapster, FluentValidation

## 📄 License

MIT License - xem file [LICENSE](LICENSE) để biết thêm chi tiết.

## 🤝 Contributing

1. Fork repository
2. Tạo feature branch (`git checkout -b feature/amazing-feature`)
3. Commit changes (`git commit -m 'feat: add amazing feature'`)
4. Push to branch (`git push origin feature/amazing-feature`)
5. Tạo Pull Request

## 📞 Support

- Email: support@qlktx.edu.vn
- Issues: GitHub Issues