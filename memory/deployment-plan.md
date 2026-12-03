---
name: deployment-plan
description: Kế hoạch triển khai (Deployment) cho QLKTX
metadata:
  type: project
---

# Kế Hoạch Triển Khai - Website QLKTX TDU

## Mô Hình Triển Khai

```
┌─────────────────────────────────────────────────────────────────┐
│                    PRODUCTION ENVIRONMENT                       │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐         │
│  │  Load       │    │  Web Server │    │  Database   │         │
│  │  Balancer   │───▶│  (IIS 10)   │───▶│  SQL Server │         │
│  │  (Optional) │    │  x2+ Node   │    │  2019       │         │
│  └─────────────┘    └─────────────┘    └─────────────┘         │
│                            │                    │                │
│                     ┌──────┴──────┐    ┌──────┴──────┐         │
│                     │  File Share │    │  Backup     │         │
│                     │  (Logs,     │    │  Storage    │         │
│                     │   Uploads)  │    │  (Local+Cloud)         │
│                     └─────────────┘    └─────────────┘         │
└─────────────────────────────────────────────────────────────────┘
```

---

## Cấu Hình Hạ Tầng (Infrastructure)

### Production Server (Minimum)
| Thành Phần | Spec Khuyến Nghị | Ghi Chú |
|------------|------------------|---------|
| **OS** | Windows Server 2022 Datacenter | Core edition tiết kiệm resource |
| **CPU** | 4 vCPU (Intel Xeon / AMD EPYC) | 8 vCPU cho high availability |
| **RAM** | 16 GB | 32 GB cho production really |
| **Disk C:** | 100 GB SSD | OS + IIS + Logs |
| **Disk D:** | 200 GB SSD | Database files (MDF/LDF) |
| **Disk E:** | 100 GB SSD | Backup, Uploads, Temp |
| **Network** | 1 Gbps internal, Public IP | DMZ network segment |

### Database Server (Separate - Recommended)
| Thành Phần | Spec |
|------------|------|
| **OS** | Windows Server 2022 |
| **CPU** | 4-8 vCPU |
| **RAM** | 32-64 GB (SQL Server loves RAM) |
| **Disk** | 500 GB NVMe (Data) + 200 GB NVMe (Log) + 200 GB (Backup) |
| **SQL Edition** | Standard (Enterprise nếu cần AlwaysOn) |

### High Availability (Optional - Phase 2)
- **Web**: 2+ nodes behind Load Balancer (ARR / NGINX / Azure LB)
- **DB**: AlwaysOn Availability Groups (2 replicas + 1 witness)
- **Session**: Redis / SQL Server Session State (shared)
- **Files**: DFS Replication / Azure Files / S3-compatible

---

## Cài Đặt Môi Trường (Environment Setup)

### 1. Windows Features (PowerShell)
```powershell
# Web Server (IIS) Role
Install-WindowsFeature -Name Web-Server,Web-WebServer,Web-Common-Http,Web-Default-Doc,Web-Dir-Browsing,Web-Http-Errors,Web-Static-Content,Web-Health,Web-Http-Logging,Web-Log-Libraries,Web-Request-Monitor,Web-Performance,Web-Stat-Compression,Web-Dyn-Compression,Web-Security,Web-Filtering,Web-Windows-Auth,Web-App-Dev,Web-Net-Ext45,Web-Net-Ext48,Web-Asp-Net45,Web-Asp-Net48,Web-ISAPI-Ext,Web-ISAPI-Filter,Web-Mgmt-Tools,Web-Mgmt-Console,Web-Mgmt-Compat,Web-Metabase,Web-Lgcy-Mgmt-Console,Web-Lgcy-Scripting,Web-Scripting-Tools,Web-Mgmt-Service -IncludeManagementTools

# .NET Framework 4.8
# Download và cài offline installer nếu không có internet

# URL Rewrite Module 2.1
# Download từ iis.net/downloads/microsoft/url-rewrite

# Web Deploy 4.0 (cho CI/CD)
```

### 2. SQL Server 2019 Setup
```sql
-- Cấu hình instance
-- Collation: Latin1_General_CI_AS (hoặc Vietnamese_CI_AS)
-- Max Memory: 80% RAM (ví dụ 24GB cho 32GB RAM)
-- Max Degree of Parallelism (MAXDOP): 4 (cho 4-8 core)
-- Cost Threshold for Parallelism: 50
-- Optimize for Ad hoc Workloads: ON
-- Backup Compression Default: ON
-- Fill Factor: 90% (default)

-- Tạo database
CREATE DATABASE QLKTX_TDU
ON PRIMARY (
    NAME = QLKTX_TDU_Data,
    FILENAME = 'D:\SQLData\QLKTX_TDU.mdf',
    SIZE = 500MB,
    MAXSIZE = UNLIMITED,
    FILEGROWTH = 100MB
)
LOG ON (
    NAME = QLKTX_TDU_Log,
    FILENAME = 'E:\SQLLogs\QLKTX_TDU.ldf',
    SIZE = 100MB,
    MAXSIZE = 2GB,
    FILEGROWTH = 50MB
)
COLLATE Vietnamese_CI_AS;

-- Tạo login cho App Pool
CREATE LOGIN [IIS APPPOOL\QLKTX_TDU] FROM WINDOWS;
USE QLKTX_TDU;
CREATE USER [IIS APPPOOL\QLKTX_TDU] FOR LOGIN [IIS APPPOOL\QLKTX_TDU];
ALTER ROLE db_owner ADD MEMBER [IIS APPPOOL\QLKTX_TDU];
```

### 3. IIS Configuration
```powershell
# Tạo Application Pool
New-WebAppPool -Name "QLKTX_TDU" -Force
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "managedRuntimeVersion" -Value "v4.0"
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "enable32BitAppOnWin64" -Value $false
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "managedPipelineMode" -Value "Integrated"
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "processModel.identityType" -Value "ApplicationPoolIdentity"
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "processModel.idleTimeout" -Value "00:00:00"  # No idle timeout
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "recycling.periodicRestart.time" -Value "23:00:00"  # Daily recycle
Set-ItemProperty IIS:\AppPools\QLKTX_TDU -Name "recycling.periodicRestart.memory" -Value 1024000  # 1GB

# Tạo Website
New-Website -Name "QLKTX_TDU" -Port 80 -HostHeader "ktx.thanhdong.edu.vn" -PhysicalPath "C:\inetpub\QLKTX_TDU" -ApplicationPool "QLKTX_TDU"

# Binding HTTPS (sau khi có cert)
New-WebBinding -Name "QLKTX_TDU" -IP "*" -Port 443 -HostHeader "ktx.thanhdong.edu.vn" -Protocol https
```

### 4. SSL Certificate
```powershell
# Option 1: Let's Encrypt (miễn phí) - dùng win-acme
# Option 2: Certificat trường (DigiCert, GlobalSign, etc.)
# Import vào Certificate Store (Local Machine > Personal)
# Bind vào IIS Site
```

---

## CI/CD Pipeline (GitHub Actions / Azure DevOps)

### Build Pipeline (build.yml)
```yaml
name: Build & Test
on:
  push:
    branches: [main, develop, release/*]
  pull_request:
    branches: [main, develop]

jobs:
  build:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'  # hoặc 4.8 cho MVC 5
      
      - name: Restore NuGet
        run: dotnet restore QLKTX.sln
      
      - name: Build
        run: dotnet build QLKTX.sln --configuration Release --no-restore
      
      - name: Run Unit Tests
        run: dotnet test QLKTX.Tests/QLKTX.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage" --results-directory TestResults
      
      - name: Code Analysis (SonarCloud)
        uses: SonarSource/sonarcloud-github-action@master
        env:
          SONAR_TOKEN: ${{ secrets.SONAR_TOKEN }}
      
      - name: Publish Artifact
        run: dotnet publish QLKTX.Web/QLKTX.Web.csproj -c Release -o ${{env.DOTNET_ROOT}}/publish --no-build
      
      - name: Upload Artifact
        uses: actions/upload-artifact@v4
        with:
          name: web-deploy-package
          path: ${{env.DOTNET_ROOT}}/publish
          retention-days: 7
```

### Deploy Pipeline (deploy.yml)
```yaml
name: Deploy to Staging/Production
on:
  workflow_dispatch:
    inputs:
      environment:
        type: choice
        options: [staging, production]
        required: true
      version:
        type: string
        required: false

jobs:
  deploy:
    runs-on: windows-latest
    environment: ${{ github.event.inputs.environment }}
    steps:
      - uses: actions/download-artifact@v4
        with:
          name: web-deploy-package
          path: ./publish
      
      - name: Deploy to IIS (Web Deploy)
        uses: azure/webapps-deploy@v2
        with:
          package: ./publish
          publish-profile: ${{ secrets.AZURE_WEBAPP_PUBLISH_PROFILE }}
      
      - name: Run DB Migration
        run: |
          # Execute migration scripts
          sqlcmd -S ${{ secrets.DB_SERVER }} -d QLKTX_TDU -U ${{ secrets.DB_USER }} -P ${{ secrets.DB_PASS }} -i ./migrations/latest.sql
      
      - name: Smoke Test
        run: |
          Invoke-WebRequest -Uri "https://ktx.thanhdong.edu.vn/health" -UseBasicParsing
      
      - name: Notify
        uses: slackapi/slack-github-action@v1.24.0
        with:
          channel-id: ${{ secrets.SLACK_CHANNEL }}
          slack-message: "Deployed ${{ github.event.inputs.environment }} successfully!"
```

---

## Database Migration Strategy

### Versioning
```
V1.0.0__Initial_Schema.sql          -- Baseline
V1.1.0__Add_RoomDevices.sql         -- Feature
V1.2.0__Add_Payment_Fields.sql      -- Feature
V1.3.0__Add_Indexes_Performance.sql -- Optimization
V2.0.0__MVC5_to_Core_Migration.sql  -- Major (future)
```

### Deployment Process
```powershell
# Pre-deploy checklist
1. Backup database (Full)
2. Run migration scripts in transaction (hoặc từng bước)
3. Verify schema version
4. Run post-deploy seed/data fix
5. Smoke test critical queries
6. Update __MigrationHistory table
```

### Rollback Plan
- Mỗi migration có script `DOWN` (rollback)
- Snapshot DB trước deploy (Azure: Point-in-time restore / On-prem: Snapshot/Backup)
- Test rollback trong Staging trước

---

## Monitoring & Observability

### Application Insights / Prometheus Metrics
| Metric | Target | Alert |
|--------|--------|-------|
| **Request Rate** | - | > 1000 req/min |
| **Response Time (p95)** | < 500ms | > 1s |
| **Error Rate** | < 0.1% | > 1% |
| **CPU Usage** | < 70% | > 85% |
| **Memory Usage** | < 80% | > 90% |
| **Disk Usage** | < 75% | > 85% |
| **DB Connection Pool** | < 80% | > 95% |
| **DB Query Time (p95)** | < 200ms | > 500ms |
| **Queue Length (Hangfire)** | < 10 | > 100 |

### Logging (Serilog → Seq / ELK)
```json
{
  "Timestamp": "2024-01-15T10:30:45.123Z",
  "Level": "Information",
  "MessageTemplate": "User {UserId} created contract {ContractCode} for room {RoomNumber}",
  "Properties": {
    "UserId": 123,
    "ContractCode": "HD-2024-0001",
    "RoomNumber": "A-101",
    "Action": "CreateContract",
    "CorrelationId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890"
  }
}
```

**Log Levels**:
- **Error**: Exception, failed payment, DB error
- **Warning**: Slow query, retry, deprecated API
- **Information**: Business events (login, create contract, payment)
- **Debug**: Detailed flow, SQL parameters

### Health Checks
```csharp
// /health endpoint
public class HealthCheckResponse
{
    public string Status { get; set; } // Healthy, Degraded, Unhealthy
    public Dictionary<string, ComponentHealth> Checks { get; set; }
    public DateTime CheckedAt { get; set; }
}

public class ComponentHealth
{
    public string Status { get; set; }
    public string Description { get; set; }
    public TimeSpan Duration { get; set; }
}

// Checks: Database, Redis, External APIs (VNPAY), Disk Space, Memory
```

---

## Backup & Disaster Recovery

### Backup Schedule
| Loại | Tần Suất | Lưu Trữ | Tool |
|------|----------|---------|------|
| **Full DB Backup** | Daily 02:00 | Local (7 ngày) + Cloud (30 ngày) | SQL Agent / Ola Hallengren |
| **Diff Backup** | 6h | Local (2 ngày) | SQL Agent |
| **Log Backup** | 15 phút | Local (1 ngày) | SQL Agent |
| **File Backup (Uploads)** | Daily 03:00 | Cloud (90 ngày) | Robocopy / Rclone / Azure Blob |
| **Config Backup** | On change | Git / Cloud | Script |

### Recovery Procedure
```markdown
## DR Runbook - Database Restore

### Scenario: Data corruption / Accidental delete
1. Identify last clean backup (Full + Diff + Logs)
2. Restore Full WITH NORECOVERY
3. Restore latest Diff WITH NORECOVERY
4. Restore Logs up to point-in-time WITH RECOVERY
5. Verify data integrity (DBCC CHECKDB)
6. Update connection strings if needed
7. Smoke test application
8. Notify stakeholders

### RTO Target: 4 hours
### RPO Target: 15 minutes (log backup frequency)

### Test Schedule: Monthly (First Saturday)
- Document actual RTO/RPO
- Update runbook if gaps found
```

---

## Security Hardening Checklist

### Server Level
- [ ] Windows Update tự động (security only)
- [ ] Firewall: Chỉ mở 80, 443 (web), 1433 (DB - internal only), 3389 (RDP - admin IP only)
- [ ] Disable TLS 1.0, 1.1 - chỉ TLS 1.2, 1.3
- [ ] Remove unused Windows features
- [ ] Audit Policy: Logon/Logoff, Object Access, Policy Change
- [ ] BitLocker trên ổ hệ thống

### IIS Level
- [ ] Request Filtering: Max URL length, Max query string, Block extensions (.config, .cs, .json)
- [ ] Remove Server header (`X-Powered-By`, `Server`)
- [ ] HSTS, CSP, X-Frame-Options, X-Content-Type-Options
- [ ] Dynamic IP Restriction (block brute force)
- [ ] Application Pool: Load User Profile = true, Identity = AppPoolIdentity

### Application Level
- [ ] HTTPS Only (RequireHttpsAttribute / HSTS)
- [ ] Anti-Forgery Token (ValidateAntiForgeryToken)
- [ ] Content Security Policy (CSP)
- [ ] Rate Limiting (login, register, API)
- [ ] Input Validation (FluentValidation + Model Binding)
- [ ] SQL Injection prevention (EF Core parameters / Stored Proc)
- [ ] XSS Prevention (Razor auto-encode, CSP)
- [ ] Secure Headers (NWebsec)

### Database Level
- [ ] TDE (Transparent Data Encryption) - Enterprise
- [ ] Always Encrypted cho cột nhạy cảm (CCCD, BankAccount)
- [ ] Row-Level Security cho dữ liệu SV
- [ ] Audit: Server Audit Specification (Login, Schema changes, Data access on sensitive tables)
- [ ] Principle of least privilege (App pool user chỉ db_owner trên DB app)

---

## Go-Live Checklist

### Pre-Go-Live (T-1 tuần)
- [ ] UAT signed off bởi BQL & SV 대표
- [ ] Performance test passed (100 concurrent users)
- [ ] Security scan passed (OWASP ZAP, no High/Critical)
- [ ] Backup restored successfully in test env
- [ ] DNS record created (ktx.thanhdong.edu.vn → Public IP)
- [ ] SSL cert installed & tested (SSL Labs A+)
- [ ] Monitoring alerts configured & tested
- [ ] Runbook printed/accessible offline
- [ ] On-call schedule confirmed

### Go-Live Day (T-0)
| Time | Activity | Owner |
|------|----------|-------|
| 08:00 | Final backup Production DB | DBA |
| 08:30 | Deploy code + Run migrations | DevOps + Dev |
| 09:00 | Smoke test critical flows | QA |
| 09:30 | UAT nhanh với 2-3 BQL key users | PM + BQL |
| 10:00 | DNS switch / Enable HTTPS | DevOps |
| 10:30 | Monitor logs, metrics | DevOps |
| 11:00 | Announce to users (Email/Zalo) | PM |
| 12:00 | Lunch break (monitoring continues) | - |
| 14:00 | Check error rates, performance | DevOps |
| 17:00 | End-of-day review | Team |

### Post-Go-Live (T+1 đến T+7)
- [ ] Daily standup 15p review issues
- [ ] Hypercare support: Dev on-call 24/7 first 3 ngày
- [ ] Collect user feedback (Form + Direct)
- [ ] Hotfix process: Critical → 4h, High → 1 ngày
- [ ] Performance tuning based on real traffic
- [ ] Week 1 retrospective

---

## Liên Kết
- [[project-overview]] - Tổng quan
- [[tech-stack]] - Công nghệ triển khai
- [[sdlc-plan]] - Timeline deployment
- [[database-design]] - DB setup scripts
- [[api-design]] - Health check endpoints