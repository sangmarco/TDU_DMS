---
name: api-design
description: Thiết kế API RESTful cho QLKTX
metadata:
  type: reference
---

# Thiết Kế API - Website QLKTX TDU

## Nguyên Tắc Thiết Kế

| Quy Tắc | Mô Tả |
|---------|-------|
| **RESTful** | Resource-oriented, HTTP verbs đúng ngữ nghĩa |
| **Versioning** | URL path: `/api/v1/` |
| **Naming** | kebab-case cho URL, PascalCase cho JSON property |
| **Auth** | Bearer Token (JWT) + Cookie (Web MVC) |
| **Response** | Envelope chuẩn: `{ success, data, message, errors, meta }` |
| **Pagination** | Cursor-based hoặc Offset-based với `page`, `pageSize` |
| **Filtering** | Query params: `?field=value&field[op]=value` |
| **Sorting** | `?sort=field,-field` (dấu - = desc) |
| **Date Format** | ISO 8601: `YYYY-MM-DDTHH:mm:ss.fffZ` |
| **Error Codes** | RFC 7807 Problem Details |

---

## Response Envelope

### Success
```json
{
  "success": true,
  "data": { ... } | [ ... ],
  "message": "Thao tác thành công",
  "meta": {
    "page": 1,
    "pageSize": 20,
    "totalCount": 150,
    "totalPages": 8
  }
}
```

### Error (RFC 7807)
```json
{
  "success": false,
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Validation Failed",
  "status": 400,
  "detail": "Một hoặc nhiều trường không hợp lệ",
  "instance": "/api/v1/students",
  "errors": [
    { "field": "Email", "code": "InvalidFormat", "message": "Email không đúng định dạng" },
    { "field": "PhoneNumber", "code": "Required", "message": "Số điện thoại là bắt buộc" }
  ]
}
```

### HTTP Status Codes
| Code | Khi Nào Dùng |
|------|--------------|
| 200 | GET, PUT, PATCH thành công |
| 201 | POST tạo resource mới (return Location header) |
| 204 | DELETE thành công, không content |
| 400 | Validation error, bad request |
| 401 | Unauthorized (token hết hạn/không hợp lệ) |
| 403 | Forbidden (không đủ quyền) |
| 404 | Resource không tồn tại |
| 409 | Conflict (trùng unique, concurrency) |
| 422 | Unprocessable Entity (business rule violation) |
| 429 | Rate limited |
| 500 | Server error (logged với CorrelationId) |

---

## Authentication & Authorization

### JWT Token Claims
```json
{
  "sub": "123",
  "username": "SV001234",
  "email": "sv001234@student.tdu.edu.vn",
  "roles": ["SinhVien"],
  "permissions": ["student:read", "student:update-profile", "contract:read-own", "invoice:pay-own"],
  "studentId": 123,
  "iat": 1705300000,
  "exp": 1705386400
}
```

### Policy-Based Authorization (ASP.NET Core)
```csharp
// Startup.cs
services.AddAuthorization(options =>
{
    // Role-based
    options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
    options.AddPolicy("BQLOrAdmin", p => p.RequireRole("Admin", "BQL_KTX"));
    
    // Resource-based (Owner hoặc Admin/BQL)
    options.AddPolicy("OwnResourceOrBQL", p => 
        p.RequireAssertion(ctx => 
            ctx.User.IsInRole("Admin") || 
            ctx.User.IsInRole("BQL_KTX") || 
            ctx.User.FindFirst("sub")?.Value == resourceOwnerId));
    
    // Permission-based
    options.AddPolicy("CanManageRooms", p => p.RequireClaim("permission", "room:manage"));
    options.AddPolicy("CanApproveContract", p => p.RequireClaim("permission", "contract:approve"));
});
```

---

## API Endpoints

### Auth Module (`/api/v1/auth`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| POST | `/login` | Đăng nhập, trả về JWT + Refresh Token | Public |
| POST | `/register` | Đăng ký tài khoản SV | Public |
| POST | `/refresh` | Làm mới Access Token | Public (Refresh Token) |
| POST | `/logout` | Thu hồi Refresh Token | Authenticated |
| POST | `/forgot-password` | Gửi email reset mật khẩu | Public |
| POST | `/reset-password` | Đặt lại mật khẩu bằng token | Public |
| GET | `/me` | Thông tin user hiện tại | Authenticated |
| PUT | `/me/password` | Đổi mật khẩu | Authenticated |
| PUT | `/me/profile` | Cập nhật hồ sơ (avatar, phone) | Authenticated |

### Users - Admin/BQL (`/api/v1/users`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách user (paging, filter, sort) | AdminOnly |
| GET | `/{id}` | Chi tiết user | AdminOnly |
| POST | `/` | Tạo user (BQL/Admin) | AdminOnly |
| PUT | `/{id}` | Cập nhật user | AdminOnly |
| DELETE | `/{id}` | Xóa user (soft) | AdminOnly |
| PUT | `/{id}/activate` | Kích hoạt/Vô hiệu hóa | AdminOnly |
| PUT | `/{id}/roles` | Gán role | AdminOnly |
| GET | `/{id}/contracts` | Hợp đồng của SV | BQLOrAdmin \| OwnResourceOrBQL |
| GET | `/{id}/invoices` | Hóa đơn của SV | BQLOrAdmin \| OwnResourceOrBQL |
| GET | `/{id}/requests` | Yêu cầu sửa chữa của SV | BQLOrAdmin \| OwnResourceOrBQL |

### Students (`/api/v1/students`) - Alias cho Users với Role=SinhVien

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách SV (filter: khoa, lớp, khu, phòng) | BQLOrAdmin |
| GET | `/{id}` | Hồ sơ chi tiết SV | BQLOrAdmin \| OwnResourceOrBQL |
| POST | `/import` | Import Excel danh sách SV | AdminOnly |
| GET | `/export` | Export Excel/PDF | BQLOrAdmin |
| GET | `/{id}/room-history` | Lịch sử ở phòng | BQLOrAdmin \| OwnResourceOrBQL |

### Areas (`/api/v1/areas`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách khu | BQLOrAdmin |
| GET | `/{id}` | Chi tiết khu + thống kê phòng | BQLOrAdmin |
| POST | `/` | Tạo khu | AdminOnly |
| PUT | `/{id}` | Cập nhật khu | AdminOnly |
| DELETE | `/{id}` | Xóa khu (nếu không có phòng) | AdminOnly |
| GET | `/{id}/rooms` | Danh sách phòng trong khu | BQLOrAdmin |
| GET | `/{id}/occupancy` | Tỷ lệ lấp đầy khu | BQLOrAdmin |

### Room Types (`/api/v1/room-types`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách loại phòng | BQLOrAdmin |
| GET | `/{id}` | Chi tiết loại phòng | BQLOrAdmin |
| POST | `/` | Tạo loại phòng | AdminOnly |
| PUT | `/{id}` | Cập nhật loại phòng | AdminOnly |
| DELETE | `/{id}` | Xóa loại phòng | AdminOnly |

### Rooms (`/api/v1/rooms`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách phòng (filter: khu, loại, trạng thái, tầng) | BQLOrAdmin |
| GET | `/map` | Sơ đồ phòng theo khu/tầng (cho UI visual) | BQLOrAdmin |
| GET | `/{id}` | Chi tiết phòng + thiết bị + hợp đồng hiện tại | BQLOrAdmin |
| POST | `/` | Tạo phòng | AdminOnly |
| PUT | `/{id}` | Cập nhật phòng | AdminOnly |
| PATCH | `/{id}/status` | Cập nhật trạng thái (Available/Occupied/Maintenance/Locked) | BQLOrAdmin |
| DELETE | `/{id}` | Xóa phòng | AdminOnly |
| GET | `/{id}/devices` | Danh sách thiết bị phòng | BQLOrAdmin |
| POST | `/{id}/devices` | Thêm thiết bị | AdminOnly |
| PUT | `/{id}/devices/{deviceId}` | Cập nhật thiết bị | AdminOnly |
| DELETE | `/{id}/devices/{deviceId}` | Xóa thiết bị | AdminOnly |

**Query Params cho GET `/rooms`:**
```
?areaId=1&roomTypeId=2&status=Available&floor=1&page=1&pageSize=20&sort=-createdAt
```

### Registration Periods (`/api/v1/registration-periods`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách kỳ đăng ký | BQLOrAdmin |
| GET | `/current` | Kỳ hiện tại (đang mở) | Authenticated |
| GET | `/{id}` | Chi tiết kỳ + quy tắc ưu tiên | BQLOrAdmin |
| POST | `/` | Tạo kỳ đăng ký | AdminOnly |
| PUT | `/{id}` | Cập nhật kỳ | AdminOnly |
| DELETE | `/{id}` | Xóa kỳ (chưa có đăng ký) | AdminOnly |

### Registrations (`/api/v1/registrations`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách đăng ký (filter: kỳ, trạng thái, khu) | BQLOrAdmin |
| GET | `/my` | Đăng ký của SV hiện tại | SinhVien |
| GET | `/{id}` | Chi tiết đăng ký | BQLOrAdmin \| OwnResourceOrBQL |
| POST | `/` | SV tạo đăng ký mới | SinhVien |
| PUT | `/{id}` | SV cập nhật đăng ký (chỉ khi Pending) | SinhVien (Own) |
| POST | `/{id}/submit` | SV nộp đăng ký (Pending → Submitted) | SinhVien (Own) |
| POST | `/{id}/approve` | BQL duyệt + phân phòng | BQLOrAdmin (CanApproveContract) |
| POST | `/{id}/reject` | BQL từ chối | BQLOrAdmin (CanApproveContract) |
| POST | `/{id}/cancel` | SV hủy đăng ký | SinhVien (Own) |
| POST | `/{id}/assign-room` | BQL phân phòng thủ công | BQLOrAdmin (CanManageRooms) |

### Contracts (`/api/v1/contracts`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách hợp đồng (filter: kỳ, trạng thái, khu, phòng) | BQLOrAdmin |
| GET | `/my` | Hợp đồng của SV hiện tại | SinhVien |
| GET | `/{id}` | Chi tiết hợp đồng | BQLOrAdmin \| OwnResourceOrBQL |
| GET | `/{id}/pdf` | Download PDF hợp đồng | BQLOrAdmin \| OwnResourceOrBQL |
| POST | `/` | Tạo hợp đồng từ đăng ký đã duyệt | BQLOrAdmin (CanApproveContract) |
| POST | `/{id}/sign` | SV ký điện tử | SinhVien (Own) |
| POST | `/{id}/renew` | Gia hạn hợp đồng | BQLOrAdmin |
| POST | `/{id}/terminate` | Chấm dứt hợp đồng sớm | BQLOrAdmin |
| GET | `/expiring` | Hợp đồng sắp hết hạn (30 ngày) | BQLOrAdmin |

### Invoice Types (`/api/v1/invoice-types`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách loại hóa đơn | BQLOrAdmin |
| GET | `/{id}` | Chi tiết | BQLOrAdmin |
| POST | `/` | Tạo loại hóa đơn | AdminOnly |
| PUT | `/{id}` | Cập nhật | AdminOnly |
| DELETE | `/{id}` | Xóa | AdminOnly |

### Invoices (`/api/v1/invoices`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách hóa đơn (filter: SV, phòng, loại, trạng thái, kỳ, tháng) | BQLOrAdmin |
| GET | `/my` | Hóa đơn của SV hiện tại | SinhVien |
| GET | `/{id}` | Chi tiết hóa đơn + chi tiết điện/nước | BQLOrAdmin \| OwnResourceOrBQL |
| GET | `/{id}/receipt` | Biên lai thanh toán PDF | BQLOrAdmin \| OwnResourceOrBQL |
| POST | `/` | Tạo hóa đơn thủ công | BQLOrAdmin |
| POST | `/generate-monthly` | Tạo hàng loạt hóa đơn định kỳ (Scheduler) | AdminOnly (System) |
| POST | `/{id}/record-meter` | Ghi chỉ số điện/nước | BQLOrAdmin |
| POST | `/{id}/pay` | Thanh toán (tạo order VNPAY/MoMo) | SinhVien (Own) \| BQLOrAdmin |
| POST | `/{id}/confirm-payment` | Xác nhận thanh toán (IPN callback / BQL manual) | BQLOrAdmin \| System (VNPAY IPN) |
| POST | `/{id}/cancel` | Hủy hóa đơn | BQLOrAdmin |
| GET | `/overdue` | Hóa đơn quá hạn | BQLOrAdmin |
| GET | `/statistics` | Thống kê thu/chi, công nợ | BQLOrAdmin |

**Payment Request Body:**
```json
{
  "amount": 1500000,
  "paymentMethod": "VNPAY",  // VNPAY, MoMo, BankTransfer, Cash
  "returnUrl": "https://ktx.thanhdong.edu.vn/student/invoices"
}
```

**VNPAY IPN Callback:** `POST /api/v1/invoices/vnpay-ipn` (Public, validate checksum)

### Maintenance Requests (`/api/v1/maintenance-requests`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách yêu cầu (filter: trạng thái, phòng, ưu tiên, người xử lý) | BQLOrAdmin |
| GET | `/my` | Yêu cầu của SV hiện tại | SinhVien |
| GET | `/{id}` | Chi tiết yêu cầu + lịch sử cập nhật | BQLOrAdmin \| OwnResourceOrBQL |
| POST | `/` | SV tạo yêu cầu mới | SinhVien |
| PUT | `/{id}` | SV cập nhật (chỉ khi Submitted) | SinhVien (Own) |
| POST | `/{id}/assign` | BQL phân công xử lý | BQLOrAdmin |
| POST | `/{id}/start` | Bắt đầu xử lý | AssignedUser |
| POST | `/{id}/complete` | Hoàn thành + upload ảnh | AssignedUser |
| POST | `/{id}/cancel` | Hủy yêu cầu | SinhVien (Own) \| BQLOrAdmin |
| POST | `/{id}/rate` | SV đánh giá sau hoàn thành | SinhVien (Own) |

### Notifications (`/api/v1/notifications`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Danh sách thông báo (paging, filter read/unread) | Authenticated |
| GET | `/unread-count` | Số lượng chưa đọc | Authenticated |
| PUT | `/{id}/read` | Đánh dấu đã đọc | Authenticated (Own) |
| PUT | `/read-all` | Đánh dấu tất cả đã đọc | Authenticated |
| POST | `/` | Tạo thông báo (Admin/BQL) | BQLOrAdmin |
| POST | `/broadcast` | Gửi đến tất cả / theo role / theo khu | AdminOnly |

**SignalR Hub:** `/hubs/notifications` - Real-time push

### Reports (`/api/v1/reports`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/dashboard` | Dashboard tổng quan (cards, charts) | BQLOrAdmin |
| GET | `/occupancy` | Báo cáo lấp đầy phòng | BQLOrAdmin |
| GET | `/revenue` | Báo cáo doanh thu | BQLOrAdmin |
| GET | `/debt` | Báo cáo công nợ | BQLOrAdmin |
| GET | `/maintenance` | Báo cáo sửa chữa | BQLOrAdmin |
| GET | `/students` | Báo cáo sinh viên | BQLOrAdmin |
| GET | `/export/{type}` | Export Excel/PDF (type: occupancy, revenue, debt, students) | BQLOrAdmin |

### System Config (`/api/v1/config`)

| Method | Endpoint | Mô Tả | Policy |
|--------|----------|-------|--------|
| GET | `/` | Cấu hình public (site name, version, features) | Public |
| GET | `/admin` | Tất cả cấu hình (include secrets masked) | AdminOnly |
| PUT | `/admin/{key}` | Cập nhật cấu hình | AdminOnly |

---

## DTO Examples

### Student Registration Request
```json
POST /api/v1/registrations
{
  "registrationPeriodId": 3,
  "preferredAreaId": 1,
  "preferredAreaId2": 2,
  "preferredRoomTypeId": 2,
  "preferredFloor": 2,
  "notes": "Muốn ở gần bạn thân SV001235"
}
```

### Contract Response
```json
GET /api/v1/contracts/45
{
  "success": true,
  "data": {
    "id": 45,
    "contractCode": "HD-2024-0045",
    "student": { "id": 123, "studentCode": "SV001234", "fullName": "Nguyễn Văn An" },
    "room": { "id": 101, "roomNumber": "A-101", "area": { "id": 1, "name": "Khu A" }, "roomType": { "name": "Phòng đôi" } },
    "registrationPeriod": { "id": 3, "name": "Học kỳ 1 2024" },
    "startDate": "2024-08-01",
    "endDate": "2025-01-15",
    "monthlyRent": 1000000,
    "depositAmount": 2000000,
    "status": "Active",
    "signedAt": "2024-07-20T10:30:00Z",
    "contractFileUrl": "/files/contracts/HD-2024-0045.pdf"
  }
}
```

### Invoice with Meter Details
```json
GET /api/v1/invoices/789
{
  "success": true,
  "data": {
    "id": 789,
    "invoiceCode": "INV-2024-0123",
    "student": { "id": 123, "studentCode": "SV001234", "fullName": "Nguyễn Văn An" },
    "room": { "id": 101, "roomNumber": "A-101" },
    "invoiceType": { "id": 2, "code": "ELECTRICITY", "name": "Tiền điện", "unit": "kWh" },
    "billingMonth": "2024-01",
    "amount": 350000,
    "paidAmount": 0,
    "status": "Unpaid",
    "dueDate": "2024-02-10",
    "details": [
      { "description": "Chỉ số điện", "quantity": 100, "unitPrice": 3500, "amount": 350000, "oldIndex": 1500, "newIndex": 1600, "recordedAt": "2024-02-01T08:00:00Z" }
    ]
  }
}
```

---

## Rate Limiting

| Endpoint Group | Limit | Window |
|----------------|-------|--------|
| Auth (login, register, forgot) | 10 req | 1 phút / IP |
| Auth (refresh) | 30 req | 1 phút / User |
| API General | 100 req | 1 phút / User |
| Payment (VNPAY create) | 5 req | 1 phút / User |
| File Upload | 20 req | 1 phút / User |
| Export Report | 5 req | 1 giờ / User |

---

## API Versioning Strategy

```
v1 - Current (ASP.NET MVC 5 / Web API 2)
v2 - Future (ASP.NET Core 8+ Minimal APIs)

Migration: Run v1 & v2 parallel 6 months, then deprecate v1
```

---

## Swagger/OpenAPI

```yaml
# swagger.yaml key config
openapi: 3.0.1
info:
  title: QLKTX TDU API
  version: 1.0.0
  description: API cho Website Quản Lý Ký Túc Xá Trường ĐH Thành Đông
servers:
  - url: https://ktx.thanhdong.edu.vn/api/v1
    description: Production
  - url: https://staging-ktx.thanhdong.edu.vn/api/v1
    description: Staging
security:
  - BearerAuth: []
  - CookieAuth: []
components:
  securitySchemes:
    BearerAuth:
      type: http
      scheme: bearer
      bearerFormat: JWT
    CookieAuth:
      type: apiKey
      in: cookie
      name: .AspNetCore.Identity.Application
```

---

## Liên Kết
- [[project-overview]] - Tổng quan
- [[tech-stack]] - ASP.NET MVC 5 Web API
- [[database-design]] - Entity mapping
- [[actors-use-cases]] - UC mapping to endpoints
- [[deployment-plan]] - Health check endpoint