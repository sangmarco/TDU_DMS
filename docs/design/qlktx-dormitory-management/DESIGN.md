---
title: "QLKTX - Hệ thống Quản lý Ký túc xá"
slug: qlktx-dormitory-management
version: 2
status: draft
mode: greenfield
createdAt: "2026-12-01T10:00:00Z"
updatedAt: "2026-12-01T10:00:00Z"
decided: null
---

# QLKTX - Hệ thống Quản lý Ký túc xá

## 1. Executive Summary

**Recommendation**: **Modular Monolith** deployed as single Docker container on one VM.

**Evidence Chain**:
1. **Envelope**: 50 QPS peak read, 20 QPS write → Single node handles 10× capacity
2. **Invariant**: Correctness > Operability > Cost → ACID across Registration→Contract→Invoice non-negotiable
3. **Failure mode**: Distributed transactions add saga complexity without benefit at this scale
4. **Operability**: Single VM + Docker = simple backup, deploy, debug, lower MTTR
5. **Cost**: 1 VM (~$20-50/mo) vs 3+ services + gateway + message queue

**Assumptions**: Scale < 10K students for 3+ years, team ≤ 5 devs, no multi-region regulatory requirement.

**Measurements to overturn**: Peak QPS > 500 sustained, team > 10 devs, regulatory multi-region, 99.99% availability target.

---

## 2. Requirements

### Functional Scope
- User management (Admin, BQL, Sinh viên) với RBAC
- Quản lý khu, phòng, loại phòng
- Đăng ký ở KTX theo kỳ
- Hợp đồng thuê phòng
- Hóa đơn & thanh toán (VNPAY, MoMo, QR Bank)
- Bảo trì & sửa chữa
- Thông báo real-time (SignalR)
- Báo cáo: doanh thu, tỷ lấp đầy, công nợ

### Excluded Scope
- Mobile app (Phase 2)
- Multi-campus sharding
- Advanced BI/OLAP
- Chat giữa SV-BQL

### Non-Functional Targets
| Metric | Target |
|---|---|
| Students | 3,000 |
| Rooms | 500 |
| Peak concurrent users | 500 |
| Peak read QPS | 50 |
| Peak write QPS | 20 |
| P95 latency | 200ms |
| Availability | 99.5% |
| RPO | 0 |
| RTO | 5 minutes |
| Storage Year 1 | 1 GB |

### Top 3 Characteristics
1. **Correctness** - Data integrity paramount (billing, contracts, occupancy)
2. **Operability** - Simple deployment, debugging, monitoring
3. **Cost** - Cost-effective infrastructure

---

## 3. Data Model

### Core Entities (15)

| Entity | Key Invariants | Ordering Authority |
|---|---|---|
| **User** | Unique username/email, Role ∈ {Admin, BQL, SinhVien} | AuthService |
| **Area** | Code unique (A, B, C...), SortOrder | RoomService |
| **RoomType** | Capacity > 0, BasePrice ≥ 0, Code ∈ {SINGLE, DOUBLE, QUAD, VIP} | RoomService |
| **Room** | CurrentOccupancy ≤ Capacity, Status valid, Floor ≥ 1 | RoomService |
| **RegistrationPeriod** | No overlapping active periods | RegistrationService |
| **Registration** | One active per student per period, valid status transitions | RegistrationService |
| **Contract** | Dates within period, Room available at creation | ContractService |
| **InvoiceType** | Code ∈ {ROOM_FEE, ELECTRICITY, WATER, INTERNET, SERVICE, PENALTY, DEPOSIT} | BillingService |
| **Invoice** | Amount = Σ Details, Paid ≤ Amount, valid status | BillingService |
| **MaintenanceRequest** | Valid status transitions, Priority/Category enums | MaintenanceService |
| **Notification** | User-scoped, read tracking | NotificationService |
| **SystemConfig** | Key-value, public/private flag | SystemService |
| **AuditLog** | Immutable, user/action/entity tracking | SystemService |

### Database Schemas (Intuitive Cards)

```
User — id, username, email, password_hash, full_name, phone, role_id, student_code, department, class_name, avatar_url, is_active, is_email_confirmed, last_login_at, created_at

Role — id, name, description, permissions_json, created_at

UserToken — id, user_id, token_hash, token_type, expires_at, is_revoked, created_at

Area — id, code, name, description, manager_id, is_active, sort_order, created_at

RoomType — id, code, name, capacity, base_price, description, is_active, created_at

Room — id, area_id, room_type_id, room_number, floor, capacity, current_occupancy, status, price_override, description, version, created_at

RegistrationPeriod — id, code, name, start_date, end_date, reg_open, reg_close, is_active, created_at

Registration — id, student_id, period_id, preferred_area_id, preferred_area_id2, preferred_room_type_id, preferred_floor, status, assigned_room_id, reviewed_by, reviewed_at, rejection_reason, notes, created_at

Contract — id, contract_code, registration_id, student_id, room_id, period_id, start_date, end_date, monthly_rent, deposit_amount, status, signed_at, approved_by, approved_at, terminated_at, termination_reason, contract_file_url, created_at

InvoiceType — id, code, name, unit, default_price, is_recurring, sort_order, created_at

Invoice — id, invoice_code, student_id, room_id, contract_id, invoice_type_id, period_id, billing_month, amount, paid_amount, status, due_date, paid_at, payment_method, transaction_id, notes, created_by, created_at

InvoiceDetail — id, invoice_id, description, quantity, unit_price, amount, old_index, new_index, recorded_at, recorded_by, created_at

MaintenanceRequest — id, request_code, student_id, room_id, title, description, priority, category, status, assigned_to, estimated_cost, actual_cost, started_at, completed_at, rejection_reason, student_rating, student_feedback, created_at

MaintenanceUpdate — id, request_id, updated_by, status, description, image_urls_json, created_at

Notification — id, user_id, title, message, type, reference_id, reference_type, is_read, read_at, created_at

SystemConfig — id, key, value, description, is_public, created_at

AuditLog — id, user_id, action, entity_type, entity_id, old_values_json, new_values_json, ip_address, user_agent, created_at
```

---

## 4. Architecture Candidates

### Candidate A: Modular Monolith (Recommended) ✅

**Structure**: Single deployable unit with 9 modules sharing PostgreSQL database.

**Modules**:
1. **AuthModule** - JWT, refresh tokens, RBAC
2. **RoomModule** - Area/RoomType/Room CRUD, occupancy
3. **RegistrationModule** - Periods, student registration, approval, assignment
4. **ContractModule** - Generation, signing, renewal, termination
5. **BillingModule** - Invoice generation, payment (VNPAY/MoMo/QR), reconciliation
6. **MaintenanceModule** - Requests, assignment, tracking, rating
7. **NotificationModule** - SignalR hub, persistence, email fallback
8. **ReportingModule** - Revenue, occupancy, receivables, export
9. **SystemModule** - Config, audit logs, Hangfire dashboard, health checks

**Infrastructure**:
- **Runtime**: .NET 8, ASP.NET Core
- **Database**: PostgreSQL 16 (Docker, same VM)
- **Cache/Sessions**: In-memory (distributed cache not needed)
- **Real-time**: SignalR in-memory
- **Background Jobs**: Hangfire (PostgreSQL storage)
- **Payment**: VNPAY, MoMo, Bank QR callbacks
- **Deployment**: Single VM, Docker Compose, Nginx reverse proxy
- **Monitoring**: Structured logging (Serilog), OpenTelemetry, health endpoints

**Strengths**: ACID transactions, simple deploy, low latency, cost-effective, easy debugging
**Weaknesses**: Single point of failure, scaling requires rewrite

### Candidate B: API Gateway + Separated Frontends ❌

**Rejected**: Envelope gates fail - 50 QPS peak does not justify distributed complexity; Correctness priority demands ACID across modules.

---

## 5. Deep Dives

### 5.1 Registration → Contract → Invoice Atomicity

**Pressure**: Correctness - prevent double-booking, invoice mismatch, orphan contracts

**Decision**: Single DB transaction with Serializable isolation for room assignment

**Implementation**:
```csharp
// RegistrationService.ApproveAsync
using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
try {
    var registration = await _db.Registrations
        .Include(r => r.Period)
        .FirstAsync(r => r.Id == id);
    
    var room = await _db.Rooms
        .Where(r => r.Id == registration.AssignedRoomId)
        .FirstAsync(); // Row lock acquired
    
    if (room.CurrentOccupancy >= room.Capacity) 
        throw new InvalidOperationException("Room full");
    
    room.CurrentOccupancy++;
    room.Status = RoomStatus.Occupied;
    
    var contract = new Contract { ... };
    _db.Contracts.Add(contract);
    
    // Generate initial invoices (deposit + first month)
    var invoices = _billingService.GenerateInitialInvoices(contract);
    _db.Invoices.AddRange(invoices);
    
    await _db.SaveChangesAsync();
    await transaction.CommitAsync();
}
```

**Failure Mode**: Payment fails after contract signed → Compensating transaction terminates contract, frees room, cancels invoices.

**Idempotency**: All mutating endpoints accept `Idempotency-Key` header (RegistrationId, ContractCode, TransactionId).

---

### 5.2 SignalR Scale

**Decision**: In-memory SignalR (default) - handles 10K+ connections on single node

**Measurement to Overturn**: > 5,000 concurrent connections or multi-VM deployment → Redis backplane

**Hub Design**:
```csharp
[Authorize]
public class NotificationHub : Hub
{
    public async Task JoinUserGroup() 
        => await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{Context.UserIdentifier}");
    
    public async Task LeaveUserGroup() 
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user:{Context.UserIdentifier}");
}

// Server-side: push to user group
await _hubContext.Clients.Group($"user:{userId}").SendAsync("ReceiveNotification", notification);
```

---

### 5.3 Background Jobs (Hangfire)

| Job | Schedule | Criticality | Retry Policy |
|---|---|---|---|
| InvoiceGeneration | Monthly 1st 02:00 | High | 3× exponential backoff |
| OverdueCheck | Daily 08:00 | High | 3× |
| RegistrationPeriodClose | Per period end | High | 3× |
| MaintenanceSLAEscalation | Every 4 hours | Medium | 3× |
| NotificationCleanup | Weekly | Low | 1× |
| AuditLogArchive | Monthly | Low | 1× |

**Failure Handling**: Job failure → retry with exponential backoff (3x) → alert via email + audit log entry.

---

## 6. API Contracts (Key Endpoints)

### Auth
- `POST /api/auth/login` → `{ accessToken, refreshToken, user }`
- `POST /api/auth/refresh` → `{ accessToken, refreshToken }`
- `POST /api/auth/forgot-password` → email sent
- `POST /api/auth/reset-password` → password reset

### Registration
- `GET /api/registration-periods` → list periods
- `POST /api/registrations` → submit registration (student)
- `GET /api/registrations/my` → my registrations (student)
- `GET /api/registrations` → all (BQL/Admin, paginated, filterable)
- `PUT /api/registrations/{id}/review` → approve/reject (BQL)
- `POST /api/registrations/{id}/assign` → assign room (BQL)

### Contract
- `POST /api/contracts` → generate from approved registration
- `PUT /api/contracts/{id}/sign` → digital sign
- `POST /api/contracts/{id}/terminate` → early termination
- `POST /api/contracts/{id}/renew` → create renewal

### Billing
- `GET /api/invoices` → list (filter: student, status, period, type)
- `GET /api/invoices/{id}` → detail with items
- `POST /api/invoices/{id}/pay` → initiate payment (returns payment URL)
- `POST /api/billing/reconcile` → webhook callback (VNPAY/MoMo)
- `GET /api/billing/summary` → student billing summary

### Maintenance
- `POST /api/maintenance` → submit request (student)
- `GET /api/maintenance/my` → my requests
- `GET /api/maintenance` → all (BQL, filterable)
- `PUT /api/maintenance/{id}/assign` → assign staff
- `PUT /api/maintenance/{id}/update` → progress update
- `POST /api/maintenance/{id}/complete` → mark complete
- `POST /api/maintenance/{id}/rate` → student rating

### Notifications (SignalR)
- `GET /hubs/notifications` → WebSocket connection
- `GET /api/notifications` → history (paginated)
- `PUT /api/notifications/{id}/read` → mark read
- `GET /api/notifications/preferences` → notification settings

### Reports
- `GET /api/reports/revenue?from=&to=&groupBy=month` → revenue
- `GET /api/reports/occupancy?periodId=` → occupancy by area/room-type
- `GET /api/reports/receivables` → aging report
- `POST /api/reports/export` → Excel/PDF download

---

## 7. Security

### Authentication
- JWT (RS256), 15min access token, 7-day refresh token (rotating)
- Refresh token stored hashed in DB, revoked on logout/password change
- HttpOnly Secure SameSite=Strict cookies for MVC; Authorization header for SPA

### Authorization
- Policy-based: `RequireRole("Admin")`, `RequireRole("BQL_KTX")`, `RequireRole("SinhVien")`
- Resource-based: Student can only access own registrations/invoices/maintenance
- Area-scoped: BQL_KTX with AreaManagerId can only manage their area

### Data Protection
- Passwords: Argon2id (ASP.NET Core Identity)
- PII encryption at rest: StudentCode, Phone, Email (column encryption)
- Audit log: All mutations logged (user, action, entity, old/new values)

### Payment Security
- VNPAY/MoMo: Server-side signature verification
- Bank QR: Amount verified against invoice before generating QR
- PCI DSS: No card data stored; redirect to payment gateway

---

## 8. Deployment

### Docker Compose (Single VM)
```yaml
services:
  app:
    image: qlktx:latest
    ports: ["8080:8080"]
    environment:
      - ConnectionStrings__Default=Host=db;Database=qlktx;Username=qlktx;Password=${DB_PASSWORD}
      - Jwt__SigningKey=${JWT_KEY}
      - Vnpay__TmnCode=${VNPAY_TMN}
      - Vnpay__HashSecret=${VNPAY_SECRET}
      - Momo__PartnerCode=${MOMO_PARTNER}
      - Momo__AccessKey=${MOMO_ACCESS_KEY}
    depends_on: [db]
    restart: unless-stopped

  db:
    image: postgres:16
    volumes: [pgdata:/var/lib/postgresql/data]
    environment:
      - POSTGRES_DB=qlktx
      - POSTGRES_USER=qlktx
      - POSTGRES_PASSWORD=${DB_PASSWORD}
    restart: unless-stopped

  nginx:
    image: nginx:alpine
    ports: ["80:80", "443:443"]
    volumes: [./nginx.conf:/etc/nginx/nginx.conf:ro, ./certs:/etc/nginx/certs:ro]
    depends_on: [app]
    restart: unless-stopped

volumes:
  pgdata:
```

### Backup Strategy
- **Database**: `pg_dump` daily 03:00 → compressed → offsite (S3/minio)
- **Application**: Git repository (source of truth)
- **Secrets**: 1Password / Azure Key Vault /.env file (not in git)
- **RTO Test**: Monthly restore drill to staging

---

## 9. Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| VM failure | Low | High | Daily DB backup, 5-min RTO via VM snapshot restore |
| Payment gateway outage | Low | Medium | Manual verification fallback, retry webhook |
| Room double-booking bug | Very Low | High | Serializable isolation + integration tests |
| SignalR connection leak | Low | Medium | Connection timeout (30s), auto-reconnect client |
| Hangfire job stall | Low | Medium | Dashboard monitoring, alert on > 2 failed retries |
| Scale exceeds design | Low (3yr) | High | Migration path: extract Billing → Service |

---

## 10. Next Steps

1. **Sprint 1**: Project setup, AuthModule, User/Role management, CI/CD pipeline
2. **Sprint 2**: RoomModule, Area/RoomType/Room CRUD, basic Admin MVC
3. **Sprint 3**: RegistrationModule, period management, student SPA registration flow
4. **Sprint 4**: ContractModule, generation, signing workflow
5. **Sprint 5**: BillingModule, invoice generation, VNPAY/MoMo integration
6. **Sprint 6**: MaintenanceModule, SignalR notifications
7. **Sprint 7**: ReportingModule, exports, Admin dashboard
8. **Sprint 8**: Polish, load testing, security audit, documentation, production deploy

---

## Notes

> This design follows the system-design skill methodology (pinchen147/system-design-skill v1.4.0). All recommendations cite envelope numbers, invariants, or named failure modes. The modular monolith candidate clears all staff gates for its archetype. Audit step (Step 8) skipped as this is greenfield mode.