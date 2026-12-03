# QLKTX - Hướng dẫn Phát triển

## 📋 Tổng quan dự án

| Thông tin | Chi tiết |
|---|---|
| **Tên dự án** | QLKTX - Hệ thống Quản lý Ký túc xá |
| **Kiến trúc** | Modular Monolith (.NET 8) |
| **Database** | PostgreSQL 16 |
| **Frontend Admin** | ASP.NET Core MVC (Razor) |
| **Frontend Student** | React 18 + TypeScript + Vite |
| **Real-time** | SignalR |
| **Background Jobs** | Hangfire |
| **Authentication** | JWT + Refresh Token (RS256) |
| **Deployment** | Docker Compose (Single VM) |

---

## 🏗️ Cấu trúc Solution

```
QLKTX.sln
├── src/
│   ├── QLKTX.Api/                 # ASP.NET Core Web API (Entry point)
│   ├── QLKTX.Admin/               # Admin MVC (Razor Pages/Controllers)
│   ├── QLKTX.Student/             # Student SPA (React - separate repo/folder)
│   ├── QLKTX.Core/                # Domain Layer (Entities, Value Objects, Domain Events, Interfaces)
│   ├── QLKTX.Infrastructure/      # Data Access (EF Core, Repositories, Migrations)
│   ├── QLKTX.Application/         # Application Layer (Services, DTOs, Validators, MediatR Handlers)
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
│   ├── QLKTX.UnitTests/
│   ├── QLKTX.IntegrationTests/
│   └── QLKTX.ArchitectureTests/
├── docker/
│   ├── Dockerfile.api
│   ├── Dockerfile.admin
│   ├── docker-compose.yml
│   └── docker-compose.override.yml
├── docs/
│   ├── architecture/
│   ├── api/
│   └── deployment/
└── DEVELOPMENT.md (this file)
```

---

## 🚀 Sprint 1: Project Setup + AuthModule + CI/CD

### Mục tiêu
- [x] Tạo .NET 8 Solution với Clean Architecture
- [x] Cấu hình PostgreSQL + EF Core + Migrations - *migration `InitialCreate` đã tạo; `database update` chưa chạy*
- [x] Implement AuthModule (JWT, Refresh Token, RBAC)
- [x] Setup CI/CD (GitHub Actions) - *đã chạy thật sau khi push lên GitHub: run `47061935994` pass toàn bộ (build + unit test, Docker build/push, deploy placeholder)*
- [ ] Dockerize ứng dụng - *Dockerfile OK, image build OK; `docker compose config` hợp lệ; chạy container vẫn bị chặn bởi lỗi ảo hóa Windows (xem mục Final QA)*

### Checklist chi tiết

#### 1.1 Solution & Project Structure
- [x] Tạo `QLKTX.slnx` (15 projects)
- [x] Tạo projects: `Api`, `Admin`, `Core`, `Infrastructure`, `Application`
- [x] Tạo Module projects: `Auth`, `Room`, `Registration`, `Contract`, `Billing`, `Maintenance`, `Notification`, `Reporting`, `System`
- [x] Cấu hình project references đúng dependency direction

#### 1.2 Database & EF Core
- [x] Cấu hình `ApplicationDbContext` với PostgreSQL
- [x] Implement `BaseEntity`, `IAuditable`, `ISoftDelete`, `IHasDomainEvents`
- [x] Tạo Migration `InitialCreate` - *đã tạo, chưa chạy `database update` (máy dev không có PostgreSQL/Docker)*
- [x] Seed data: Roles, RoomTypes, InvoiceTypes (trong OnModelCreating)
- [x] Cấu hình Global Query Filter cho Soft Delete (dynamic expression trees)

#### 1.3 AuthModule
- [x] `User`, `Role`, `UserToken` entities
- [x] `JwtService` - Generate/Validate JWT (RS256), Access 15min, Refresh 7d rotating
- [x] `AuthService` - Rotate & Revoke refresh tokens
- [x] `AuthController` - Login, Refresh, Register, Forgot/Reset/Change Password, Revoke
- [x] Policy-based Authorization: `Admin`, `BQL_KTX`, `SinhVien`, `BQL_Or_Admin`
- [x] Resource-based authorization (Student chỉ xem data của mình) - *via policies + userId claims*

#### 1.4 CI/CD (GitHub Actions)
- [x] Workflow: Build & Test trên PR (`.github/workflows/ci-cd.yml`)
- [ ] Workflow: Deploy staging trên merge main - *cần config secrets + server đích*
- [ ] SonarCloud / Code coverage - *chưa config (CI đã upload coverage artifact lên Codecov nếu có token)*
- [x] Docker image build & push to GHCR - *`docker-build-api`/`docker-build-admin` pass trên runner, image đã push lên ghcr.io*

#### 1.5 Docker
- [x] `Dockerfile.api` - Multi-stage build
- [x] `Dockerfile.admin` - Multi-stage build
- [x] `docker-compose.yml` - App + PostgreSQL + Nginx
- [x] Health checks (/health, /health/ready, /health/live)
- [x] Environment variables management (`.env.example`)

---

## 🏠 Sprint 2: RoomModule + Admin MVC

### Mục tiêu
- [x] CRUD Area, RoomType, Room
- [x] Admin MVC UI cho quản lý phòng
- [x] Occupancy tracking & Room status transitions

### Checklist chi tiết

#### 2.1 RoomModule (Backend)
- [x] Entities: `Area`, `RoomType`, `Room`, `RoomDevice` (đã có sẵn trong `QLKTX.Core/Entities/Room.cs`)
- [x] Repositories & Services — thêm `IRepository.GetPagedAsync(specification, page, pageSize)`; `AreaService`, `RoomTypeService`, `RoomService` trong `QLKTX.Application/Rooms`
- [x] DTOs & Validators (FluentValidation) — `Rooms/DTOs/RoomDtos.cs`, `Rooms/Validators/RoomValidators.cs`; validator chạy trong service
- [x] API Controllers:
  - `GET/POST/PUT/DELETE /api/areas` — `AreasController`
  - `GET/POST/PUT/DELETE /api/room-types` — `RoomTypesController`
  - `GET/POST/PUT/DELETE /api/rooms` — `RoomsController` (filter: areaId, roomTypeId, status, search; phân trang)
  - `PUT /api/rooms/{id}/status` - Chuyển trạng thái (state machine `RoomStatusTransitions`)
  - `GET /api/rooms/occupancy-summary` - Thống kê lấp đầy

#### 2.2 Admin MVC (Razor)
- [x] Layout: Sidebar, Header (đã có từ Sprint 1, bổ sung active state cho Khu nhà/Loại phòng)
- [ ] Breadcrumb (chưa triển khai)
- [x] Area Management: List, Create, Edit, Delete — `RoomController.Area*` + `Views/Room/Area*`
- [x] RoomType Management: List, Create, Edit, Delete — `RoomController.RoomType*` + `Views/Room/RoomType*`
- [x] Room Management: List (filter by Area, Type, Status), Create, Edit, Status toggle — `Views/Room/Index|Create|Edit`
- [x] Dashboard: Tổng quan phòng trống/đang ở/bảo trì — `HomeController` dùng `OccupancySummaryDto`

#### ✅ Kiểm chứng Sprint 2 (native, không cần Docker)
- `dotnet test tests/QLKTX.UnitTests` → 31/31 pass (thêm `RoomServiceTests`, `RoomStatusTransitionsTests`)
- API (Postgres 55432, `:5024`): login JWT → CRUD area/room-type/room OK; `PUT status` chặn `Bảo trì → Đang ở` (`INVALID_STATUS_TRANSITION`), chặn xóa area còn phòng (`AREA_HAS_ROOMS`); `/api/rooms/occupancy-summary` trả đúng số liệu; request không token → 401
- Admin (`:5140`): cookie login (antiforgery) → tạo/sửa/xóa Area, RoomType, Room qua form MVC OK; chuyển trạng thái phòng OK; Dashboard + tất cả trang Room 200

---

## 📝 Sprint 3: RegistrationModule + Student SPA

### Mục tiêu
- [x] Quản lý kỳ đăng ký (RegistrationPeriod)
- [x] Luồng đăng ký của sinh viên (Student SPA)
- [x] Duyệt/Phân phòng của BQL (Admin MVC)

### Checklist chi tiết

#### 3.1 RegistrationModule (Backend)
- [x] Entities: `RegistrationPeriod`, `Registration` (+ `RegistrationStatusExtensions`, unique index `(StudentId, RegistrationPeriodId)`)
- [x] Services: Period management, Registration submission, Approval, Room assignment
- [x] Business Rules:
  - 1 SV chỉ đăng ký 1 kỳ (`REGISTRATION_EXISTS`)
  - Ưu tiên theo nguyện vọng (Area, RoomType, Floor — nới dần điều kiện khi auto-assign)
  - Tự động phân phòng hoặc BQL phân thủ công (`ROOM_FULL` tính cả chỗ đã giữ bởi đăng ký đã duyệt)
- [x] API Controllers:
  - `GET/POST/PUT/DELETE /api/registration-periods` (+ `GET /open`)
  - `POST /api/registrations` (Student submit)
  - `GET /api/registrations/my` (Student xem của mình)
  - `GET /api/registrations` (BQL/Admin - paginated, filterable)
  - `PUT /api/registrations/{id}/review` (BQL duyệt/từ chối)
  - `POST /api/registrations/{id}/assign` + `POST /api/registrations/{id}/auto-assign`
  - `GET/PUT /api/notifications` (list, unread-count, read, read-all) + SignalR `/hubs/notifications`

#### 3.2 Student SPA (React + TypeScript + Vite) — `src/QLKTX.Student`
- [x] Project setup: React 18, TypeScript, Vite, React Router, TanStack Query, Axios, `@microsoft/signalr`
- [x] Auth pages: Login, Register, Forgot/Reset Password
- [x] Layout: Header (user menu, notifications), Sidebar
- [x] Registration Flow:
  - Xem kỳ đăng ký đang mở
  - Form đăng ký (chọn nguyện vọng Area, RoomType, Floor)
  - Xem trạng thái đăng ký của mình
  - Nhận thông báo real-time khi được duyệt/phân phòng (SignalR + badge chưa đọc)
- [x] Profile page: Thông tin cá nhân, đổi mật khẩu

#### 3.3 Duyệt/Phân phòng (Admin MVC)
- [x] `RegistrationController`: Index (lọc kỳ/trạng thái/tìm kiếm), Review (duyệt/từ chối kèm lý do), Assign (modal chọn phòng), AutoAssign
- [x] Quản lý kỳ đăng ký: PeriodIndex, PeriodCreate/Edit/Delete (datetime-local ↔ UTC)
- [x] Sidebar: thêm mục "Kỳ đăng ký"

#### ✅ Kiểm chứng Sprint 3 (native, 2026-12-03)
- Migration bổ sung: `AddRegistrationUniqueIndex`, `FixRegistrationForeignKeys` (sửa shadow FK `PreferredArea2Id`/`ReviewerId` → dùng đúng `PreferredAreaId2`/`ReviewedBy`)
- `dotnet test tests/QLKTX.UnitTests` → **50/50 pass** (thêm 21 test Registration: submit/duplicate/re-submit, review, assign capacity, auto-assign ưu tiên, period rules)
- API E2E (23 bước): register → login SV/admin → tạo khu/phòng/kỳ → SV thấy kỳ mở → submit → trùng bị `REGISTRATION_EXISTS` → admin duyệt → duyệt lại bị `INVALID_STATUS` → auto-assign đúng nguyện vọng → SV thấy phòng + 2 thông báo realtime → read-all → xóa kỳ bị `PERIOD_HAS_REGISTRATIONS` → 401/403 đúng
- Admin MVC: form login antiforgery → `/Registration`, `/Registration/PeriodIndex|PeriodCreate|PeriodEdit` 200; duyệt + tự động phân phòng qua form → SV nhận phòng và thông báo
- Student SPA: `npm run build` (tsc + vite) pass — cần test thao tác trình duyệt thủ công

---

## 📄 Sprint 4: ContractModule

### Mục tiêu
- [x] Tạo hợp đồng từ đăng ký đã duyệt
- [x] Workflow ký hợp đồng (Digital sign)
- [x] Gia hạn/Chấm dứt hợp đồng
- [x] Quản lý tiền đặt cọc

### Checklist chi tiết

#### 4.1 ContractModule (Backend)
- [x] Entity: `Contract` (+ `ContractStatusExtensions`; unique index `ContractCode`, FK `ApprovedBy`, index `StudentId`/`RoomId`)
- [x] Services: Generate, Sign, Terminate, Renew (`ContractService`, `ContractModule`)
- [x] Business Rules:
  - Hợp đồng chỉ tạo từ Registration `Approved` (`REGISTRATION_NOT_APPROVED`), 1 hợp đồng Draft/Active / đăng ký (`CONTRACT_EXISTS`)
  - Ngày bắt đầu/kết thúc trong kỳ đăng ký (`DATES_OUTSIDE_PERIOD`); chưa phân phòng → tự động xếp phòng khi lập
  - Room phải `Available` tại thời điểm tạo (`ROOM_NOT_AVAILABLE`, `ROOM_FULL`)
  - Tự động tạo hóa đơn: Deposit (`DEPOSIT`) + Tháng đầu (`ROOM_FEE`), hạn thanh toán = ngày bắt đầu + 7 ngày
  - Ký hợp đồng → Room thành `Occupied` và tăng `CurrentOccupancy`; chấm dứt → giảm chỗ (trả phòng về `Available` khi hết người)
  - Gia hạn: HĐ cũ → `Renewed`, tạo HĐ mới `Draft` (cọc 0); khi ký HĐ nối tiếp không cộng trùng chỗ
- [x] API Controllers:
  - `POST /api/contracts` (Tạo từ Registration; BQL/Admin)
  - `PUT /api/contracts/{id}/sign` (Ký số; SV ký HĐ của mình hoặc BQL/Admin ký)
  - `POST /api/contracts/{id}/terminate` (Chấm dứt sớm)
  - `POST /api/contracts/{id}/renew` (Gia hạn - tạo mới)
  - `GET /api/contracts` (Filter: student, room, status, period, search)
  - `GET /api/contracts/my`, `GET /api/contracts/candidates`, `GET /api/contracts/{id}`

#### 4.2 Admin MVC - Contract Management
- [x] Danh sách hợp đồng (filter, search, paginate)
- [x] Xem chi tiết hợp đồng (thông tin bên thuê/bên cho thuê, hóa đơn ban đầu, trạng thái)
- [x] Tạo hợp đồng từ Registration approved (chọn đăng ký chờ lập, form thời hạn/tiền thuê/cọc)
- [x] Workflow ký: Chờ ký (`Draft`) → Đã ký (`SignedAt`) → Hiệu lực (`Active`)
- [x] Chấm dứt/Gia hạn hợp đồng (modal + lý do, gia hạn tạo HĐ mới)
- [x] Xuất file PDF hợp đồng (QuestPDF, font Segoe UI — tiếng Việt chuẩn)

---

#### ✅ Kiểm chứng Sprint 4 (native, 2026-12-03)
- Migration bổ sung: `AddContracts` (bỏ shadow FK `ApproverId`, thêm FK `ApprovedBy` Restrict; unique index `ContractCode`, `InvoiceCode`; index `StudentId`/`RoomId`)
- `dotnet test tests/QLKTX.UnitTests` → **61/61 pass** (thêm 11 test Contract: chỉ tạo từ Approved, chặn trùng, giới hạn ngày trong kỳ, phòng không Available, hóa đơn Deposit + tháng đầu, ký → Occupied/ROOM_FULL, chấm dứt trả phòng, gia hạn tạo HĐ kế nhiệm và không cộng trùng chỗ, GetMy theo sinh viên)
- API E2E (35 bước) pass: login admin → khu/phòng/kỳ → SV A đăng ký → duyệt → lập HĐ (tự xếp phòng, cọc = 1 tháng, 2 hóa đơn, mã `HDyyyy####`) → chặn lập trùng → candidates loại đăng ký đã có HĐ → SV ký HĐ của mình → phòng `Occupied`/sức chứa 1 → SV B lập HĐ ngắn hạn, admin ký → gia hạn (HĐ cũ `Renewed`, HĐ mới cọc 0, không hóa đơn) → ký HĐ nối tiếp giữ nguyên 1 chỗ → chấm dứt HĐ A trả phòng `Available` → ngày ngoài kỳ bị từ chối
- Admin MVC: cookie + antiforgery → `/Contract`, `/Contract/Create`, `/Contract/Create?registrationId=`, `/Contract/Details/{id}` 200; `DownloadPdf` trả `%PDF` (~63 KB) đúng tiếng Việt (kiểm tra qua `pdftotext`)
- Dữ liệu smoke đã xóa khỏi DB (Contracts, Invoices, Registrations, Notifications, UserTokens, Users `sv-s4-%`, Rooms `S4-%`, Period `SP4`, Area `KS4`)

---

## 🧾 Sprint 5: BillingModule (VNPAY/MoMo — Sandbox nội bộ)

### Mục tiêu
- [x] Quản lý hóa đơn (tạo tay, phát hành hàng tháng, ghi chỉ số điện/nước)
- [x] Thanh toán qua cổng mô phỏng (sandbox) + xác nhận thanh toán thủ công
- [x] Trang hóa đơn cho sinh viên (SPA) + phiếu thu PDF

### Checklist chi tiết

#### 5.1 BillingModule (Backend)
- [x] Entities: `PaymentTransaction` (+ `PaymentTransactionStatus`); `Invoice.Transactions`; extension `InvoiceStatusExtensions` (`IsPayable`)
- [x] `IPaymentGateway` + `SandboxPaymentGateway` (mã `SB{yyyyMMddHHmmss}{rand}`, URL `/api/payments/sandbox/{code}`); cấu hình `Payments:SandboxEnabled` (mặc định `false`, bật ở Development) để thay VNPAY/MoMo thật mà không đổi nghiệp vụ
- [x] `BillingService`:
  - Phát hành hàng tháng cho hợp đồng `Active` giao với tháng: `ROOM_FEE` = tiền thuê, `INTERNET`/`SERVICE` theo giá mặc định, `ELECTRICITY`/`WATER` = 0 chờ ghi chỉ số; idempotent theo (hợp đồng, loại phí, tháng); chuyển hóa đơn quá hạn; thông báo `InvoiceDue` 1 lần/SV
  - Ghi chỉ số: chỉ loại điện/nước, chưa thanh toán, `NewIndex >= OldIndex`, đơn giá mặc định theo loại phí
  - Thanh toán sandbox: tạo giao dịch `Pending` (chặn hóa đơn 0đ/đã trả/không sở hữu); callback `complete` → giao dịch `Succeeded`, cộng `PaidAmount` (Unpaid/Partial/Paid)
  - Xác nhận thủ công: chặn vượt số còn lại (`AMOUNT_EXCEEDS_REMAINING`), tự sinh mã `MN{yyyyMMddHHmmss}`
  - Hủy hóa đơn: chặn hóa đơn đã có thanh toán (`INVOICE_HAS_PAYMENT`), hủy giao dịch chờ
  - Thống kê theo tháng/kỳ (loại trừ `Cancelled`) + phiếu thu PDF (QuestPDF)
- [x] Migration `AddBilling`: bảng `PaymentTransactions` (FK Cascade, unique `TransactionCode`), index tổng hợp cho `Invoices`
- [x] API `api/invoices`: `GET` (filter), `GET my`, `GET {id}`, `POST`, `POST generate-monthly`, `POST {id}/record-meter`, `POST {id}/pay`, `POST {id}/confirm-payment`, `POST {id}/cancel`, `GET overdue`, `GET statistics`, `GET {id}/receipt`, `GET types`
- [x] API `api/payments` (AllowAnonymous): `GET sandbox/{transactionCode}` (trang mô phỏng), `POST sandbox/{transactionCode}/complete` (success=true/false, redirect an toàn về `ReturnUrl`)

#### 5.2 Admin MVC — Billing Management
- [x] `BillingController`: Index (lọc loại phí/tháng/trạng thái/tìm kiếm/quá hạn + 4 thẻ thống kê), Details (ghi chỉ số, xác nhận thanh toán, hủy), Create (chọn SV/hợp đồng/loại phí), GenerateMonthly, MarkOverdue, DownloadReceipt
- [x] Views `Views/Billing/{Index,Details,Create}.cshtml` với modal + antiforgery; sidebar "Hóa đơn" active theo controller

#### 5.3 Student SPA — Trang Hóa đơn
- [x] `api/invoices.ts`, `pages/InvoicesPage.tsx` (route `/invoices`, menu 🧾 Hóa đơn): thẻ tổng hợp, lọc trạng thái, chi tiết hóa đơn, chọn phương thức và mở cổng sandbox, tải phiếu thu PDF, xử lý quay về `?paid=1`

#### ✅ Kiểm chứng Sprint 5 (native, 2026-12-03)
- `dotnet test tests/QLKTX.UnitTests` → **77/77 pass** (thêm 16 test Billing: phát hành tháng + idempotent, quá hạn, trùng hóa đơn, ghi chỉ số, thanh toán sandbox thành công/hủy/hoàn tất 2 lần, xác nhận một phần/toàn phần, hủy, phân quyền, thống kê, GetMy)
- API E2E: **60/60 check pass** — login admin → tạo khu/loại phòng/phòng/kỳ → 2 SV đăng ký → duyệt + phân phòng → lập và ký hợp đồng → phát hành tháng (5 hóa đơn, tổng 1.050.000đ, 1 thông báo, chạy lại 0 hóa đơn) → ghi chỉ số điện 100→150 (175.000đ) → tạo giao dịch VNPAY sandbox → trang mô phỏng → xác nhận thành công → hóa đơn `Paid`; giao dịch MoMo hủy → hóa đơn giữ `Unpaid`; xác nhận thủ công 40.000 → `Partial`, +60.000 → `Paid`; hóa đơn dịch vụ bị hủy; hóa đơn phạt quá hạn → `Overdue`; thống kê tháng (5 hóa đơn, thu 275.000đ); SV chỉ thấy hóa đơn mình, SV khác bị 403 (xem/thanh toán/tải phiếu thu); SV không được phát hành tháng; phiếu thu PDF `%PDF` ~74 KB
- Admin MVC: **14/14 check pass** — cookie + antiforgery login → `/Billing`, `/Billing/Create`, `/Billing/Details` 200; ghi chỉ số 14→20 (90.000đ), xác nhận thanh toán, phát hành tháng, chuyển quá hạn, lọc trạng thái/tháng, hủy hóa đơn, tải phiếu thu PDF đều OK
- Student SPA: `npm run build` (tsc + vite) pass; dev server `:5173` phục vụ `/invoices`, module `InvoicesPage/api` transform OK, proxy `/api` hoạt động (401 khi chưa đăng nhập) — chưa thao tác click-through trong trình duyệt (Browser panel không mở được trong phiên)
- Dữ liệu smoke đã xóa khỏi DB (PaymentTransactions, InvoiceDetails, Invoices, Contracts, Registrations, Notifications, UserTokens, Users `sv-s5-%`, Rooms `S5-%`, Period `S5HK-*`, RoomType `S5T`, Area `S5A`)

---

## 🔧 Sprint 6: MaintenanceModule + SignalR

### Mục tiêu
- [x] Sinh viên gửi yêu cầu sửa chữa và theo dõi tiến độ (SPA)
- [x] Ban quản lý phân công, cập nhật tiến độ, hoàn thành, từ chối (Admin MVC)
- [x] Thông báo cho sinh viên/nhân viên qua `NotificationDispatcher` → SignalR `NotificationHub` hiện có

### Checklist chi tiết

#### 6.1 MaintenanceModule (Backend)
- [x] Entity `MaintenanceRequest`/`MaintenanceUpdate` + extension hiển thị tiếng Việt và state machine `CanTransitionTo` (Submitted → Assigned/Rejected/Cancelled; Assigned → InProgress/Rejected/Cancelled; InProgress ↔ WaitingParts → Completed)
- [x] `MaintenanceUpdate.UpdaterId` tường minh (tránh FK shadow với `UpdatedBy` của auditable)
- [x] `MaintenanceService`: gửi yêu cầu (bắt buộc hợp đồng `Active`, phòng khớp hợp đồng, mã `YC{yyyy}{seq:0000}`), danh sách của tôi, danh sách BQL (lọc trạng thái/ưu tiên/SV/phòng/người phụ trách/loại sự cố/tìm kiếm), phân công (chỉ nhân viên active), cập nhật tiến độ, hoàn thành (chi phí thực tế), từ chối (lý do), SV hủy (chỉ chủ sở hữu), SV đánh giá 1–5 sao sau hoàn thành
- [x] Thông báo: SV nhận kết quả gửi/phân công/cập nhật/hoàn thành/từ chối; toàn bộ Admin + BQL nhận thông báo `MaintenanceUpdate` khi có yêu cầu mới
- [x] Migration `FixMaintenanceForeignKeys`: bỏ cột/FK shadow `AssigneeId`, đổi FK sang `Restrict`, thêm unique filtered `RequestCode` + index `(StudentId,Status)`, `(AssignedTo,Status)`, `Status`
- [x] API `api/maintenance`: `POST`, `GET my`, `GET` (BQL), `GET {id}` (SV chỉ xem của mình), `PUT {id}/assign`, `PUT {id}/update`, `POST {id}/complete`, `POST {id}/reject`, `POST {id}/cancel`, `POST {id}/rate`

#### 6.2 Admin MVC — Quản lý bảo trì
- [x] `MaintenanceController`: Index (lọc + phân trang), Details (nạp danh sách nhân viên, nút thao tác theo trạng thái), Assign/UpdateProgress/Complete/Reject (POST + antiforgery, TempData)
- [x] Views `Views/Maintenance/{Index,Details}.cshtml`: bảng yêu cầu, modal phân công/cập nhật/hoàn thành/từ chối, timeline diễn biến, thẻ đánh giá của sinh viên; sidebar "Bảo trì" active

#### 6.3 Student SPA — Trang Sửa chữa
- [x] `api/maintenance.ts`, `pages/MaintenancePage.tsx` (route `/maintenance`, menu 🔧 Sửa chữa): gửi yêu cầu (tiêu đề/danh mục/ưu tiên/mô tả), lọc trạng thái, timeline xử lý, hủy yêu cầu đang chờ, đánh giá sao khi hoàn thành
- [x] `types.ts` bổ sung `MaintenanceStatus`, `MaintenancePriority`, DTO/filter; styles trong `styles.css`

#### ✅ Kiểm chứng Sprint 6 (native, 2026-12-03)
- `dotnet test tests/QLKTX.UnitTests` → **87/87 pass** (thêm 10 test Maintenance: thiếu hợp đồng, tạo thành công + thông báo, sai phòng, phân công nhầm SV, chặn chuyển trạng thái sai, luồng đầy đủ assign → InProgress → WaitingParts → Complete → Rate, chặn đánh giá sớm/2 lần, hủy bởi người khác, từ chối + chặn hủy, GetMy chỉ trả yêu cầu của mình)
- API E2E: **32/32 check pass** — SV chưa có hợp đồng bị chặn `NO_ACTIVE_CONTRACT`; tạo yêu cầu `YC2026…0001` (SV + toàn bộ nhân viên nhận thông báo); SV khác 403 khi xem; SV không được phân công; gán cho SV bị `ASSIGNEE_NOT_FOUND`, gán admin OK; cập nhật `InProgress` (set `StartedAt`) → `WaitingParts`; chặn đánh giá trước hoàn thành; hoàn thành với chi phí thực tế; đánh giá 5★, đánh giá lần 2 `RATE_EXISTS`; hủy yêu cầu đã hoàn thành/từ chối bị chặn; từ chối kèm lý do; SV hủy yêu cầu của mình, người khác 403; BQL lọc theo trạng thái/tìm kiếm; SV không được xem toàn bộ danh sách
- Admin MVC: **18/18 check pass** — cookie + antiforgery login → `/Maintenance`, `/Maintenance?status=5`, `/Maintenance/Details/{id}` 200; phân công → cập nhật tiến độ → hoàn thành → từ chối qua form MVC đều redirect đúng; timeline và thẻ đánh giá hiển thị
- Student SPA: `npm run build` (tsc + vite) pass — chưa click-through trong trình duyệt (Browser panel không mở được trong phiên)
- Thông báo realtime dùng lại `NotificationHub`/`NotificationDispatcher` sẵn có (đã xác minh bản ghi thông báo đến đúng SV/nhân viên qua API)
- Dữ liệu smoke đã xóa khỏi DB (MaintenanceUpdates, MaintenanceRequests, Contracts, Registrations, Notifications, UserTokens, Users `sv-s6-%`, Room `601`, Period `S6HK1`, Area `MX6`); migration `FixMaintenanceForeignKeys` đã áp dụng

---

## 🔧 Sprint 7: ReportingModule + Dashboard

### Mục tiêu
- [x] Báo cáo doanh thu, lấp đầy, công nợ cho Ban quản lý (API + Admin MVC)
- [x] Dashboard tổng quan dùng dữ liệu thật (thay số liệu demo)
- [x] Xuất báo cáo Excel (.xlsx) và PDF

### Checklist chi tiết

#### 7.1 ReportingModule (Backend)
- [x] `ReportingDtos.cs`: `DashboardReportDto` (occupancy, finance tháng, maintenance, students, xu hướng 6 tháng, lấp đầy theo khu, hóa đơn theo trạng thái), `RevenueReportDto`/`RevenuePointDto`, `OccupancyReportDto` (theo khu/loại phòng/trạng thái), `ReceivablesReportDto` (tuổi nợ + top 10 công nợ), `ReportExportRequest`, `ReportFileDto`
- [x] `ReportingService`: dashboard (phát hành/đã thu tháng, tỷ lệ thu, nợ/quá hạn, sự cố mở/khẩn cấp/hoàn thành, SV đang ở, hợp đồng hiệu lực); doanh thu nhóm theo tháng `groupBy=month` (mặc định 5 tháng gần nhất → hôm nay, tự đảo khoảng ngày, trả `INVALID_GROUP_BY` nếu khác `month`); lấp đầy theo khu/loại phòng/trạng thái, hỗ trợ `periodId` (đếm từ hợp đồng của kỳ); công nợ theo tuổi nợ (Chưa đến hạn, 1-30, 31-60, 61-90, >90) và top 10 sinh viên nợ
- [x] `ReportExportGenerator` (QuestPDF + DocumentFormat.OpenXml): Excel một sheet với tiêu đề + bảng (UTF-8), PDF A4 ngang đầu trang/footer số trang, font Segoe UI
- [x] `ReportExportRequest` hỗ trợ `revenue|occupancy|receivables` × `excel|pdf`; trả `INVALID_TYPE`/`INVALID_FORMAT`; tên file `bao-cao-{type}-{yyyyMMddHHmm}.{xlsx|pdf}`
- [x] `ReportingModule.AddReportingModule()` + đăng ký trong API/Admin; thêm package `DocumentFormat.OpenXml 3.5.1`

#### 7.2 API — Reports
- [x] `ReportsController` (`api/reports`, policy `BQL_Or_Admin`): `GET dashboard`, `GET revenue?from&to&groupBy`, `GET occupancy?periodId`, `GET receivables?asOf`, `POST export` (trả file nhị phân, 400 kèm `ErrorCode` khi sai tham số)

#### 7.3 Admin MVC — Báo cáo & Dashboard
- [x] `ReportsController` (Admin/BQL_KTX): Index (tổng quan + xuất nhanh), Revenue (lọc ngày), Occupancy (chọn kỳ đăng ký), Receivables (chọn ngày tính), Export (tải file)
- [x] Views `Views/Reports/{Index,Revenue,Occupancy,Receivables}.cshtml`; sidebar "Báo cáo" active
- [x] `HomeController`/`Views/Home/Index.cshtml` dùng `DashboardReportDto`: thẻ phòng, tài chính tháng, công nợ, sự cố, tiến độ lấp đầy, bảng doanh thu 6 tháng, thao tác nhanh (bỏ bảng "Hoạt động gần đây" demo)

#### ✅ Kiểm chứng Sprint 7 (native, 2026-12-03)
- `dotnet test tests/QLKTX.UnitTests` → **100/100 pass** (thêm 13 test Reporting: dashboard tổng hợp occupancy/tài chính/bảo trì/sinh viên, xu hướng 6 tháng, doanh thu theo tháng + tổng, `groupBy` sai, đảo khoảng ngày, tuổi nợ 5 nhóm, top công nợ, lấp đầy theo khu/loại phòng, lọc theo kỳ, export Excel `PK`/PDF `%PDF`, loại/định dạng sai)
- API E2E: **27/27 check pass** — login admin; dashboard (2 phòng, 6 tháng, sự cố, sinh viên); revenue 4 tháng (phát hành 4.600.000đ, đã thu 1.000.000đ, còn nợ 3.400.000đ); `groupBy=day` → 400 `INVALID_GROUP_BY`; occupancy; receivables (5 nhóm tuổi nợ, top công nợ); export Excel (ZIP `PK`, có `xl/workbook.xml` + worksheet), PDF (`%PDF`, có trang); export sai loại → 400 `INVALID_TYPE`; thiếu token → 401
- Admin MVC: **23/23 check pass** — login cookie + antiforgery → `/` (tài chính thật, doanh thu 6 tháng, sinh viên, không còn bảng demo), `/Reports`, `/Reports/Revenue` (tổng 4.600.000/1.000.000), `/Reports/Occupancy`, `/Reports/Receivables` (3.400.000), tải Excel `PK` (attachment) + PDF `%PDF`, export sai loại hiển thị lỗi
- Student SPA: `npm run build` pass (không thay đổi UI Sprint 7)
- Dữ liệu smoke đã xóa khỏi DB (Invoices/MaintenanceRequests `S7-*`); khôi phục trạng thái soft-delete phòng/khu/loại phòng như trước kiểm chứng; không cần migration mới

---

## 🛡️ Sprint 8: Security audit, Load test, Deploy

### Mục tiêu
- [x] Rate limiting cho toàn API và các endpoint xác thực
- [x] Security headers + HSTS ở tầng ứng dụng (không phụ thuộc nginx)
- [x] Audit log tự động cho mọi mutation (Create/Update/Delete)
- [x] Health check readiness có kiểm tra database
- [x] Script load test (k6 + Python stdlib) và kết quả đo
- [x] Rà soát Docker/nginx/CI, bổ sung cấu hình còn thiếu

### Checklist chi tiết

#### 8.1 Security hardening
- [x] `ForwardedHeaders` (X-Forwarded-For/Proto) trong API & Admin để rate limit theo IP thật sau nginx
- [x] Rate limiting (`Microsoft.AspNetCore.RateLimiting`, fixed window 1 phút, theo IP):
  - Policy `auth` — 5 req/phút: API `login/refresh/register/forgot-password/reset-password`, Admin `Account/Login` (POST)
  - Global API — 100 req/phút, bỏ qua `/health` và `/swagger`; trả `429 Too Many Requests`
  - Cấu hình `RateLimiting:GlobalPermitLimit`, `RateLimiting:AuthPermitLimit` (env `RateLimiting__*`)
- [x] Security headers middleware: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `X-Permitted-Cross-Domain-Policies: none`; HSTS khi Production (API thêm mới, Admin đã có)
- [x] CORS `AllowFrontend` giữ allowlist `Frontend:AdminUrl`/`Frontend:StudentUrl` (không `AllowAnyOrigin`)
- [x] `Database:AutoMigrate` (mặc định `true`) để có thể tắt migrate tự động khi vận hành

#### 8.2 Audit log
- [x] `IAuditContext` (Core) + `HttpAuditContext` (API/Admin): UserId từ claim, IP, User-Agent
- [x] `ApplicationDbContext` tự ghi `AuditLogs` cho mọi `BaseEntity` Added/Modified/Deleted: `Action` Create/Update/Delete, `EntityType`, `EntityId`, `OldValues`/`NewValues` (JSON, tối đa 4000 ký tự)
- [x] Không lưu giá trị nhạy cảm (`User`, `UserToken` — mật khẩu/hash token); soft delete ghi `Delete`
- [x] Id tự tăng được vá sau lần lưu đầu (`PatchGeneratedIds`) và `NewValues` Create tuần tự hóa sau khi có Id thật
- [x] Không ghi log cho chính `AuditLog` (tránh đệ quy)

#### 8.3 Health check & polish
- [x] `ApplicationDbContextHealthCheck` (CanConnect) gắn tag `ready`; map `/health`, `/health/ready` (có DB), `/health/live` (không phụ thuộc)
- [x] Docker HEALTHCHECK dùng `/health/ready` (API + Admin)
- [x] Bỏ link sidebar Admin không tồn tại (`System/Index` — "Hệ thống / Cài đặt")

#### 8.4 Load test
- [x] `loadtests/k6-api.js` — k6 constant-arrival 20 req/s, ngưỡng `p95 < 500ms`, lỗi < 1%
- [x] `loadtests/loadtest_api.py` — stdlib, đăng nhập 1 lần rồi bắn mix `/health`, `/api/reports/dashboard`, `/api/rooms`, `/api/areas`; xuất JSON (RPS, p50/p95/p99, lỗi)
- [x] Lưu ý nâng `RateLimiting__GlobalPermitLimit` khi đo tải (mặc định 100/phút sẽ trả 429)

#### 8.5 Deploy validation
- [x] `docker-compose.yml`: thêm `RateLimiting__GlobalPermitLimit`/`RateLimiting__AuthPermitLimit`
- [x] `docker/.env.example`: thêm `RATE_LIMIT_GLOBAL`, `RATE_LIMIT_AUTH`
- [x] `nginx.conf`: `server_tokens off`; giữ security headers ở location static (nginx không kế thừa `add_header` khi location tự khai báo)
- [x] `.github/workflows/ci-cd.yml` giữ nguyên và khớp: restore/build/test `QLKTX.slnx` bằng SDK 10 + `DOTNET_ROLL_FORWARD=LatestMajor`, build/push 2 image khi push `main`
- [x] Lưu ý vận hành: JWT đang dùng HS256 và mật khẩu BCrypt (lệch so với checklist gốc RS256/Argon2id) — chấp nhận cho phạm vi đồ án, đã ghi rõ

#### ✅ Kiểm chứng Sprint 8 (native, 2026-12-03)
- `dotnet test tests/QLKTX.UnitTests` → **105/105 pass** (thêm 5 test audit: Create vá EntityId + context, Update Old/New chỉ thuộc tính đổi, soft delete ghi Delete, User/UserToken không lưu giá trị, không có context vẫn ghi log)
- API/Admin E2E: **16/16 check pass** — `/health`, `/health/ready`, `/health/live` 200 `Healthy`; security headers đúng ở API & Admin; `/api/rooms` + `/api/reports/dashboard` không token → 401; login admin; dashboard/rooms 200; tạo khu `S8-AUDIT` sinh audit log; gửi 6 login sai liên tiếp → `[400,400,400,400,429,429]` (rate limit hoạt động)
- Audit log kiểm trực tiếp Postgres: `Create Area` có `UserId=1` (admin), `EntityId` thật (16/17), `IpAddress=::1`, `UserAgent`; `UserToken`/`User` có giá trị Old/New `NULL` (không lộ bí mật); sau bản vá, `NewValues` Create chứa Id thật (17) thay vì Id tạm
- Load test Python (10 worker, 20s, API local + Postgres local, global limit nâng tạm): **4.360 request, 217 RPS, p50 31ms, p95 124ms, p99 193ms, 0 lỗi** (mix health/dashboard/rooms/areas)
- Dữ liệu smoke đã xóa khỏi DB (`Areas`/`AuditLogs` `S8-*`); không cần migration mới
- Giới hạn đã biết: chưa có test tự động cho middleware rate limit trong unit test (kiểm qua E2E); chưa build image Docker trong phiên này (chỉ rà cấu hình)

---

## ✅ Final QA (Release wrap-up, 2026-12-03)

### Hồi quy trên database sạch
- Tạo mới `qlktx_finalqa`, chạy API/Admin ở Development: migration + seed (Roles, RoomTypes, InvoiceTypes, admin) tự động thành công
- Regression E2E: **22/22 check pass**
  - Health `/health/ready` 200; Admin cookie + antiforgery login OK; dashboard, `/Room`, `/Reports` 200
  - Trạng thái rỗng: dashboard `TotalRooms=0`, rooms `TotalCount=0`
  - Tạo Khu `QA-A` + Loại phòng `QA-T` + Phòng `QA-101` → danh sách 1 phòng; dashboard `TotalRooms=1`, `Available=1`, `TotalCapacity=4`
  - Đăng ký SV `qa-student@qlktx.local`, login OK; hóa đơn rỗng; tạo bảo trì bị chặn `NO_ACTIVE_CONTRACT` (400)
  - Báo cáo revenue/occupancy/receivables 200; 6 login sai liên tiếp → `[400,400,429,429,429,429]`
- Audit trên DB sạch: 11 bản ghi — `Area/RoomType/Room` có `UserId=1`, `EntityId` thật, Old/New values; `User`/`UserToken` (đăng ký/đăng nhập) không lưu giá trị nhạy cảm; seed admin ban đầu không có UserId/IP (đúng, không qua HTTP)
- Student SPA: `npm run build` pass (369 kB JS, gzip 113 kB)

### Docker retest
- Docker Desktop 4.102.0 (engine 29.10.0) khởi động được; `docker run --rm hello-world` pull image OK nhưng container kẹt `Created`, lệnh timeout (exit 124); `docker ps -a` còn `hello-world`/`alpine` ở trạng thái `Created`
- Kết luận: lỗi ảo hóa/vsock cấp Windows vẫn tồn tại → chưa thể verify runtime Compose trên máy này; `docker compose config` đã pass, Dockerfile/nginx/compose đã rà và cập nhật. Cần Windows repair hoặc máy khác để chạy Compose/CI thật

### Tài liệu
- README: sửa JWT HS256 (thay RS256), 105 unit test, quickstart Docker có bước tạo TLS cert, biến `RATE_LIMIT_*`, mục bảo mật/audit/load test, bỏ `docker-compose.prod.yml` không tồn tại, Monitoring đúng thực tế
- Dữ liệu QA đã xóa (drop `qlktx_finalqa`); server/Postgres/Docker Desktop dừng sau kiểm chứng

## 🔧 Quy trình phát triển

### Git Workflow
```
main (protected)
  ↑
  ├── develop (integration branch)
  │     ↑
  │     ├── feature/auth-module
  │     ├── feature/room-module
  │     ├── feature/registration-module
  │     └── feature/contract-module
  │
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

### Pull Request Template
- [ ] Mô tả thay đổi
- [ ] Link issue liên quan
- [ ] Checklist: Build pass, Tests pass, Lint pass, Docs updated
- [ ] Screenshot (nếu có UI changes)

---

## 🧪 Testing Strategy

| Loại | Tool | Coverage Target |
|---|---|---|
| Unit Tests | xUnit + Moq + FluentAssertions | > 80% Domain/Application |
| Integration Tests | TestContainers (PostgreSQL) | Critical paths |
| Architecture Tests | NetArchTest | Layer boundaries |
| E2E Tests | Playwright (Student SPA) | Happy paths |

---

## 📦 Coding Standards

### C# (.NET 8)
- **Nullable**: Enable (`<Nullable>enable</Nullable>`)
- **Implicit usings**: Enable
- **Analyzer**: `Microsoft.CodeAnalysis.NetAnalyzers`, `SonarAnalyzer.CSharp`
- **Style**: `.editorconfig` (Allman braces, 4 spaces, explicit access modifiers)

### TypeScript (React)
- **Strict mode**: `true`
- **ESLint**: Airbnb + TypeScript recommended
- **Prettier**: Single quotes, trailing commas, 2 spaces
- **Path aliases**: `@/*` → `src/*`

---

## 🔐 Security Checklist

- [x] JWT: HS256 (lệch so với RS256 dự kiến — chấp nhận cho phạm vi đồ án), access 15 phút, refresh 7 ngày (rotating, thu hồi được)
- [x] Password: BCrypt (`BCrypt.Net-Next`; chưa dùng Argon2id/Identity)
- [x] CORS: Chỉ allow frontend domains (`Frontend:AdminUrl`, `Frontend:StudentUrl`)
- [x] Rate limiting: Auth endpoints 5 req/phút; API 100 req/phút (cấu hình qua `RateLimiting:*`)
- [x] Input validation: FluentValidation + ValidationBehavior trên mọi DTO
- [x] SQL Injection: EF Core parameterized queries only
- [x] XSS: Razor auto-encode, React auto-escape; security headers (nosniff/DENY/no-referrer)
- [x] Audit log: Mọi mutation (Create/Update/Delete) vào `AuditLogs` kèm User/IP/UA, không lưu giá trị bí mật

---

## 📊 Monitoring & Observability

| Component | Tool |
|---|---|
| Logging | Serilog → Console + File (JSON) + Seq (optional) |
| Metrics | OpenTelemetry → Prometheus + Grafana |
| Tracing | OpenTelemetry → Jaeger |
| Health Checks | `/health`, `/health/ready`, `/health/live` |
| Error Tracking | Sentry (optional) |

---

## 📅 Timeline Tổng quan

| Sprint | Tuần | Deliverable |
|---|---|---|
| 1 | 1-2 | Project setup, Auth, CI/CD, Docker |
| 2 | 3-4 | RoomModule, Admin MVC |
| 3 | 5-6 | RegistrationModule, Student SPA |
| 4 | 7-8 | ContractModule |
| 5 | 9-10 | BillingModule (VNPAY/MoMo) |
| 6 | 11-12 | MaintenanceModule, SignalR |
| 7 | 13-14 | ReportingModule, Dashboard |
| 8 | 15-16 | Polish, Load test, Security audit, Deploy |

---

## 📝 Ghi chú cập nhật

> **2026-12-01**: Tạo DEVELOPMENT.md từ system-design artifacts. Bắt đầu Sprint 1.
> **Cập nhật**: Mỗi sprint hoàn thành → tick checklist, ghi chú blockers/decisions.

### 📋 Sprint 1 Progress Log (2026-12-01)

#### ✅ Hoàn thành
1. **Solution Structure** - Tạo 15 projects theo Clean Architecture:
   - `QLKTX.Core` (Domain: Entities, Interfaces, Events)
   - `QLKTX.Infrastructure` (EF Core, Repositories, UnitOfWork)
   - `QLKTX.Application` (Services, DTOs, Validators, MediatR)
   - `QLKTX.Api` (Web API entry point)
   - `QLKTX.Admin` (MVC Razor)
   - 9 Module projects: `Auth`, `Room`, `Registration`, `Contract`, `Billing`, `Maintenance`, `Notification`, `Reporting`, `System`

2. **Domain Layer** - 15 Entities hoàn chỉnh:
   - `User`, `Role`, `UserToken` (Auth)
   - `Area`, `RoomType`, `Room`, `RoomDevice` (Room)
   - `RegistrationPeriod`, `Registration` (Registration)
   - `Contract` (Contract)
   - `InvoiceType`, `Invoice`, `InvoiceDetail` (Billing)
   - `MaintenanceRequest`, `MaintenanceUpdate` (Maintenance)
   - `Notification`, `UserNotification` (Notification)
   - `SystemConfig`, `AuditLog` (System)
   - Base classes: `BaseEntity` (IAuditable, ISoftDelete, IHasDomainEvents)

3. **Infrastructure Layer**:
   - `ApplicationDbContext` với seed data (Roles, RoomTypes, InvoiceTypes)
   - Global Query Filter cho Soft Delete (dynamic expression trees)
   - `EfRepository<T>` + `UnitOfWork` với Specification pattern
   - `ISpecification<T>` + `BaseSpecification<T>`

4. **Application Layer**:
   - Result pattern: `Result<T>`, `PagedResult<T>`
   - Mapster configuration (`MappingConfig`)
   - MediatR Pipeline Behaviors: `ValidationBehavior`, `LoggingBehavior`
   - **AuthModule hoàn chỉnh**:
     - DTOs: `LoginRequest`, `RegisterRequest`, `RefreshTokenRequest`, `ForgotPasswordRequest`, `ResetPasswordRequest`, `ChangePasswordRequest`
     - Validators: FluentValidation rules cho tất cả DTOs
     - `JwtSettings`, `JwtService` (RS256 access 15min, refresh 7 ngày rotating)
     - `AuthService` (Login, Refresh, Register, Forgot/Reset/Change password, Revoke)
     - `AuthModule` DI extension

5. **API Layer**:
   - `Program.cs` full DI: JWT Auth, SignalR, Hangfire, Swagger, CORS, Serilog, Health Checks
   - `AuthController`: POST /api/auth/login, /refresh, /register, /forgot-password, /reset-password, /change-password, /revoke
   - `NotificationHub` SignalR với user groups

6. **Admin MVC**:
   - `Program.cs`: Cookie + JWT auth, MediatR, Mapster, FluentValidation, Razor Runtime Compilation
   - Controllers: `HomeController` (Dashboard), `AccountController` (Login/Logout)
   - Views: `_Layout.cshtml` (Sidebar, Navbar, User menu), `Login.cshtml`, `Index.cshtml` (Stats cards, Quick actions)
   - Static assets: `admin.css` (responsive, dark mode support), `admin.js` (Sidebar, Tooltips, Tables, Forms, SignalR client, API helper)

7. **Docker & CI/CD**:
   - `Dockerfile.api`, `Dockerfile.admin` (multi-stage)
   - `docker-compose.yml`: PostgreSQL, API, Admin, Nginx
   - `nginx.conf`: Reverse proxy, SSL ready, WebSocket support, Security headers
   - `.env.example`: Template cấu hình
   - `.github/workflows/ci-cd.yml`: Build, Test, Docker push, Deploy

#### ❌ Lỗi gặp và cách khắc phục

| # | Lỗi | Nguyên nhân | Khắc phục |
|---|-----|-------------|-----------|
| 1 | `CS0108: 'Invoice.CreatedBy' hides inherited member` | Entity trùng property `CreatedBy`/`UpdatedBy` từ `BaseEntity` | Xóa property duplicate trong `Invoice.cs` và `Maintenance.cs` (MaintenanceUpdate) |
| 2 | `CS0246: BCrypt not found` | Thiếu package `BCrypt.Net-Next` trong Application | Thêm `BCrypt.Net-Next 4.0.3` |
| 3 | `CS0234: IdentityModel/Options/Logging not found` | Thiếu packages JWT, Logging, Options | Thêm `System.IdentityModel.Tokens.Jwt`, `Microsoft.IdentityModel.Tokens`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.Options` |
| 4 | `CS0234: Room/Registration/Contract not found in Application` | `MappingConfig` tham chiếu DTOs chưa tồn tại | Xóa mapping tạm, chỉ giữ Auth mapping |
| 5 | `CS1061: IReadOnlyList<User> no FirstOrDefaultAsync` | Sai cách dùng repository: `_repo.GetAllAsync().Result.FirstOrDefaultAsync()` | Thêm `FirstOrDefaultAsync(predicate)` vào `IRepository` & implement trong `EfRepository`; sửa `AuthService` dùng đúng |
| 6 | `CS0246: Expression<> not found in IRepository` | Thiếu `using System.Linq.Expressions` | Thêm import trong `IRepository.cs` |
| 7 | `CS0246: ApplicationDbContext not found in EfRepository` | Thiếu `using QLKTX.Infrastructure.Data` | Thêm import trong `EfRepository.cs` |
| 8 | `CS8917: Delegate type could not be inferred` | `EF.Property<bool>(e, "IsDeleted")` không work với dynamic type | Dùng Expression trees build lambda động trong `OnModelCreating` |
| 9 | `NU1605: Package downgrade System.IdentityModel.Tokens.Jwt 8.0.2 -> 7.1.2` | Auth Module reference version cũ | Cập nhật `System.IdentityModel.Tokens.Jwt` lên `8.0.2` trong `Auth.csproj` |
| 10 | `NU1102: Hangfire.AspNetCore 1.9.2 not found` | Version 1.9.2 không tồn tại | Dùng `1.8.25` (stable) |
| 11 | `NU1608: MediatR.Extensions.Microsoft.DependencyInjection 11.1.0 requires MediatR < 12` | Version conflict | Xóa package cũ, dùng `MediatR 12.4.1` built-in DI |
| 12 | `CS8803: Top-level statements must precede namespace/type declarations` | Hangfire filter class trong Program.cs | Tách ra file riêng `HangfireAuthorizationFilter.cs` |
| 13 | `CS0246: IRepository/IUnitOfWork/IPipelineBehavior/AddMapster/AddValidatorsFromAssembly/AddAuthModule not found` | Thiếu using statements & package references | Thêm packages + using đầy đủ trong Program.cs |
| 14 | `CS0246: HangfireDashboardOptions not found` | Sai namespace | Dùng `DashboardOptions` từ `Hangfire.Dashboard` |

#### 📍 Trạng thái hiện tại
- ✅ **Build Pass**: `dotnet build QLKTX.slnx --configuration Release` - **SUCCESS** (chỉ warning NuGet version, không error)
- ✅ Solution structure hoàn chỉnh
- ✅ Core, Infrastructure, Application, API, Admin compile clean
- ✅ Migration: `20261201161139_InitialCreate` + `20261201173446_AddUniqueIndexes` + `20261203021540_AddRegistrationUniqueIndex` + `20261203022521_FixRegistrationForeignKeys` (đã apply trên PostgreSQL local)
- ✅ Unit tests Auth: **12/12 pass** (`tests/QLKTX.UnitTests`, EF InMemory)
- ✅ **Runtime verified (2026-12-02)**: `database update` trên PostgreSQL 19 local (cổng 55432) OK; chạy thật API (`:5024`) + Admin MVC (`:5140`)
- ✅ **CI/CD**: GitHub Actions chạy pass trên `sangmarco/TDU_DMS` (run `47061935994`), image push GHCR
- ⏳ **Chưa chạy**: Docker compose runtime trên máy dev (lỗi ảo hóa Windows, xem mục Final QA)

#### 🔧 Sprint 1 Fix Pass (2026-12-01 - Pass 2)

Các lỗi chặn khởi động/vận hành đã phát hiện và sửa khi review + test:

| # | Lỗi | Khắc phục |
|---|-----|-----------|
| 1 | `MapHealthChecks` thiếu `AddHealthChecks()` → exception khi khởi động | Thêm `builder.Services.AddHealthChecks()` trong `QLKTX.Api/Program.cs` |
| 2 | Admin MVC dùng `HttpContext.Session` nhưng chưa cấu hình Session → lỗi 500 khi login | Thêm `AddDistributedMemoryCache()`, `AddSession()`, `UseSession()` |
| 3 | Cookie `SecurePolicy.Always` chặn đăng nhập trên `http://localhost` | Dev dùng `SameAsRequest`, Production giữ `Always`; SameSite `Lax` |
| 4 | Login NRE vì `user.Role` không được load (không có lazy loading) | Thêm `UserWithRoleSpecification` (Include Role) dùng khi login/refresh/me |
| 5 | Refresh/reset/revoke lấy toàn bộ token rồi verify BCrypt từng cái | Lọc token bằng predicate ở DB (`GetAllAsync(predicate)`), sau đó verify |
| 6 | JWT claim `sub`/`role` không được map đúng trong API và Admin | `MapInboundClaims = false`, `NameClaimType = unique_name`, `RoleClaimType = role`; `JwtService.ValidateToken` bỏ mapping; fallback `ClaimTypes.NameIdentifier` |
| 7 | `GET /api/auth/me` còn TODO, trả dữ liệu từ claim có thể rỗng | Implement `IAuthService.GetCurrentUserAsync` đọc DB |
| 8 | Thiếu tài khoản Admin để test Admin MVC | `AdminAccountSeeder` seed từ `Seed:AdminUserName/AdminEmail/AdminPassword` (chỉ chạy khi có password; **không** hard-code trong migration) |
| 9 | Refresh token expiry hard-code 7 ngày | Dùng `JwtSettings.RefreshTokenExpiryDays` |
| 10 | Startup project thiếu `Microsoft.EntityFrameworkCore.Design` → `dotnet ef` fail | Thêm package vào `QLKTX.Api` |
| 11 | Không có ràng buộc duy nhất: trùng UserName/Email/Code; seed admin có thể nhân đôi | Migration `AddUniqueIndexes` với unique index lọc `"IsDeleted" = false` cho Users.UserName, Users.Email, Roles.Name, Areas.Code, RoomTypes.Code, Rooms(AreaId, RoomNumber), RegistrationPeriods.Code, InvoiceTypes.Code, SystemConfigs.Key; Docker chỉ seed admin ở service Admin |
| 12 | CI dùng .NET 8 SDK nhưng `QLKTX.slnx` cần SDK >= 9 | Workflow đổi sang SDK `10.0.x` + `DOTNET_ROLL_FORWARD=LatestMajor` |

Unit tests hiện có (`tests/QLKTX.UnitTests`): seed admin idempotent, register/login, sai mật khẩu, refresh rotate + chặn reuse, change password revoke token, revoke token, get current user, JWT claims/validate.

**Verified end-to-end trên PostgreSQL local (2026-12-02)**:
- `dotnet ef database update` → 20 bảng + seed Roles (3), RoomTypes (4), InvoiceTypes (7) + 9 unique index (lọc soft delete)
- API: `POST /api/auth/login` (admin/Admin@123) → token + role `Admin`; `GET /api/auth/me` đúng profile; sai mật khẩu → `INVALID_CREDENTIALS`; `POST /api/auth/register` + login sinh viên (role `SinhVien`); refresh rotate OK, dùng lại token cũ → `INVALID_REFRESH_TOKEN`; `/health`, `/health/ready`, `/health/live` → 200
- Admin MVC: form login (antiforgery + cookie + session) → 302 về `/`, dashboard 200

Lệnh chạy thật (dùng PostgreSQL local cổng 55432):
```bash
export ConnectionStrings__DefaultConnection="Host=localhost;Port=55432;Database=qlktx;Username=qlktx;Password=qlktx123"
export ASPNETCORE_ENVIRONMENT=Development
export DOTNET_ROLL_FORWARD=LatestMajor

dotnet ef database update --project src/QLKTX.Infrastructure/QLKTX.Infrastructure --startup-project src/QLKTX.Api/QLKTX.Api
dotnet run -c Release --project src/QLKTX.Api/QLKTX.Api --no-launch-profile --urls http://localhost:5024
dotnet run -c Release --project src/QLKTX.Admin/QLKTX.Admin --no-launch-profile --urls http://localhost:5140

# Student SPA (cổng 5173, Vite proxy /api + /hubs → :5024)
cd src/QLKTX.Student
npm install
npm run dev          # http://localhost:5173
npm run build        # tsc --noEmit + vite build (dist/)
```

> Cluster test tạo riêng tại `%LOCALAPPDATA%\qlktx-pg\data19` (cổng 55432, user `qlktx`/`qlktx123`, DB `qlktx`), không đụng service `postgresql-x64-19` (cổng 5432).
> Khởi động lại: `"C:\Program Files\PostgreSQL\19\bin\pg_ctl.exe" -D "%LOCALAPPDATA%\qlktx-pg\data19" -l "%LOCALAPPDATA%\qlktx-pg\pg19.log" -o "-p 55432 -c listen_addresses=localhost" start`

**Lưu ý môi trường**: máy dev chỉ có runtime .NET 10 → tool `dotnet-ef` và test host net8 cần đặt `DOTNET_ROLL_FORWARD=LatestMajor` khi chạy lệnh EF.

#### 🎯 Bước tiếp theo (Sprint 1 - Remaining)

1. **Database Migration & Seeding** - ✅ đã chạy `database update` + verify seed trên PostgreSQL local
   ```bash
   # Khi có PostgreSQL/Docker:
   cd src/QLKTX.Api/QLKTX.Api
   DOTNET_ROLL_FORWARD=LatestMajor dotnet ef database update --project ../../QLKTX.Infrastructure/QLKTX.Infrastructure
   ```
   - Seed Roles/RoomTypes/InvoiceTypes tự động qua migration
   - Admin seed qua `Seed:AdminPassword` (Development mặc định `admin` / `Admin@123`, production phải set env `Seed__AdminPassword`)

2. **Test Auth Flow (Local)** - ✅ đã test qua HTTP với API thật (login/me/register/refresh/health)
   - Khởi động PostgreSQL: `docker run -d --name qlktx-db -e POSTGRES_DB=qlktx -e POSTGRES_USER=qlktx -e POSTGRES_PASSWORD=qlktx123 -p 5432:5432 postgres:16`
   - Chạy API: `dotnet run --project src/QLKTX.Api/QLKTX.Api`
   - Test endpoints qua Swagger: `http://localhost:5000/swagger`
     - POST `/api/auth/register` → tạo user SinhVien
     - POST `/api/auth/login` → nhận access_token + refresh_token
     - POST `/api/auth/refresh` → rotate refresh token
     - POST `/api/auth/forgot-password` / `/reset-password`
     - GET `/health`, `/health/ready`, `/health/live`

3. **Test Admin MVC** - ✅ đã test login (cookie + session) và dashboard trên `http://localhost:5140`
   - Chạy Admin: `dotnet run --project src/QLKTX.Admin/QLKTX.Admin`
   - Truy cập `http://localhost:5140` (launchSettings) hoặc `http://localhost:3000` (Docker)
   - Login với Admin account (Development tự seed `admin` / `Admin@123` khi có `Seed:AdminPassword`)
   - Verify Dashboard hiển thị stats, Sidebar navigation hoạt động

4. **Docker Compose Integration Test** - ⛔ build OK, container không start được do Windows hỏng dịch vụ ảo hóa
   ```bash
   cd docker
   cp .env.example .env   # DB_PORT=15432 tránh đụng service Postgres 19 local
   docker compose up -d --build
   ```
   - ✅ Đã fix: thêm `.dockerignore` (loại `**/bin`, `**/obj`) — trước đó Docker copy `obj/project.assets.json` của Windows vào container gây lỗi `MSB4018: Unable to find fallback package folder 'C:\Program Files (x86)\...\NuGetPackages'`
   - ✅ Build thành công 2 image `docker-api:latest`, `docker-admin:latest`; đã nâng Docker Desktop lên 4.102.0 (build 247405)
   - ⛔ Container kẹt `Created`, backend log: `starting grpcfuse fileserver:listening on vsock:4099: A socket operation encountered a dead network`
   - Nguyên nhân gốc (Windows 11 26200 trên máy dev): servicing các feature ảo hóa bị kẹt — feature báo `Enabled` nhưng `vmcompute.exe`/`vmms.exe`/`vmwp.exe` không có trong System32, service `vmcompute` không tồn tại, Winsock thiếu provider vsock; `C:\Windows\WinSxS\pending.xml` và key `CBS\RebootPending` tồn tại qua nhiều lần reboot; CBS log: `Failed to commit CSI transaction ... package changes need to be pended` và `TI: ... RebootPending volatile key ... skip startup processing`
   - Đã thử: Docker Desktop 4.101 → 4.102, `DISM /Cleanup-Image /RevertPendingActions` + enable lại Hyper-V/VirtualMachinePlatform/HypervisorPlatform, xóa key RebootPending (bị ACL chặn kể cả take-ownership) → transaction vẫn không commit. Cần in-place repair install Windows hoặc máy khác
   - ✅ Đã verify bù **native** (không qua Docker): Postgres portable cổng 55432 + `dotnet run`
     - API `http://localhost:5024/health` → 200; `POST /api/auth/login` (`admin`/`Admin@123`) → trả JWT access + refresh token
     - Admin `http://localhost:5140` → redirect `/Account/Login`, form login 302 → Dashboard 200 (cookie auth OK)
   - ➡️ Khi Windows được repair: `cd docker && docker compose up -d`, rồi verify bên dưới
   - Verify khi chạy compose: Admin `localhost:3000`, API `localhost:5000/health`, Hangfire `localhost:5000/hangfire`, Nginx `https://localhost` (cần `-k` với cert tự ký)
   - Lưu ý: compose chạy `ASPNETCORE_ENVIRONMENT=Production` nên Swagger đang tắt; bật Swagger cả Production hoặc override env khi cần

5. **CI/CD Pipeline Validation** - ✅ đã chạy thật trên GitHub
   - Đã push repo `sangmarco/TDU_DMS` (nhánh `main`)
   - Run `47061935994` **pass toàn bộ**: `build-and-test` (build + unit test), `docker-build-api`, `docker-build-admin`, `deploy-staging`/`deploy-production` (hiện là placeholder `echo`, chưa deploy thật)
   - Docker images đã push lên `ghcr.io/sangmarco/tdu_dms/{api,admin}` (tag `main`, `latest`, sha)
   - Lần chạy đầu fail ở bước Setup .NET do `cache: true` thiếu `packages.lock.json` → đã bỏ cache và nâng `checkout@v5`/`setup-dotnet@v5

6. **Documentation Updates** - ✅ README + DEVELOPMENT.md + `docs/api/auth-endpoints.md` (endpoint auth, JWT claims, error codes, env config)

#### ⏭️ Sprint 2 Preparation (Sau khi Sprint 1 done)
- [x] Implement RoomModule: Area/RoomType/Room CRUD + Admin MVC UI
- [x] Occupancy tracking & Room status state machine (`RoomStatusTransitions`: Available→Occupied/Maintenance/Locked; Occupied/Maintenance/Locked→Available)
- [x] Admin pages: Area list/create/edit, RoomType list/create/edit, Room grid với filter
- [x] Dashboard stats: Tổng phòng, Trống, Đang ở, Bảo trì

---

## 🔗 Tài liệu tham khảo

- [System Design - DESIGN.md](docs/design/qlktx-dormitory-management/DESIGN.md)
- [Architecture Decision Records](docs/architecture/adr/)
- [API Specification](docs/api/openapi.yaml)
- [Database Schema](docs/architecture/database-schema.md)