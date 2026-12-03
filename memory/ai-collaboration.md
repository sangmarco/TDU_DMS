---
name: ai-collaboration
description: Hướng dẫn làm việc với các AI Agent (Codex, Antigravity, Claude) trong dự án QLKTX
metadata:
  type: reference
---

# Hướng Dẫn Hợp Tác AI - Dự Án QLKTX TDU

## Tổng Quan Vai Trò AI

```
┌─────────────────────────────────────────────────────────────────────┐
│                        ORCHESTRATOR (PM/Tech Lead)                  │
│                              │                                      │
│         ┌────────────────────┼────────────────────┐                │
│         ▼                    ▼                    ▼                │
│   ┌──────────┐         ┌──────────┐         ┌──────────┐         │
│   │  CLAUDE  │         │  CODEX   │         │ANTIGRAVITY│         │
│   │ Architect│         │ Developer│         │Designer/  │         │
│   │ Reviewer │         │ Generator│         │QA/A11y    │         │
│   └──────────┘         └──────────┘         └──────────┘         │
└─────────────────────────────────────────────────────────────────────┘
```

---

## 1. CLAUDE (Orchestrator / Architect / Reviewer)

### Puntos Fortes
- **Kiến trúc & Thiết kế**: System design, database schema, API design, security threat modeling
- **Code Review**: Tìm bug logic, security flaws, performance issues, clean code
- **Documentation**: Viết spec, runbook, ADR (Architecture Decision Records), user guide
- **Planning**: Task breakdown, effort estimation, risk assessment, sprint planning
- **Debugging**: Root cause analysis, stack trace analysis, performance profiling
- **Cross-cutting**: Security audit, compliance check, code quality gates

### Cách Sử Dụng Hiệu Quả
```markdown
## Prompt Template cho Claude

### Kiến Thức / Thiết Kế
> "Thiết kế database schema cho module Quản Lý Hợp Đồng KTX dựa trên các yêu cầu:
> - Hỗ trợ nhiều kỳ đăng ký/học kỳ
> - Workflow: Draft → Active → Expired/Terminated/Renewed
> - Tự động tính tiền phòng theo tháng
> - Lưu trữ file PDF hợp đồng
> - Audit trail đầy đủ
> Output: Mermaid ERD + SQL CREATE TABLE + EF Core Entity classes"

### Code Review
> "Review file ContractService.cs cho các vấn đề:
> - Business logic correctness
> - SQL injection risk
> - Race condition khi duyệt hợp đồng đồng thời
> - Transaction boundary đúng chưa
> - Error handling & logging
> Output: Checklist pass/fail + suggested fixes"

### Documentation
> "Viết Technical Design Document cho module Thanh Toán Online tích hợp VNPAY:
> - Architecture diagram
> - Sequence diagram (User → Web → VNPAY → IPN → DB)
> - Data flow & security considerations
> - Error handling & retry logic
> - Testing strategy
> Format: Markdown với Mermaid diagrams"
```

### Best Practices
- **Luôn cung cấp context**: Chia sẻ file liên quan, database schema, business rules
- **Yêu cầu output có cấu trúc**: Markdown, Mermaid, JSON, Checklist
- **Iterative refinement**: "Điều chỉnh thêm: ...", "Mở rộng cho case: ..."
- **Verification**: "Verify logic này có đúng không: [pseudocode]"

---

## 2. CODEX (Primary Code Generator)

### Puntos Fortes
- **Boilerplate Generation**: Controllers, Services, Repositories, DTOs, Entities, Migrations
- **Unit/Integration Test Generation**: xUnit, Moq, FluentAssertions, WebApplicationFactory
- **CRUD Scaffolding**: Full stack từ Entity → Migration → Repository → Service → Controller → View
- **Configuration Setup**: DI, AutoMapper, FluentValidation, Serilog, Swagger, Hangfire
- **Script Generation**: PowerShell deploy, SQL migration, Dockerfile, GitHub Actions workflow
- **Refactoring**: Extract method, introduce pattern, rename, move to layer

### Cách Sử Dụng Hiệu Quả
```markdown
## Prompt Template cho Codex

### Tạo Module Mới (Full CRUD)
> "Tạo module quản lý RoomTypes (Loại phòng) cho ASP.NET MVC 5 + EF6:
> Entity: RoomType (Id, Code, Name, Capacity, BasePrice, Description, IsActive, CreatedAt)
> Yêu cầu:
> - Code-First Migration
> - Repository Pattern (Interface + Implementation)
> - Service Layer (Business logic: validation unique Code, cascade delete check)
> - Controller (Area: Admin) với CRUD actions + ViewModel mapping
> - Razor Views: Index (DataTable), Create, Edit, Details, Delete (Bootstrap 5 modal)
> - FluentValidation rules
> - Unit tests cho Service (xUnit + Moq)
> - AutoMapper profile
> Output: Full file structure với namespace QLKTX.Areas.Admin"

### Generate Unit Tests
> "Viết unit tests cho RoomService.GetAvailableRoomsAsync(areaId, roomTypeId, checkIn, checkOut):
> - Test case: Happy path (có phòng trống)
> - Test case: Không có phòng phù hợp
> - Test case: Phòng đang bảo trì
> - Test case: Overlapping contract dates
> - Mock: IRoomRepository, IContractRepository
> - Sử dụng AutoFixture cho test data
> Output: xUnit test class với 4+ test methods"

### Generate Scripts
> "Tạo PowerShell script deploy-production.ps1:
> - Param: Environment, Version, ConnectionString
> - Backup DB trước deploy
> - Run migration scripts theo thứ tự
> - Deploy web app via Web Deploy (msdeploy)
> - Health check endpoint
> - Rollback nếu health check fail
> - Logging chi tiết, exit code rõ ràng
> - Idempotent (có thể chạy lại)"

### Refactoring
> "Refactor ContractController.cs:
> - Extract validation sang FluentValidation
> - Move business logic sang ContractService
> - Áp dụng Result Pattern (Success/Failure thay vì throw exception)
> - Thêm correlation ID logging
> - Cập nhật unit tests tương ứng"
```

### Best Practices
- **Cung cấp pattern/template**: "Follow pattern như UserService.cs"
- **Chia nhỏ task**: "Generate chỉ Repository trước", rồi "Generate Service"
- **Review ngay**: Chạy build/test ngay sau khi generate
- **Context sharing**: Copy-paste file liên quan (Entity, Interface, DTO) vào prompt

---

## 3. ANTIGRAVITY (UI/UX Designer / Accessibility / Visual QA)

### Puntos Fortes
- **Design System**: Color tokens, Typography scale, Spacing system, Component variants
- **Figma Automation**: Generate components, apply tokens, sync with code
- **Accessibility (A11y)**: WCAG 2.1 AA audit, color contrast, keyboard nav, screen reader
- **Responsive Design**: Breakpoint strategy, container queries, fluid typography
- **Visual Regression**: Pixel-perfect comparison, component screenshot testing
- **Design-to-Code**: Razor View + Bootstrap 5 component generation với a11y built-in

### Cách Sử Dụng Hiệu Quả
```markdown
## Prompt Template cho Antigravity

### Thiết Kế Design System
> "Tạo Design System cho QLKTX TDU:
> - Brand colors: Primary (Blue #1E40AF), Secondary (Green #059669), Semantic (Success/Warning/Error)
> - Color tokens: Light/Dark mode (CSS Custom Properties)
> - Typography: Inter font, scale (xs-4xl), line-height, font-weight
> - Spacing: 4px base unit, scale 0-12
> - Border radius, shadows, transitions
> - Component variants: Button (primary/secondary/outline/ghost, sm/md/lg), Input, Select, Table, Card, Modal, Alert, Badge, Pagination
> Output: Figma tokens JSON + CSS Variables + Bootstrap 5 SCSS override"

### Accessibility Audit
> "Audit màn hình Đăng Ký Phòng (Registration/Create.cshtml) cho WCAG 2.1 AA:
> - Color contrast ratio (text: 4.5:1, large text: 3:1, UI: 3:1)
> - Keyboard navigation (Tab order, focus visible, skip link)
> - Screen reader (ARIA labels, landmarks, live regions)
> - Form validation (error announcement, required indicators)
> - Responsive (320px, 768px, 1200px)
> Output: Checklist pass/fail + remediation code snippets"

### Component Generation
> "Tạo Razor Partial View cho Room Card component (hiển thị trong Room Map):
> - Props: RoomNumber, RoomType, Status, Capacity, CurrentOccupancy, Price
> - Status badge colors: Available (green), Occupied (blue), Maintenance (orange), Locked (red)
> - Hover effect, focus ring, click handler (data-room-id)
> - Responsive: Stack vertical trên mobile, grid trên desktop
> - Accessible: Semantic HTML, ARIA labels, keyboard focusable
> Output: _RoomCard.cshtml + SCSS + JS module"

### Visual Regression Test
> "Thiết lập visual regression testing cho Admin Area:
> - Tool: Playwright + pixelmatch hoặc Percy
> - Baseline screenshots: Login, Dashboard, Student List, Room Map, Contract Detail
> - Viewports: 1920x1080, 1366x768, 375x667
> - CI integration: GitHub Action fail on diff > 0.1%
> Output: Test config + baseline update procedure"
```

### Best Practices
- **Design tokens first**: Không hardcode màu/spacing trong component
- **Mobile-first**: Thiết kế 375px trước, scale lên
- **Component-driven**: Xây dựng component library trước, compose page sau
- **A11y từ đầu**: Không phải "fix sau" - bake vào component

---

## Workflow Hợp Tác (AI-Augmented SDLC)

### Sprint Planning (Tuần đầu)
```
1. PM + Claude: Breakdown User Stories → Tasks + Acceptance Criteria
   ├── Claude: Effort estimation, dependency mapping, risk identification
   
2. Tech Lead + Codex: Scaffold module structure
   ├── Codex: Generate boilerplate (Entity, Migration, Repository, Service, Controller, Views)
   ├── Codex: Generate test skeletons
   
3. Designer + Antigravity: UI Spec Review
   ├── Antigravity: Component inventory, design token check, a11y requirements
```

### Development (Trong Sprint)
```
Daily Loop:
├── Dev: Pick task từ board
├── Dev + Codex: Generate/Complete implementation
│   ├── Codex: "Implement Create action cho ContractController theo pattern UserController"
│   ├── Codex: "Generate unit tests cho ContractService.ApproveAsync"
│   └── Dev: Review, adjust, run tests
├── Dev + Antigravity: UI Implementation
│   ├── Antigravity: "Generate Razor view cho Contract Detail với a11y"
│   └── Dev: Integrate, test responsive
├── Dev + Claude: Code Review (PR)
│   ├── Claude: "Review PR #123 cho Contract module - focus security, performance, business logic"
│   └── Dev: Fix comments
└── CI/CD: Auto build, test, deploy staging
```

### Definition of Done (AI-Enhanced)
```
✅ Code complete + builds
✅ Unit tests ≥ 80% coverage (Codex generated + Dev added)
✅ Integration tests pass (Codex generated)
✅ Code review approved (Claude reviewed)
✅ Accessibility audit pass (Antigravity verified)
✅ Visual regression pass (Antigravity baseline)
✅ Security scan clean (Claude verified)
✅ Documentation updated (Claude generated)
✅ Deployed to Staging + Smoke test pass
```

---

## Prompt Library (Reusable Templates)

### Architecture & Design
| Template | Mục Đích |
|----------|----------|
| `arch/db-schema.md` | Thiết kế DB từ requirements |
| `arch/api-spec.md` | OpenAPI spec từ Use Cases |
| `arch/threat-model.md` | STRIDE threat modeling |
| `arch/adr-template.md` | Architecture Decision Record |

### Code Generation (Codex)
| Template | Mục Đích |
|----------|----------|
| `codex/crud-module.md` | Full CRUD module scaffold |
| `codex/unit-tests.md` | Unit test suite generation |
| `codex/integration-tests.md` | Integration test generation |
| `codex/migration-script.md` | SQL migration up/down |
| `codex/deploy-script.ps1` | PowerShell deploy script |
| `codex/github-actions.yml` | CI/CD pipeline |

### Review & Quality (Claude)
| Template | Mục Đích |
|----------|----------|
| `review/code-review.md` | Code review checklist |
| `review/security-audit.md` | Security audit checklist |
| `review/perf-analysis.md` | Performance analysis |
| `review/adr-review.md` | ADR review |

### Design & A11y (Antigravity)
| Template | Mục Đích |
|----------|----------|
| `design/design-tokens.md` | Design token specification |
| `design/component-spec.md` | Component specification |
| `design/a11y-audit.md` | Accessibility audit checklist |
| `design/visual-regression.md` | Visual regression setup |

---

## Tooling & Integration

### VS Code / Visual Studio Extensions
- **GitHub Copilot** (Codex model) - Inline completion
- **Claude Dev** (Extension) - Chat trong IDE
- **Figma for VS Code** - Design handoff
- **Playwright Test** - E2E + Visual regression

### CLI Tools
```bash
# Codex CLI (nếu có)
codex generate --template crud-module --name RoomType --fields "Code:string,Name:string,Capacity:int,BasePrice:decimal"

# Claude CLI (anthropic)
claude review --file ContractService.cs --focus security,performance

# Antigravity (Figma Plugin / CLI)
antigravity audit --url https://staging-ktx.thanhdong.edu.vn --standard wcag21aa
antigravity tokens --export css,scss,figma
```

### Shared Context (Context Engineering)
```markdown
# Project Context File (CLAUDE.md / AGENTS.md)
- Project overview, tech stack, conventions
- Database schema (ERD link)
- API spec (Swagger link)
- Design system (Figma link)
- Coding standards
- Common patterns (Repository, Service, Result, Validation)
- Team preferences
```

---

## Cost & Token Management

| Agent | Typical Use | Est. Tokens/Task | Cost Optimization |
|-------|-------------|------------------|-------------------|
| **Claude** | Design, Review, Doc, Debug | 10k-50k | Cache prompts, use haiku cho simple tasks |
| **Codex** | Code Gen, Test Gen, Scripts | 5k-30k | Batch related tasks, reuse context |
| **Antigravity** | Design, A11y, Visual | 5k-20k | Batch component audits |

**Monthly Budget Estimate** (Team 3 dev + AI):
- Claude Opus: ~$50-100/tháng (review, design)
- Codex: ~$30-50/tháng (code gen - included in GH Copilot)
- Antigravity: ~$20-40/tháng (design/a11y tools)

---

## Governance & Safety

### Do's ✅
- Sử dụng AI cho **acceleration**, không phải **substitution** của tư duy
- **Review mọi output** trước khi commit
- Chia sẻ **context tối thiểu cần thiết** (không share secrets, PII)
- Version control **prompt templates** trong repo
- Track **AI-generated code** với comment `// Generated by Codex` hoặc commit message `[AI]`

### Don'ts ❌
- Không commit code AI-generated **chưa review/test**
- Không share **production secrets, DB credentials, PII** vào prompt
- Không để AI **quyết định kiến trúc quan trọng** mà không có human oversight
- Không dùng AI cho **compliance/legal decisions** (GDPR, Luật giao dịch điện tử)
- Không skip **security review** vì "AI đã check"

### Audit Trail
```yaml
# .ai-audit.yml (track trong repo)
generations:
  - date: 2024-07-15
    agent: Codex
    task: "Generate RoomType CRUD module"
    files: [RoomType.cs, RoomTypeRepository.cs, RoomTypeService.cs, RoomTypeController.cs, Views/RoomType/*]
    reviewer: "Tech Lead"
    status: "Approved"
  - date: 2024-07-16
    agent: Claude
    task: "Security audit ContractController"
    findings: ["Potential IDOR in GetContract", "Missing rate limit on Sign"]
    status: "Fixed in PR #45"
```

---

## Onboarding New Team Members (with AI)

```markdown
# Day 1: AI-Assisted Onboarding

1. **Claude** explains:
   - Project architecture (read CLAUDE.md)
   - Database schema (ERD walkthrough)
   - Coding patterns (show examples)
   - Deployment flow

2. **Codex** helps:
   - Setup dev environment (generate setup script)
   - Run first migration
   - Create first feature branch
   - Generate a sample CRUD để hiểu pattern

3. **Antigravity** shows:
   - Design system (Figma link)
   - Component library (Storybook/localhost)
   - Accessibility standards
   - How to run visual regression tests
```

---

## Liên Kết
- [[project-overview]] - Tổng quan dự án
- [[sdlc-plan]] - SDLC phases với AI integration
- [[tech-stack]] - Tools & frameworks
- [[deployment-plan]] - CI/CD với AI scripts