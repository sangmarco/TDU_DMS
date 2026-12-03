---
name: database-design
description: Thiết kế cơ sở dữ liệu chi tiết cho QLKTX
metadata:
  type: reference
---

# Thiết Kế Cơ Sở Dữ Liệu - Website QLKTX TDU

## Quy Ước Đặt Tên
- **Table**: PascalCase, số nhiều (Users, Rooms, Contracts)
- **Column**: PascalCase (UserId, RoomNumber, CreatedAt)
- **PK**: Id (int, Identity) hoặc [Table]Id
- **FK**: [RefTable]Id (RoomId, UserId)
- **Index**: IX_[Table]_[Columns]
- **Soft Delete**: IsDeleted (bit), DeletedAt (datetime2 nullable)

---

## Sơ Đồ ERD (Mermaid)

```mermaid
erDiagram
    USERS ||--o{ ROOMS : manages
    USERS ||--o{ CONTRACTS : "admin/bql creates"
    USERS ||--o{ CONTRACTS : "student signs"
    USERS ||--o{ INVOICES : "bql creates"
    USERS ||--o{ INVOICES : "student pays"
    USERS ||--o{ MAINTENANCE_REQUESTS : "student creates"
    USERS ||--o{ MAINTENANCE_REQUESTS : "bql assigns"
    USERS ||--o{ NOTIFICATIONS : receives
    AREAS ||--o{ ROOMS : contains
    ROOM_TYPES ||--o{ ROOMS : categorizes
    ROOMS ||--o{ ROOM_DEVICES : has
    ROOMS ||--o{ CONTRACTS : "assigned to"
    ROOMS ||--o{ INVOICES : "billed for"
    CONTRACTS ||--o{ INVOICES : generates
    INVOICE_TYPES ||--o{ INVOICES : categorizes
    REGISTRATION_PERIODS ||--o{ CONTRACTS : "defines term"
    MAINTENANCE_REQUESTS ||--o{ MAINTENANCE_UPDATES : tracks
```

---

## Chi Tiết Các Bảng

### 1. Users & Authentication

#### **Users** (Người dùng hệ thống)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK, Identity(1,1) | Khóa chính |
| UserName | nvarchar(50) | Unique, Not Null | Tên đăng nhập (MSV cho SV, email cho BQL/Admin) |
| Email | nvarchar(100) | Unique, Not Null | Email liên hệ |
| PasswordHash | nvarchar(256) | Not Null | Hash BCrypt/PBKDF2 |
| FullName | nvarchar(100) | Not Null | Họ tên đầy đủ |
| PhoneNumber | nvarchar(20) | Null | SĐT |
| RoleId | int | FK, Not Null | Vai trò (1=Admin, 2=BQL, 3=SV) |
| StudentCode | nvarchar(20) | Unique, Null | MSV (chỉ SV) |
| Department | nvarchar(100) | Null | Khoa/Phòng ban |
| ClassName | nvarchar(50) | Null | Lớp (chỉ SV) |
| AvatarUrl | nvarchar(500) | Null | Đường dẫn ảnh đại diện |
| IsActive | bit | Default 1 | Trạng thái hoạt động |
| IsEmailConfirmed | bit | Default 0 | Đã xác thực email |
| LastLoginAt | datetime2 | Null | Lần đăng nhập cuối |
| CreatedAt | datetime2 | Default GETDATE() | Ngày tạo |
| UpdatedAt | datetime2 | Null | Ngày cập nhật |
| CreatedBy | int | FK Users.Id | Người tạo |
| IsDeleted | bit | Default 0 | Soft delete |
| DeletedAt | datetime2 | Null | Ngày xóa |

#### **Roles** (Vai trò)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | 1=Admin, 2=BQL_KTX, 3=SinhVien |
| Name | nvarchar(50) | Unique | Admin, BQL_KTX, SinhVien |
| Description | nvarchar(200) | | Mô tả |
| Permissions | nvarchar(max) | | JSON permissions (Policy-based) |

#### **UserTokens** (Refresh token, Reset password token)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| UserId | int | FK Users.Id | |
| Token | nvarchar(500) | Unique | JWT refresh / Reset token hash |
| TokenType | nvarchar(20) | | RefreshToken, PasswordReset, EmailConfirm |
| ExpiresAt | datetime2 | | Hết hạn |
| IsRevoked | bit | Default 0 | Đã thu hồi |
| CreatedAt | datetime2 | Default GETDATE() | |

---

### 2. Quản Lý Khu & Phòng

#### **Areas** (Khu nhà)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| Code | nvarchar(10) | Unique | A, B, C, D... |
| Name | nvarchar(100) | | Khu A - Nam, Khu B - Nữ |
| Description | nvarchar(500) | | Mô tả |
| ManagerId | int | FK Users.Id | Người quản lý khu (BQL) |
| IsActive | bit | Default 1 | |
| SortOrder | int | Default 0 | Thứ tự hiển thị |
| CreatedAt | datetime2 | Default GETDATE() | |

#### **RoomTypes** (Loại phòng)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| Code | nvarchar(20) | Unique | SINGLE, DOUBLE, QUAD, VIP |
| Name | nvarchar(50) | | Đơn, Đôi, 4 người, VIP |
| Capacity | int | | Sức chứa (1, 2, 4...) |
| BasePrice | decimal(18,2) | | Giá cơ bản/tháng |
| Description | nvarchar(500) | | Mô tả tiện nghi |
| IsActive | bit | Default 1 | |

#### **Rooms** (Phòng)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| AreaId | int | FK Areas.Id, Not Null | Khu |
| RoomTypeId | int | FK RoomTypes.Id, Not Null | Loại phòng |
| RoomNumber | nvarchar(20) | Unique | 101, 102, 201... |
| Floor | int | | Tầng |
| Capacity | int | | Sức chứa thực tế (có thể khác RoomType) |
| CurrentOccupancy | int | Default 0 | Số SV hiện tại |
| Status | nvarchar(20) | Default 'Available' | Available, Occupied, Maintenance, Locked |
| PricePerMonth | decimal(18,2) | | Giá phòng/tháng (override RoomType) |
| Description | nvarchar(500) | | Ghi chú |
| IsActive | bit | Default 1 | |
| CreatedAt | datetime2 | Default GETDATE() | |
| UpdatedAt | datetime2 | Null | |

#### **RoomDevices** (Thiết bị trong phòng)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| RoomId | int | FK Rooms.Id, Not Null | |
| DeviceName | nvarchar(100) | | Điều hòa, Tủ lạnh, Bàn, Giường, Wifi Router |
| DeviceCode | nvarchar(50) | | Mã tài sản |
| Quantity | int | Default 1 | Số lượng |
| Condition | nvarchar(20) | Default 'Good' | Good, Damaged, Missing, Repaired |
| PurchaseDate | date | Null | Ngày mua |
| WarrantyExpiry | date | Null | Hết bảo hành |
| Notes | nvarchar(500) | | Ghi chú |
| LastCheckedAt | datetime2 | Null | Lần kiểm tra cuối |
| CreatedAt | datetime2 | Default GETDATE() | |

---

### 3. Đăng Ký & Hợp Đồng

#### **RegistrationPeriods** (Kỳ đăng ký)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| Code | nvarchar(20) | Unique | HK1_2024, SUMMER_2024, HK2_2024 |
| Name | nvarchar(100) | | Học kỳ 1 năm 2024 |
| StartDate | date | | Mở đăng ký |
| EndDate | date | | Đóng đăng ký |
| MoveInDate | date | | Ngày nhận phòng |
| MoveOutDate | date | | Ngày trả phòng |
| MaxRegistrationsPerStudent | int | Default 1 | |
| PriorityRules | nvarchar(max) | | JSON: ưu tiên SV xa, khuyết tật, học bổng |
| IsActive | bit | Default 1 | |
| CreatedAt | datetime2 | Default GETDATE() | |

#### **Registrations** (Đăng ký phòng của SV)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| StudentId | int | FK Users.Id, Not Null | SV đăng ký |
| RegistrationPeriodId | int | FK RegistrationPeriods.Id, Not Null | Kỳ đăng ký |
| PreferredAreaId | int | FK Areas.Id, Null | Khu ưu tiên 1 |
| PreferredAreaId2 | int | FK Areas.Id, Null | Khu ưu tiên 2 |
| PreferredRoomTypeId | int | FK RoomTypes.Id, Null | Loại phòng ưu tiên |
| PreferredFloor | int | Null | Tầng mong muốn |
| Status | nvarchar(20) | Default 'Pending' | Pending, Approved, Rejected, Cancelled, Expired |
| AssignedRoomId | int | FK Rooms.Id, Null | Phòng được phân (sau duyệt) |
| ReviewedBy | int | FK Users.Id, Null | BQL duyệt |
| ReviewedAt | datetime2 | Null | Thời gian duyệt |
| RejectionReason | nvarchar(500) | Null | Lý do từ chối |
| Notes | nvarchar(500) | | Ghi chú SV |
| CreatedAt | datetime2 | Default GETDATE() | |
| UpdatedAt | datetime2 | Null | |

#### **Contracts** (Hợp đồng thuê phòng)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| ContractCode | nvarchar(30) | Unique | HD-2024-0001 |
| RegistrationId | int | FK Registrations.Id, Unique | 1-1 với đăng ký đã duyệt |
| StudentId | int | FK Users.Id, Not Null | SV thuê |
| RoomId | int | FK Rooms.Id, Not Null | Phòng thuê |
| RegistrationPeriodId | int | FK RegistrationPeriods.Id, Not Null | Kỳ áp dụng |
| StartDate | date | Not Null | Ngày bắt đầu |
| EndDate | date | Not Null | Ngày kết thúc |
| MonthlyRent | decimal(18,2) | Not Null | Tiền phòng/tháng |
| DepositAmount | decimal(18,2) | Default 0 | Tiền đặt cọc |
| Status | nvarchar(20) | Default 'Draft' | Draft, Active, Expired, Terminated, Renewed |
| SignedAt | datetime2 | Null | Thời gian ký (SV) |
| ApprovedBy | int | FK Users.Id, Null | BQL phê duyệt |
| ApprovedAt | datetime2 | Null | |
| TerminatedAt | datetime2 | Null | Ngày chấm dứt sớm |
| TerminationReason | nvarchar(500) | Null | Lý do chấm dứt |
| ContractFileUrl | nvarchar(500) | Null | File PDF hợp đồng ký |
| CreatedAt | datetime2 | Default GETDATE() | |
| UpdatedAt | datetime2 | Null | |

---

### 4. Hóa Đơn & Thanh Toán

#### **InvoiceTypes** (Loại hóa đơn)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| Code | nvarchar(20) | Unique | ROOM_FEE, ELECTRICITY, WATER, INTERNET, SERVICE, PENALTY, DEPOSIT |
| Name | nvarchar(100) | | Phí phòng, Tiền điện, Tiền nước... |
| Unit | nvarchar(20) | | Tháng, kWh, m³, Lần |
| DefaultPrice | decimal(18,2) | Default 0 | Giá mặc định (nếu cố định) |
| IsRecurring | bit | Default 0 | Tự động tạo hàng kỳ |
| SortOrder | int | Default 0 | |

#### **Invoices** (Hóa đơn)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| InvoiceCode | nvarchar(30) | Unique | INV-2024-00001 |
| StudentId | int | FK Users.Id, Not Null | SV phải thanh toán |
| RoomId | int | FK Rooms.Id, Null | Phòng liên quan |
| ContractId | int | FK Contracts.Id, Null | Hợp đồng liên quan |
| InvoiceTypeId | int | FK InvoiceTypes.Id, Not Null | Loại HD |
| RegistrationPeriodId | int | FK RegistrationPeriods.Id, Null | Kỳ thanh toán |
| BillingMonth | nvarchar(7) | | 2024-01 (YYYY-MM) |
| Amount | decimal(18,2) | Not Null | Số tiền |
| PaidAmount | decimal(18,2) | Default 0 | Đã thanh toán |
| Status | nvarchar(20) | Default 'Unpaid' | Unpaid, Partial, Paid, Overdue, Cancelled |
| DueDate | date | Not Null | Hạn thanh toán |
| PaidAt | datetime2 | Null | Thời gian thanh toán |
| PaymentMethod | nvarchar(20) | Null | Cash, BankTransfer, VNPAY, MoMo, QRCode |
| TransactionId | nvarchar(100) | Null | Mã giao dịch ngân hàng/VNPAY |
| Notes | nvarchar(500) | | Ghi chú |
| CreatedBy | int | FK Users.Id | Người tạo (BQL/System) |
| CreatedAt | datetime2 | Default GETDATE() | |
| UpdatedAt | datetime2 | Null | |

#### **InvoiceDetails** (Chi tiết hóa đơn - cho điện/nước)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| InvoiceId | int | FK Invoices.Id, Not Null | |
| Description | nvarchar(200) | | Chỉ số cũ, chỉ số mới, đơn giá |
| Quantity | decimal(10,2) | | Số lượng (kWh, m³) |
| UnitPrice | decimal(18,2) | | Đơn giá |
| Amount | decimal(18,2) | | Thành tiền |
| OldIndex | decimal(10,2) | Null | Chỉ số cũ (điện/nước) |
| NewIndex | decimal(10,2) | Null | Chỉ số mới |
| RecordedAt | datetime2 | | Thời gian ghi chỉ số |
| RecordedBy | int | FK Users.Id | Người ghi (BQL/SV) |

---

### 5. Yêu Cầu Sửa Chữa & Hỗ Trợ

#### **MaintenanceRequests** (Yêu cầu sửa chữa)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| RequestCode | nvarchar(30) | Unique | REQ-2024-0001 |
| StudentId | int | FK Users.Id, Not Null | SV gửi yêu cầu |
| RoomId | int | FK Rooms.Id, Not Null | Phòng liên quan |
| Title | nvarchar(200) | Not Null | Tiêu đề: "Điều hòa không mát", "Vòi nước rò rỉ" |
| Description | nvarchar(1000) | | Mô tả chi tiết |
| Priority | nvarchar(20) | Default 'Normal' | Low, Normal, High, Urgent |
| Category | nvarchar(50) | | Electrical, Plumbing, Furniture, Internet, AC, Other |
| Status | nvarchar(20) | Default 'Submitted' | Submitted, Assigned, InProgress, Completed, Cancelled, Rejected |
| AssignedTo | int | FK Users.Id, Null | Người xử lý (BQL/Team bảo trì) |
| EstimatedCost | decimal(18,2) | Null | Chi phí dự kiến |
| ActualCost | decimal(18,2) | Null | Chi phí thực tế |
| StartedAt | datetime2 | Null | Bắt đầu xử lý |
| CompletedAt | datetime2 | Null | Hoàn thành |
| RejectionReason | nvarchar(500) | Null | Lý do từ chối |
| StudentRating | tinyint | Null | 1-5 sao (sau hoàn thành) |
| StudentFeedback | nvarchar(500) | Null | Nhận xét SV |
| CreatedAt | datetime2 | Default GETDATE() | |
| UpdatedAt | datetime2 | Null | |

#### **MaintenanceUpdates** (Cập nhật tiến độ)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| RequestId | int | FK MaintenanceRequests.Id, Not Null | |
| UpdatedBy | int | FK Users.Id, Not Null | Người cập nhật |
| Status | nvarchar(20) | | Assigned, InProgress, WaitingParts, Completed |
| Description | nvarchar(500) | | Mô tả công việc đã làm |
| ImageUrls | nvarchar(max) | | JSON array URLs ảnh trước/sau |
| CreatedAt | datetime2 | Default GETDATE() | |

---

### 6. Thông Báo & Hệ Thống

#### **Notifications** (Thông báo)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| Title | nvarchar(200) | Not Null | Tiêu đề |
| Content | nvarchar(max) | Not Null | Nội dung (HTML) |
| Type | nvarchar(20) | | Info, Warning, Success, Error, Announcement |
| TargetType | nvarchar(20) | | All, Role, Area, Room, User |
| TargetId | int | Null | RoleId/AreaId/RoomId/UserId tùy TargetType |
| SentBy | int | FK Users.Id, Null | Người gửi (Admin/BQL/System) |
| IsRead | bit | Default 0 | Đã đọc (per user - cần bảng trung gian) |
| SentAt | datetime2 | Default GETDATE() | |
| ExpiresAt | datetime2 | Null | Hết hạn hiển thị |
| ActionUrl | nvarchar(500) | Null | Link bấm vào (ví dụ: /invoices/123) |

#### **UserNotifications** (Trạng thái đọc của từng user)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| NotificationId | int | FK Notifications.Id, Not Null | |
| UserId | int | FK Users.Id, Not Null | |
| IsRead | bit | Default 0 | |
| ReadAt | datetime2 | Null | |
| UNIQUE(NotificationId, UserId) | | | |

#### **SystemConfigs** (Cấu hình hệ thống)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | int | PK | |
| Key | nvarchar(100) | Unique | SiteName, SmtpHost, VnpayTmnCode, MaxFileSize... |
| Value | nvarchar(max) | | Giá trị (JSON cho config phức tạp) |
| DataType | nvarchar(20) | | String, Int, Bool, Json, Encrypted |
| Description | nvarchar(500) | | Mô tả |
| IsPublic | bit | Default 0 | Client có đọc được không |
| UpdatedAt | datetime2 | Null | |
| UpdatedBy | int | FK Users.Id | |

#### **AuditLogs** (Nhật ký hệ thống)
| Column | Type | Constraints | Mô Tả |
|--------|------|-------------|-------|
| Id | bigint | PK, Identity | |
| UserId | int | FK Users.Id, Null | User thực hiện (null = system) |
| Action | nvarchar(50) | | Create, Update, Delete, Login, Export, Approve, Reject |
| EntityType | nvarchar(100) | | Users, Rooms, Contracts, Invoices... |
| EntityId | int | | ID bản ghi bị tác động |
| OldValues | nvarchar(max) | | JSON giá trị cũ |
| NewValues | nvarchar(max) | | JSON giá trị mới |
| IpAddress | nvarchar(45) | | IPv4/IPv6 |
| UserAgent | nvarchar(500) | | Browser info |
| CorrelationId | uniqueidentifier | | Group related actions |
| CreatedAt | datetime2 | Default GETDATE() | |

---

### 7. Báo Cáo & Thống Kê (Views/Materialized)

#### **View: v_RoomOccupancy** (Tỷ lệ lấp đầy phòng)
```sql
SELECT 
    a.Code AS AreaCode, a.Name AS AreaName,
    rt.Code AS RoomTypeCode, rt.Name AS RoomTypeName,
    COUNT(r.Id) AS TotalRooms,
    SUM(CASE WHEN r.Status = 'Occupied' THEN 1 ELSE 0 END) AS OccupiedRooms,
    SUM(CASE WHEN r.Status = 'Available' THEN 1 ELSE 0 END) AS AvailableRooms,
    SUM(CASE WHEN r.Status = 'Maintenance' THEN 1 ELSE 0 END) AS MaintenanceRooms,
    CAST(SUM(CASE WHEN r.Status = 'Occupied' THEN 1 ELSE 0 END) * 100.0 / COUNT(r.Id) AS DECIMAL(5,2)) AS OccupancyRate
FROM Rooms r
JOIN Areas a ON r.AreaId = a.Id
JOIN RoomTypes rt ON r.RoomTypeId = rt.Id
WHERE r.IsActive = 1 AND a.IsActive = 1
GROUP BY a.Code, a.Name, rt.Code, rt.Name
```

#### **View: v_StudentDebt** (Công nợ sinh viên)
```sql
SELECT 
    u.Id AS StudentId, u.StudentCode, u.FullName, u.Email, u.PhoneNumber,
    r.RoomNumber, a.Name AS AreaName,
    SUM(CASE WHEN i.Status IN ('Unpaid','Partial','Overdue') THEN i.Amount - i.PaidAmount ELSE 0 END) AS TotalDebt,
    COUNT(CASE WHEN i.Status IN ('Unpaid','Partial','Overdue') THEN 1 END) AS UnpaidInvoiceCount,
    MAX(CASE WHEN i.Status IN ('Unpaid','Partial','Overdue') THEN i.DueDate END) AS OldestDueDate
FROM Users u
LEFT JOIN Contracts c ON u.Id = c.StudentId AND c.Status = 'Active'
LEFT JOIN Rooms r ON c.RoomId = r.Id
LEFT JOIN Areas a ON r.AreaId = a.Id
LEFT JOIN Invoices i ON u.Id = i.StudentId
WHERE u.RoleId = 3 AND u.IsActive = 1
GROUP BY u.Id, u.StudentCode, u.FullName, u.Email, u.PhoneNumber, r.RoomNumber, a.Name
```

---

## Indexes Khuyến Nghị

```sql
-- Users
CREATE INDEX IX_Users_RoleId_IsActive ON Users(RoleId, IsActive);
CREATE INDEX IX_Users_StudentCode ON Users(StudentCode) WHERE StudentCode IS NOT NULL;

-- Rooms
CREATE INDEX IX_Rooms_AreaId_Status ON Rooms(AreaId, Status);
CREATE INDEX IX_Rooms_RoomTypeId_Status ON Rooms(RoomTypeId, Status);
CREATE UNIQUE INDEX UX_Rooms_RoomNumber ON Rooms(RoomNumber) WHERE IsActive = 1;

-- Registrations
CREATE INDEX IX_Registrations_StudentId_PeriodId ON Registrations(StudentId, RegistrationPeriodId);
CREATE INDEX IX_Registrations_PeriodId_Status ON Registrations(RegistrationPeriodId, Status);
CREATE INDEX IX_Registrations_AssignedRoomId ON Registrations(AssignedRoomId) WHERE AssignedRoomId IS NOT NULL;

-- Contracts
CREATE INDEX IX_Contracts_StudentId_Status ON Contracts(StudentId, Status);
CREATE INDEX IX_Contracts_RoomId_Status ON Contracts(RoomId, Status);
CREATE INDEX IX_Contracts_PeriodId_Status ON Contracts(RegistrationPeriodId, Status);
CREATE INDEX IX_Contracts_EndDate ON Contracts(EndDate) WHERE Status = 'Active';

-- Invoices
CREATE INDEX IX_Invoices_StudentId_Status ON Invoices(StudentId, Status);
CREATE INDEX IX_Invoices_RoomId_BillingMonth ON Invoices(RoomId, BillingMonth);
CREATE INDEX IX_Invoices_DueDate_Status ON Invoices(DueDate, Status) WHERE Status IN ('Unpaid','Partial','Overdue');
CREATE INDEX IX_Invoices_PeriodId_TypeId ON Invoices(RegistrationPeriodId, InvoiceTypeId);

-- MaintenanceRequests
CREATE INDEX IX_MaintenanceRequests_StudentId_Status ON MaintenanceRequests(StudentId, Status);
CREATE INDEX IX_MaintenanceRequests_RoomId_Status ON MaintenanceRequests(RoomId, Status);
CREATE INDEX IX_MaintenanceRequests_AssignedTo_Status ON MaintenanceRequests(AssignedTo, Status);

-- Notifications
CREATE INDEX IX_Notifications_TargetType_TargetId_SentAt ON Notifications(TargetType, TargetId, SentAt DESC);
CREATE INDEX IX_UserNotifications_UserId_IsRead ON UserNotifications(UserId, IsRead);

-- AuditLogs
CREATE INDEX IX_AuditLogs_EntityType_EntityId_CreatedAt ON AuditLogs(EntityType, EntityId, CreatedAt DESC);
CREATE INDEX IX_AuditLogs_UserId_CreatedAt ON AuditLogs(UserId, CreatedAt DESC);
CREATE INDEX IX_AuditLogs_CorrelationId ON AuditLogs(CorrelationId);
```

---

## Stored Procedures Quan Trọng

### `sp_GenerateMonthlyInvoices` - Tạo hóa đơn hàng tháng
```sql
-- Input: @BillingMonth (YYYY-MM), @CreatedBy (UserId)
-- Logic:
-- 1. Lấy tất hợp đồng Active trong kỳ
-- 2. Tạo Invoice ROOM_FEE cho từng hợp đồng
-- 3. Tạo Invoice ELECTRICITY/WATER (chỉ số = 0, chờ nhập)
-- 4. Trả về số lượng tạo thành công
```

### `sp_AssignRoomToRegistration` - Phân phòng tự động
```sql
-- Input: @RegistrationId, @PreferredAreaId, @PreferredRoomTypeId
-- Logic:
-- 1. Tìm phòng Available match tiêu chí
-- 2. Ưu tiên: cùng khu > đúng loại > tầng thấp
-- 3. Cập nhật Room.Status = 'Occupied', CurrentOccupancy++
-- 4. Cập nhật Registration.AssignedRoomId, Status = 'Approved'
-- 5. Tạo Contract bản nháp
```

### `sp_ProcessPayment` - Xử lý thanh toán
```sql
-- Input: @InvoiceId, @PaidAmount, @PaymentMethod, @TransactionId, @PaidBy
-- Logic:
-- 1. Cập nhật Invoice.PaidAmount += @PaidAmount
-- 2. Cập nhật Status: Paid/Partial dựa trên PaidAmount vs Amount
-- 3. Cập nhật PaidAt, PaymentMethod, TransactionId
-- 4. Ghi AuditLog
-- 5. Nếu Paid -> Gửi thông báo, tạo biên lai
```

---

## Migration Strategy (EF Core / FluentMigrator)

### Naming Convention
```
YYYYMMDD_HHMMSS_Description.cs
V1.0.0__Initial_Schema.sql
V1.1.0__Add_RoomDevices_Table.sql
V1.2.0__Add_Payment_Integration.sql
```

### Seeding Data (Development)
```csharp
// Roles
1, "Admin", "Quản trị viên hệ thống"
2, "BQL_KTX", "Ban quản lý ký túc xá"
3, "SinhVien", "Sinh viên"

// Areas (Sample)
1, "A", "Khu A - Nam", "Khu nhà nam giới", 1
2, "B", "Khu B - Nữ", "Khu nhà nữ giới", 1
3, "C", "Khu C - Chung", "Khu nhà chung", 1

// RoomTypes
1, "SINGLE", "Phòng đơn", 1, 1500000
2, "DOUBLE", "Phòng đôi", 2, 1000000
3, "QUAD", "Phòng 4 người", 4, 700000
4, "VIP", "Phòng VIP", 2, 2500000

// InvoiceTypes
1, "ROOM_FEE", "Phí thuê phòng", "Tháng", 0, 1
2, "ELECTRICITY", "Tiền điện", "kWh", 3500, 1
3, "WATER", "Tiền nước", "m³", 15000, 1
4, "INTERNET", "Phí Internet", "Tháng", 100000, 1
5, "SERVICE", "Phí dịch vụ", "Tháng", 50000, 1
6, "PENALTY", "Phạt vi phạm", "Lần", 0, 0
7, "DEPOSIT", "Tiền đặt cọc", "Lần", 0, 0
```

---

## Backup & Recovery

| Loại | Tần Suất | Lưu Trữ | RTO | RPO |
|------|----------|---------|-----|-----|
| Full Backup | Hàng ngày (02:00) | Local + Cloud (7 ngày) | 4h | 24h |
| Differential | 6h/lần | Local (2 ngày) | 2h | 6h |
| Log Backup | 15p/lần | Local (1 ngày) | 15p | 15p |
| Point-in-time | Theo yêu cầu | - | - | - |

**Test Restore**: Hàng quý (thứ 7 tuần 1), document procedure.

---

## Liên Kết
- [[project-overview]] - Tổng quan
- [[tech-stack]] - SQL Server 2019 features used
- [[actors-use-cases]] - Mapping UC → Tables
- [[sdlc-plan]] - Migration timeline
- [[api-design]] - DTO mapping từ Entities