# Project Memory Index - Website QLKTX TDU

> Auto-generated index of all memory files. Update when adding/removing memories.

## Core Project Memories

| File | Description | Type | Last Updated |
|------|-------------|------|--------------|
| [project-overview.md](project-overview.md) | Tổng quan dự án: mục tiêu, scope, actors, use cases, quy trình nghiệp vụ, milestone | `project` | 2026-11-26 |
| [tech-stack.md](tech-stack.md) | Chi tiết công nghệ: ASP.NET MVC 5, Bootstrap 5, SQL Server 2019, EF, Identity, CI/CD, hạ tầng | `reference` | 2026-11-26 |
| [actors-use-cases.md](actors-use-cases.md) | 3 Actor (Admin, BQL, SV), 90+ Use Cases chi tiết, Permission Matrix, MVP scope, Business Flows | `reference` | 2026-11-26 |

## SDLC & Planning

| File | Description | Type | Last Updated |
|------|-------------|------|--------------|
| [sdlc-plan.md](sdlc-plan.md) | Kế hoạch 6 giai đoạn SDLC (12 tháng), sprint breakdown, team structure, risk register, AI integration per phase | `project` | 2026-11-27 |

## Technical Design

| File | Description | Type | Last Updated |
|------|-------------|------|--------------|
| [database-design.md](database-design.md) | ERD (Mermaid), 17 bảng chi tiết (Users, Rooms, Contracts, Invoices, Maintenance, Notifications...), Indexes, Stored Procs, Views, Migration strategy | `reference` | 2026-11-27 |
| [api-design.md](api-design.md) | RESTful API spec: 80+ endpoints, Response envelope, Auth (JWT + Policy), DTO examples, Rate limiting, Swagger config | `reference` | 2026-11-27 |
| [deployment-plan.md](deployment-plan.md) | Infra spec (Prod/HA), IIS/SQL setup scripts, CI/CD pipelines (GitHub Actions), Migration strategy, Monitoring, Backup/DR, Security hardening, Go-live checklist | `reference` | 2026-11-27 |
| [ui-design.md](ui-design.md) | Design System tokens (Color, Typography, Spacing), Component library (Button, Form, Table, Card, Modal, Badge), Wireframe layouts, WCAG 2.1 AA checklist, Responsive breakpoints | `reference` | 2026-11-27 |
| [testing-plan.md](testing-plan.md) | Test Pyramid strategy, Unit/Integration/E2E test patterns, Test data builders, Coverage targets (80%), CI/CD integration, Security testing, Accessibility testing, Performance testing (k6) | `reference` | 2026-11-27 |

## AI Collaboration

| File | Description | Type | Last Updated |
|------|-------------|------|--------------|
| [ai-collaboration.md](ai-collaboration.md) | Hướng dẫn làm việc với Claude (Architect/Reviewer), Codex (Code Generator), Antigravity (Designer/A11y), Workflow, Prompt templates, Governance | `reference` | 2026-11-27 |

---

## Quick Links by Topic

### 📋 Requirements & Scope
- [Actors & Use Cases](actors-use-cases.md) - 3 roles, 10 modules, 90+ UC, permission matrix
- [Business Flows](actors-use-cases.md#luồng-nghiệp-vụ-chính-business-flow) - Đăng ký phòng, Thu tiền điện nước, Xử lý yêu cầu sửa chữa

### 🏗️ Architecture & Design
- [Tech Stack](tech-stack.md) - Framework, FE, DB, Security, DevOps, Migration path
- [Database Design](database-design.md) - ERD, 17 tables, indexes, SPs, Views, Seeding
- [API Design](api-design.md) - 80+ endpoints, JWT+Policy auth, DTOs, Rate limiting
- [UI Design](ui-design.md) - Design System, Components, A11y, Wireframes
- [Testing Plan](testing-plan.md) - Test Strategy, Automation, Coverage, Security, Performance

### 📅 Planning & Process
- [SDLC Plan](sdlc-plan.md) - 6 phases, 4 sprints, milestones, team roles, risk register
- [Deployment Plan](deployment-plan.md) - Infra, CI/CD, Monitoring, DR, Go-live checklist

### 🤖 AI-Augmented Development
- [AI Collaboration](ai-collaboration.md) - Roles, Workflows, Prompt library, Templates, Governance

---

## Generated Code Scaffold (Demo)

The following code structure was generated for **RoomType module** as a reference implementation:

```
src/QLKTX/
├── Models/Entities/
│   ├── BaseEntity.cs
│   ├── RoomType.cs
│   ├── Room.cs
│   ├── Area.cs
│   ├── User.cs (with Role, UserToken)
│   ├── RegistrationPeriod.cs
│   ├── Registration.cs
│   ├── Contract.cs
│   ├── Invoice.cs (InvoiceType, InvoiceDetail, InvoiceStatus)
│   ├── Maintenance.cs (MaintenanceRequest, MaintenanceUpdate)
│   ├── Notification.cs (Notification, UserNotification)
│   └── System.cs (SystemConfig, AuditLog, RoomDevice)
├── Data/
│   ├── ApplicationDbContext.cs (with seeding)
│   ├── Repositories/
│   │   ├── IRepository.cs (IRepository<T>, IRoomTypeRepository, IRoomRepository)
│   │   ├── Repository.cs (base implementation)
│   │   ├── RoomTypeRepository.cs
│   │   └── RoomRepository.cs
│   ├── Services/
│   │   ├── IService.cs (Result pattern, PagedResult, Error)
│   │   └── RoomTypeService.cs
│   ├── DTOs/
│   │   ├── RoomTypeDtos.cs (Dto, CreateDto, UpdateDto, SelectDto)
│   │   └── CommonDtos.cs (Room, Area, User DTOs)
│   └── Mapping/
│       └── MappingProfile.cs (AutoMapper config)
├── Areas/Admin/
│   ├── Controllers/
│   │   └── RoomTypeController.cs (CRUD + API endpoints)
│   └── Views/RoomType/
│       ├── Index.cshtml (DataTable, search, filter, sort, pagination)
│       ├── Create.cshtml (form with real-time validation)
│       ├── Edit.cshtml (form with readonly code field)
│       └── Details.cshtml (stats, quick actions)
└── Tests/
    ├── Unit/Services/
    │   └── RoomTypeServiceTests.cs (AutoFixture + Moq + FluentAssertions)
    ├── Integration/Controllers/
    │   └── RoomTypeControllerIntegrationTests.cs (WebApplicationFactory)
    └── CustomWebApplicationFactory.cs (InMemory DB, JWT tokens)
```

---

## CI/CD & Automation

| File | Description |
|------|-------------|
| `.github/workflows/ci-cd.yml` | 7-stage pipeline: Code Quality → Unit Tests → Integration Tests → Security Scan → Staging Deploy → E2E Tests → Production Deploy (manual) |
| `.github/codeql-config.yml` | CodeQL security analysis config |
| `tests/playwright.config.ts` | Playwright E2E config with multi-browser, visual regression |
| `tests/e2e/room-type.spec.ts` | E2E tests for RoomType CRUD flow |
| `.gitignore` | Comprehensive ignore patterns |

---

## Memory Conventions

### Naming
- `kebab-case` cho file name
- Frontmatter: `name`, `description`, `metadata.type` (project|reference|user|feedback)
- Body: Markdown với Mermaid diagrams, tables, code blocks

### Linking
- Sử dụng `[[memory-name]]` để cross-reference giữa các memory
- Ví dụ: `Xem [[database-design]] cho schema chi tiết`

### Updating
- Cập nhật `Last Updated` trong index này khi sửa file
- Thêm file mới vào bảng tương ứng
- Archive (không xóa) file cũ: đổi tên `archive-<date>-<name>.md`

---

## Related External Resources

| Resource | Link | Mô Tả |
|----------|------|-------|
| **Thuyết Minh Đề Tài** | `QLKTX (19.12.24).docx` | Báo cáo NCKH đầy đủ (Chương 1-3) |
| **Thuyết Minh NCKH** | `Thuyết minh NCKH_QLKTX_TuanCNTT.doc` | Đề tài cấp trường 2024 |
| **Microsoft Learn** | https://learn.microsoft.com | ASP.NET MVC 5, EF, SQL Server docs |
| **VNPAY Docs** | https://sandbox.vnpayment.vn | Tích hợp thanh toán |
| **Bootstrap 5** | https://getbootstrap.com | UI Framework docs |

---

## Next Actions (Suggested)

- [ ] Tạo `risk-register.md` - Risk detail, Mitigation, Owner, Status tracking
- [ ] Tạo `meeting-notes.md` - Template ghi chép họp, Decision log
- [ ] Setup Git repo với branch strategy, PR template, Issue templates
- [ ] Generate code scaffold cho module **Room** (kế thừa pattern RoomType)
- [ ] Generate code scaffold cho module **Contract** (core business logic)
- [ ] Setup SonarCloud project và configure quality gates
- [ ] Configure staging environment (IIS + SQL Server)

---

*Generated: 2026-11-27 | Total: 11 memory files + CI/CD + Code Scaffold | Project: Website QLKTX - Trường ĐH Thành Đông*