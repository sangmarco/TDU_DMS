---
name: tech-stack
description: Chi tiết công nghệ sử dụng cho dự án QLKTX
metadata:
  type: reference
---

# Công Nghệ Sử Dụng - Website QLKTX TDU

## Backend Framework
### ASP.NET MVC 5
- **Phiên bản**: .NET Framework 4.7.2+ / .NET 6+ (khuyến nghị migrate)
- **Kiến trúc**: Model-View-Controller
- **Ưu điểm**:
  - Tách biệt rõ ràng: Business Logic (Model), UI (View), Điều hướng (Controller)
  - Attribute Routing - định tuyến linh hoạt
  - Razor View Engine - cú pháp gọn nhẹ
  - Identity Framework - xác thực/phân quyền built-in
  - Async/Await - xử lý bất đồng bộ
  - Tích hợp Entity Framework, Web API
  - Cộng đồng lớn, tài liệu phong phú Microsoft Learn

## Frontend
### Bootstrap 5.x
- Responsive grid system (mobile-first)
- Component library: Navbar, Modal, Form, Table, Card, Alert, Pagination
- Utility classes cho spacing, typography, flexbox
- Tùy biến qua Sass variables
- RTL support

### HTML5 & CSS3
- Semantic HTML: `<header>`, `<main>`, `<section>`, `<footer>`, `<article>`
- CSS Custom Properties (variables) cho theming
- Flexbox/Grid layout
- Media queries responsive
- Animations/transitions mượt mà

### JavaScript (Vanilla + jQuery optional)
- AJAX/Fetch API cho gọi API không reload trang
- Validation client-side
- Dynamic UI updates
- Chart.js cho báo cáo thống kê (tùy chọn)

## Database
### SQL Server 2019
- **Edition**: Developer / Express / Standard
- **Tính năng chính**:
  - In-Memory OLTP - hiệu năng cao cho transaction
  - Columnstore Index - tối ưu analytical queries
  - Always Encrypted - bảo mật cột nhạy cảm
  - Row-Level Security - phân quyền cấp dòng
  - Data Masking - che dữ liệu nhạy cảm
  - Big Data Clusters - tích hợp Spark/HDFS (nâng cao)
  - Intelligent Query Processing - auto-tuning
  - JSON support - lưu cấu trúc linh hoạt

### Entity Framework 6 / EF Core
- Code-First hoặc Database-First
- Migrations quản lý schema
- LINQ to Entities
- Change tracking, lazy/eager loading

## Bảo Mật
- **SSL/TLS**: HTTPS bắt buộc (Let's Encrypt hoặc cert trang trí)
- **Authentication**: ASP.NET Identity (Cookie-based) + JWT cho API
- **Authorization**: Role-based (Admin, BQL_KTX, SinhVien) + Policy-based
- **Data Protection**: 
  - Mã hóa mật khẩu (PBKDF2/BCrypt)
  - Always Encrypted cho CCCD, tài khoản ngân hàng
  - Row-Level Security cho dữ liệu sinh viên
- **OWASP Top 10**: XSS, CSRF, SQL Injection prevention
- **Audit Log**: Ghi log mọi thao tác CRUD quan trọng

## DevOps & Triển Khai
### Môi Trường
- **Development**: Visual Studio 2022 + SQL Server Express + IIS Express
- **Staging**: Windows Server + IIS + SQL Server Developer
- **Production**: Windows Server 2019/2022 + IIS 10 + SQL Server 2019

### CI/CD (Khuyến Nghị)
- **Source Control**: Git (GitHub/GitLab/Azure DevOps)
- **Build**: GitHub Actions / Azure Pipelines
- **Deploy**: Web Deploy / Docker (nếu containerize)
- **Monitoring**: Application Insights / ELK Stack

## Thư Viện Hỗ Trợ
| Thư Viện | Mục Đích |
|----------|----------|
| EPPlus / ClosedXML | Export Excel báo cáo |
| iTextSharp / QuestPDF | Export PDF hợp đồng, hóa đơn |
| MailKit / FluentEmail | Gửi email thông báo |
| Serilog / NLog | Logging có cấu trúc |
| FluentValidation | Validation server-side |
| AutoMapper | Map DTO ↔ Entity |
| Hangfire / Quartz | Background jobs (nhắc nhở, sync) |

## Kiến Trúc Hệ Thống
```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│   Client    │────▶│  IIS/Web    │────▶│  SQL Server │
│  (Browser)  │     │  Server     │     │  2019       │
└─────────────┘     └─────────────┘     └─────────────┘
                           │
                    ┌──────┴──────┐
                    ▼             ▼
              ┌─────────┐  ┌─────────┐
              │  App    │  │ Background│
              │  Pool   │  │  Jobs    │
              └─────────┘  └─────────┘
```

## Yêu Cầu Hạ Tầng
| Thành Phần | Khuyến Nghị Tối Thiểu |
|------------|----------------------|
| CPU | 2 cores (4 cores khuyến nghị) |
| RAM | 8 GB (16 GB cho production) |
| Disk | 100 GB SSD (OS + DB + Logs) |
| Network | 100 Mbps internal, public IP cho web |
| OS | Windows Server 2019/2022 Standard |

## Migration Path (Tương Lai)
- **ASP.NET MVC 5** → **ASP.NET Core 8+** (LTS)
- **EF 6** → **EF Core 8+**
- **SQL Server** → **Azure SQL / PostgreSQL** (cross-platform)
- **IIS** → **Kubernetes / Azure App Service / Docker**

## Liên Kết
- [[project-overview]] - Tổng quan dự án
- [[database-design]] - Thiết kế CSDL chi tiết
- [[sdlc-plan]] - Kế hoạch SDLC