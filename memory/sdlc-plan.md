---
name: sdlc-plan
description: Kế hoạch chi tiết theo quy trình SDLC cho dự án QLKTX
metadata:
  type: project
---

# Kế Hoạch SDLC - Website QLKTX TDU

## Tổng Quan Quy Trình
Áp dụng **Waterfall có tính lặp (Iterative Waterfall)** phù hợp với dự án nghiên cứu khoa học có mốc thời gian cố định (12 tháng) và yêu cầu tài liệu đầy đủ.

```
┌─────────────┐   ┌─────────────┐   ┌─────────────┐   ┌─────────────┐   ┌─────────────┐   ┌─────────────┐
│  1. Khảo Sát │──▶│  2. Phân Tích│──▶│  3. Thiết Kế │──▶│  4. Cài Đặt  │──▶│  5. Kiểm Thử │──▶│  6. Triển Khai│
│  & Yêu Cầu   │   │  & Thiết Kế  │   │  Chi Tiết    │   │  & Coding    │   │  & QA        │   │  & Bảo Trì   │
└─────────────┘   └─────────────┘   └─────────────┘   └─────────────┘   └─────────────┘   └─────────────┘
     1-3/2024         3-5/2024         5-7/2024         7-9/2024         9-11/2024        11-12/2024
```

---

## Giai Đoạn 1: Khảo Sát & Thu Thập Yêu Cầu (01-03/2024)
**Mốc: 31/03/2024 - Báo cáo thực trạng**

### Hoạt Động
- [ ] Phỏng vấn BQL KTX (3-5 người) - quy trình hiện tại, pain points
- [ ] Khảo sát sinh viên (mẫu 100+ SV) - nhu cầu, mong đợi
- [ ] Thu thập tài liệu: nội quy KTX, biểu mẫu giấy, quy định trường
- [ ] Phân tích hệ thống tham khảo: ktx.vnuhcm.edu.vn, ktx.ueh.edu.vn
- [ ] Xác định phạm vi (scope) - in/out of scope

### Sản Phẩm Đầu Ra
- [ ] **Báo cáo thực trạng quản lý KTX** (Chương 2.1, 2.2 thuyết minh)
- [ ] **Danh sách yêu cầu chức năng** (Functional Requirements)
- [ ] **Danh sách yêu cầu phi chức năng** (Non-functional: performance, security, usability)
- [ ] **Use Case Diagram** cấp độ hệ thống
- [ ] **Actor mapping** với vai trò thực tế

### Tham Gia AI
| Công Cụ | Vai Trò |
|---------|---------|
| **Claude** | Phân tích transcript phỏng vấn, tổng hợp yêu cầu, viết user stories |
| **Codex** | Tạo template document, checklist khảo sát |
| **Antigravity** | Thiết kế sơ đồ Use Case (Mermaid/PlantUML), so sánh benchmark competitor |

---

## Giai Đoạn 2: Phân Tích & Thiết Kế Kiến Trúc (03-05/2024)
**Mốc: 31/05/2024 - Specification document**

### Hoạt Động
- [ ] Phân tích nghiệp vụ chi tiết (Business Process Modeling - BPMN)
- [ ] Thiết kế ERD (Entity Relationship Diagram)
- [ ] Thiết kế Database Schema (SQL Server 2019)
- [ ] Thiết kế API endpoints (RESTful)
- [ ] Thiết kế phân quyền (RBAC matrix)
- [ ] Thiết kế luồng dữ liệu (DFD Level 0, 1)
- [ ] Chọn công nghệ, framework version cố định
- [ ] Viết Technical Design Document (TDD)

### Sản Phẩm Đầu Ra
- [ ] **ERD** (Mermaid/DBDiagram.io)
- [ ] **Database Schema Script** (CREATE TABLE, FK, Index)
- [ ] **API Specification** (OpenAPI/Swagger)
- [ ] **RBAC Matrix** (Role-Permission-Resource)
- [ ] **Sequence Diagram** cho 5 luồng chính
- [ ] **Technical Design Document** (Markdown/Confluence)

### Tham Gia AI
| Công Cụ | Vai Trò |
|---------|---------|
| **Claude** | Viết TDD, review schema, thiết kế API RESTful, sequence diagrams |
| **Codex** | Generate SQL migration scripts, Entity classes, DTOs, Repository pattern code |
| **Antigravity** | Visualize ERD, DB schema diagram, API spec rendering, architecture diagram |

---

## Giai Đoạn 3: Thiết Kế Chi Tiết & Xác Lập Quyền Truy Cập (05-07/2024)
**Mốc: 31/07/2024 - Design sign-off**

### Hoạt Động
- [ ] Thiết kế UI/UX: Wireframe → Mockup → Prototype (Figma)
- [ ] Thiết kế màn hình cho 3 role: Admin, BQL, SV
- [ ] Responsive breakpoints: Desktop (1200px), Tablet (768px), Mobile (375px)
- [ ] Design System: Color palette, Typography, Component library (Bootstrap 5 custom)
- [ ] Xác lập quyền truy cập chi tiết (Policy-based authorization)
- [ ] Thiết kế bảo mật: Threat modeling (STRIDE), Data classification
- [ ] Viết Test Plan & Test Cases

### Sản Phẩm Đầu Ra
- [ ] **Figma Design System** (Components, Tokens, Pages)
- [ ] **Wireframe/Mockup** tất cả màn hình (≈ 30-40 screens)
- [ ] **Authorization Policy Document**
- [ ] **Threat Model Report**
- [ ] **Test Plan** (Unit, Integration, E2E, Security, Performance)
- [ ] **Test Cases** (Excel/TestRail) - tối thiểu 200 test cases

### Tham Gia AI
| Công Cụ | Vai Trò |
|---------|---------|
| **Claude** | Viết test cases, threat modeling, authorization policies, component specs |
| **Codex** | Generate React/Vue component boilerplate (nếu FE tách), Razor View templates, CSS utility classes |
| **Antigravity** | UI design review, accessibility audit (WCAG 2.1 AA), design token generation, Figma plugin automation |

---

## Giai Đoạn 4: Cài Đặt & Phát Triển (07-09/2024)
**Mốc: 30/09/2024 - Feature complete (Dev)**

### Setup Môi Trường
- [ ] Repository Git (main, develop, feature/*, release/*, hotfix/*)
- [ ] Branch policy: PR required, 1 reviewer, build pass
- [ ] CI Pipeline: Build → Unit Test → Code Analysis → Artifact
- [ ] Dev Database: SQL Server Express + Seed data
- [ ] Local IIS / IIS Express config

### Sprint Breakdown (2 tuần/sprint = 4 sprints)

#### Sprint 1 (Tuần 1-2/7): Foundation & Auth
- [ ] Project structure: Areas (Admin, BQL, SV), Controllers, Views, Models
- [ ] EF Core/6 DbContext, Migrations, Seed data
- [ ] Identity setup: User, Role, Claim, Policy
- [ ] Login/Logout/Register/Reset Password
- [ ] Layout: _LayoutAdmin, _LayoutBQL, _LayoutSV, Partial: _Navbar, _Sidebar, _Footer
- [ ] Base CRUD pattern: Controller + Service + Repository + ViewModel

#### Sprint 2 (Tuần 3-4/7): Core Modules - Room & Student
- [ ] Module Khu/Phòng: CRUD, Status management, Room Map UI
- [ ] Module Sinh viên: CRUD, Import Excel, Search/Filter, Pagination
- [ ] Module Kỳ đăng ký: CRUD, Rules config
- [ ] SV: Tìm kiếm phòng, Xem chi tiết, Đăng ký phòng

#### Sprint 3 (Tuần 1-2/8): Contract & Billing
- [ ] Module Hợp đồng: Tạo từ đăng ký, Workflow duyệt, Gia hạn, Chấm dứt, PDF export
- [ ] Module Loại hóa đơn: CRUD
- [ ] Module Hóa đơn: Tạo định kỳ (Scheduler), Tạo đơn lẻ, Chi tiết, Trạng thái
- [ ] SV: Xem hóa đơn, Thanh toán (mock VNPAY sandbox)

#### Sprint 4 (Tuần 3-4/8): Request, Notification & Reporting
- [ ] Module Yêu cầu sửa chữa: SV tạo → BQL phân công → Team xử lý → Đánh giá
- [ ] Module Thông báo: CRUD, Gửi theo nhóm, Realtime (SignalR)
- [ ] Module Báo cáo: Dashboard, Báo cáo lấp đầy, Doanh thu, Công nợ, Export Excel/PDF
- [ ] Cấu hình hệ thống: Email, Payment, Backup

### Code Quality Gates
- [ ] Code coverage ≥ 70% (Unit test)
- [ ] SonarQube: 0 Blocker, 0 Critical, < 10 Major
- [ ] Dependency check: No CVE High/Critical
- [ ] Performance: API p95 < 500ms, Page load < 3s

### Tham Gia AI
| Công Cụ | Vai Trò |
|---------|---------|
| **Claude** | Code review, refactoring suggestions, debug assist, write complex business logic |
| **Codex** | **Primary coder**: Generate Controllers, Services, Repositories, Views, Migrations, Unit tests, Seed data |
| **Antigravity** | UI implementation assist (Razor + Bootstrap), accessibility fixes, performance profiling hints |

---

## Giai Đoạn 5: Kiểm Thử & QA (09-11/2024)
**Mốc: 30/11/2024 - UAT Pass**

### Các Loại Kiểm Thử
| Loại | Phạm Vi | Tool | Người Thực Hiện |
|------|---------|------|-----------------|
| **Unit Test** | Service, Repository, Helper | xUnit, Moq, FluentAssertions | Dev + Codex |
| **Integration Test** | Controller→Service→DB, API endpoints | TestContainers, WebApplicationFactory | Dev |
| **E2E Test** | Critical user flows (ĐK phòng, TT tiền, YC sửa) | Playwright / Selenium | QA + Codex |
| **Security Test** | OWASP Top 10, AuthZ, Input validation | OWASP ZAP, SonarQube | Security + Claude |
| **Performance Test** | Load 100 concurrent users, DB query | k6 / JMeter | QA |
| **UAT** | Business scenarios với BQL & SV thực | Manual + Checklist | BQL, SV, PM |
| **Accessibility** | WCAG 2.1 AA | axe-core, manual | Antigravity |
| **Cross-browser** | Chrome, Edge, Firefox, Safari (mobile) | BrowserStack | QA |

### Test Data Management
- [ ] Seed data: 5 Khu, 50 Phòng, 200 SV, 10 BQL, 1 Admin
- [ ] Test accounts per role với data representative
- [ ] Anonymized production-like data cho Performance test

### Defect Management
- **Severity**: Critical/High/Medium/Low
- **SLA**: Critical 4h, High 1 ngày, Medium 3 ngày, Low 1 sprint
- **Tool**: GitHub Issues / Azure Boards / Jira

### Tham Gia AI
| Công Cụ | Vai Trò |
|---------|---------|
| **Claude** | Write test scenarios, analyze test results, root cause analysis, security audit |
| **Codex** | **Generate test code**: Unit tests, Integration tests, E2E scripts, Test data builders |
| **Antigravity** | Visual regression testing, accessibility automation, performance analysis visualization |

---

## Giai Đoạn 6: Triển Khai & Bảo Trì (11-12/2024)
**Mốc: 31/12/2024 - Go Live + Handover**

### Deployment Checklist
- [ ] **Production Environment**: Windows Server 2022 + IIS 10 + SQL Server 2019
- [ ] **SSL Certificate**: Valid cert (Let's Encrypt / DigiCert)
- [ ] **Domain**: ktx.thanhdong.edu.vn (subdomain)
- [ ] **Database**: Backup strategy (Full daily, Log hourly), AlwaysOn/Replication
- [ ] **Monitoring**: App Insights / Prometheus + Grafana, Alert rules
- [ ] **Logging**: Serilog → Seq / ELK, Structured JSON logs
- [ ] **Backup/DR**: Test restore procedure documented
- [ ] **CI/CD**: Deploy pipeline to Production (manual approval gate)

### Go-Live Plan
| Buổi | Hoạt Động | Người Chịu Trách Nhiệm |
|------|-----------|------------------------|
| Sáng | Deploy code + DB migration | DevOps + Dev |
| Trưa | Smoke test critical flows | QA + Dev |
| Chiều | UAT nhanh với BQL key users | PM + BQL |
| Tối | Go-live announcement, DNS switch | PM + IT Infra |

### Training & Handover
- [ ] **Training BQL KTX** (2 buổi x 3h): Demo + Hands-on + Q&A
- [ ] **Training SV** (Video 15p + FAQ trang web)
- [ ] **Admin Guide**: Cấu hình, Backup, Troubleshooting, User mgmt
- [ ] **User Guide (SV)**: Đăng ký, Thanh toán, Yêu cầu, Tra cứu
- [ ] **Developer Guide**: Architecture, Coding standard, Deploy, Debug

### Documentation Package
- [ ] Báo cáo thuyết minh (đã có khung Chương 1-3)
- [ ] Technical Design Document
- [ ] Database Dictionary (Data Dictionary)
- [ ] API Documentation (Swagger UI)
- [ ] User Manuals (Admin, BQL, SV)
- [ ] Deployment & Operations Runbook
- [ ] Source code (Git repo) + Build artifacts

### Tham Gia AI
| Công Cụ | Vai Trò |
|---------|---------|
| **Claude** | Viết documentation, runbook, training material, migration scripts |
| **Codex** | Generate deployment scripts (PowerShell/Bash), Dockerfile, Helm chart, Infra as Code |
| **Antigravity** | Documentation site (VitePress/Docusaurus), interactive API docs, training video scripts |

---

## Milestone Summary

| Milestone | Ngày Dự Kiện | Đầu Ra Chính | Người Phê Duyệt |
|-----------|--------------|--------------|-----------------|
| M1: Requirements Sign-off | 31/03/2024 | BRD, Use Case, Scope | Chủ nhiệm + Khoa |
| M2: Design Sign-off | 31/05/2024 | TDD, ERD, API Spec, UI Design | Chủ nhiệm + Chuyên gia |
| M3: Dev Complete | 30/09/2024 | Source code, Unit tests, Dev deploy | Tech Lead |
| M4: UAT Pass | 30/11/2024 | Test report, Signed UAT | BQL + SV 대표 |
| M5: Go-Live | 15/12/2024 | Production running | Trường ĐH |
| M6: Project Closure | 31/12/2024 | Full docs, Handover, Lessons learned | Chủ nhiệm + Khoa |

---

## Rủi Ro & Giảm Thiểu (Risk Register)

| Rủi Ro | Xác Suất | Tác Động | Giảm Thiểu |
|--------|----------|----------|------------|
| Thay đổi yêu cầu giữa chừng | Cao | Cao | Change control board, sprint review, buffer 20% |
| BQL/SV không rành IT | Cao | Trung bình | Training video, UI đơn giản, support hotline |
| Hạ tầng mạng KTX yếu | Trung bình | Cao | Offline-first design, sync khi có mạng |
| Bảo mật dữ liệu SV | Thấp | Rất cao | Encryption, Pen-test, Compliance check |
| Tích hợp thanh toán online | Trung bình | Cao | Sandbox sớm, fallback manual |
| Hết hạn nghiệm thu | Thấp | Rất cao | Buffer timeline, milestone tracking weekly |

---

## Phân Bổ Nguồn Lực (Team Structure)

| Vai Trò | Tên | Phân Bổ | Ghi Chú |
|---------|-----|---------|---------|
| **Chủ nhiệm/PM** | CN. Trần Văn Tuấn | 30% | Quản lý tiến độ, báo cáo, phối hợp |
| **Tech Lead/Architect** | (Cần bổ sung) | 50% | Kiến trúc, code review, technical decision |
| **Backend Dev** | (Cần 2 người) | 100% | API, Business logic, DB, Integration |
| **Frontend Dev** | (Cần 1 người) | 100% | Razor Views, Bootstrap, JS, UX |
| **QA/Tester** | (Cần 1 người) | 50% | Test plan, Manual + Auto test |
| **DevOps** | (Part-time) | 20% | CI/CD, Infra, Monitoring, Deploy |
| **BA** | (Part-time) | 30% | Yêu cầu, Test case, UAT support |
| **UI/UX** | (Part-time) | 20% | Figma, Design system, Accessibility |

**Lưu ý**: Team có thể tận dụng **AI Agents** để bù đắp thiếu hụt:
- **Codex** → Backend Dev (generate 60-70% boilerplate + test code)
- **Claude** → Tech Lead/BA (review, design, document, analysis)
- **Antigravity** → Frontend Dev/UI/UX (component, accessibility, design token)

---

## Liên Kết
- [[project-overview]] - Tổng quan
- [[tech-stack]] - Công nghệ
- [[actors-use-cases]] - Yêu cầu chi tiết
- [[database-design]] - Schema DB
- [[deployment-plan]] - Chi tiết triển khai