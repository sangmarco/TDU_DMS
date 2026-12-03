---
name: testing-plan
description: Test Strategy, Test Cases, Automation Setup cho QLKTX
metadata:
  type: project
---

# Test Strategy & Plan - Website QLKTX TDU

## Test Approach Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                    TEST PYRAMID                                 │
│                                                                 │
│                    ▲                                            │
│                   / \          E2E Tests (10%)                 │
│                  /   \         - Critical user journeys        │
│                 /_____\        - Playwright/Selenium           │
│                /       \                                       │
│               /         \     Integration Tests (20%)          │
│              /           \    - API endpoints, DB, Ext APIs   │
│             /             \   - WebApplicationFactory          │
│            /_______________\                                  │
│           /                 \  Unit Tests (70%)               │
│          /                   \ - Services, Repositories       │
│         /                     \ - Pure logic, Helpers         │
│        /_______________________\ - xUnit, Moq, FluentAssert  │
└─────────────────────────────────────────────────────────────────┘
```

## Test Levels & Scope

### 1. Unit Tests (Target: ≥ 80% Coverage)

| Layer | What to Test | Tools | Naming Convention |
|-------|--------------|-------|-------------------|
| **Services** | Business logic, validation, calculations, state transitions | xUnit, Moq, FluentAssertions, AutoFixture | `*ServiceTests.cs` |
| **Repositories** | Query building, mapping, edge cases (null, empty) | xUnit, EF Core InMemory / TestContainers | `*RepositoryTests.cs` |
| **Helpers/Utils** | Date calc, VNĐ format, string manipulation, encryption | xUnit | `*HelperTests.cs` |
| **ViewModels/DTOs** | Validation attributes, mapping | xUnit | `*ViewModelTests.cs` |

**Example Test Structure:**
```csharp
// ContractServiceTests.cs
public class ContractServiceTests
{
    private readonly Mock<IContractRepository> _contractRepoMock;
    private readonly Mock<IRoomRepository> _roomRepoMock;
    private readonly Mock<IStudentRepository> _studentRepoMock;
    private readonly ContractService _sut;

    public ContractServiceTests()
    {
        _contractRepoMock = new Mock<IContractRepository>();
        _roomRepoMock = new Mock<IRoomRepository>();
        _studentRepoMock = new Mock<IStudentRepository>();
        _sut = new ContractService(_contractRepoMock.Object, _roomRepoMock.Object, _studentRepoMock.Object);
    }

    [Theory]
    [AutoData] // AutoFixture generates test data
    public async Task CreateContractAsync_ValidRegistration_ReturnsContract(
        Registration registration, Room room, Student student)
    {
        // Arrange
        registration.Status = RegistrationStatus.Approved;
        registration.AssignedRoomId = room.Id;
        _contractRepoMock.Setup(x => x.AddAsync(It.IsAny<Contract>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contract c, CancellationToken _) => c);
        _roomRepoMock.Setup(x => x.GetByIdAsync(room.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);
        _studentRepoMock.Setup(x => x.GetByIdAsync(student.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(student);

        // Act
        var result = await _sut.CreateContractAsync(registration.Id, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.StudentId.Should().Be(student.Id);
        result.Value.RoomId.Should().Be(room.Id);
        result.Value.Status.Should().Be(ContractStatus.Active);
        
        _contractRepoMock.Verify(x => x.AddAsync(It.IsAny<Contract>(), It.IsAny<CancellationToken>()), Times.Once);
        _roomRepoMock.Verify(x => x.UpdateAsync(It.Is<Room>(r => r.Status == RoomStatus.Occupied), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateContractAsync_RegistrationNotApproved_ReturnsFailure()
    {
        // Arrange
        var registration = new Registration { Id = 1, Status = RegistrationStatus.Pending };

        // Act
        var result = await _sut.CreateContractAsync(registration.Id, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("RegistrationNotApproved");
    }
}
```

### 2. Integration Tests (Target: Critical Paths)

| Area | Test Scenarios | Tools |
|------|----------------|-------|
| **API Controllers** | Full request→response, model binding, auth, validation | WebApplicationFactory, xUnit |
| **Database** | Migrations, constraints, transactions, stored procs | TestContainers (SQL Server), Respawn |
| **External APIs** | VNPAY IPN, Email sending, SMS | WireMock, MockHttp |
| **Auth** | Login, JWT refresh, role policies, cookie auth | WebApplicationFactory + custom auth handler |

**Example Integration Test:**
```csharp
// ContractsControllerIntegrationTests.cs
public class ContractsControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public ContractsControllerIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        // Seed test data
        _factory.SeedTestData();
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("BQL_KTX")]
    public async Task GetContracts_AuthorizedRole_ReturnsOk(string role)
    {
        // Arrange
        var token = _factory.GetAuthToken(role);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/contracts?page=1&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<ContractDto>>>();
        content.Success.Should().BeTrue();
        content.Data.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetContracts_StudentRole_ReturnsOnlyOwnContracts()
    {
        // Arrange
        var token = _factory.GetAuthToken("SinhVien", studentId: 123);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/contracts");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<ContractDto>>>();
        content.Data.Items.Should().AllSatisfy(c => c.StudentId.Should().Be(123));
    }
}
```

### 3. End-to-End Tests (Target: Critical User Journeys)

| Journey | Priority | Tool | Test Data |
|---------|----------|------|-----------|
| **SV: Đăng ký → Duyệt → Ký HD → Thanh toán → Nhận phòng** | P0 (Critical) | Playwright | 3 SV, 2 phòng trống |
| **BQL: Tạo kỳ DK → Duyệt đăng ký → Phân phòng → Tạo HD** | P0 | Playwright | 1 BQL, 1 kỳ, 5 SV |
| **SV: Gửi yêu cầu sửa chữa → BQL phân công → Hoàn thành → Đánh giá** | P1 | Playwright | 1 SV, 1 request |
| **BQL: Ghi chỉ số điện/nước → Tạo hóa đơn → SV thanh toán VNPAY** | P1 | Playwright | 1 phòng, 1 kỳ |
| **Admin: Tạo user BQL → Phân quyền → Audit log** | P2 | Playwright | 1 Admin |

**Playwright Test Example:**
```typescript
// tests/e2e/student-registration-flow.spec.ts
import { test, expect } from '@playwright/test';

test.describe('Student Registration Flow', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/Account/Login');
    await page.fill('#UserName', 'SV001234');
    await page.fill('#Password', 'Test@123');
    await page.click('button[type="submit"]');
    await expect(page).toHaveURL('/Student/Dashboard');
  });

  test('Complete registration to room assignment', async ({ page }) => {
    // 1. Navigate to room search
    await page.click('a[href="/Student/RoomSearch"]');
    await expect(page.locator('.room-card')).toHaveCountGreaterThan(0);

    // 2. Filter and select room
    await page.selectOption('#AreaId', '1'); // Khu A
    await page.selectOption('#RoomTypeId', '2'); // Phòng đôi
    await page.click('button:has-text("Tìm kiếm")');
    
    const firstAvailableRoom = page.locator('.room-card:has(.bg-success)').first();
    const roomNumber = await firstAvailableRoom.locator('.room-number').textContent();
    await firstAvailableRoom.click('button:has-text("Đăng ký")');

    // 3. Fill registration form
    await expect(page).toHaveURL(/\/Student\/Registration\/Create/);
    await page.selectOption('#RegistrationPeriodId', { label: 'Học kỳ 1 2024' });
    await page.fill('#Notes', 'Muốn ở gần bạn thân');
    await page.click('button:has-text("Gửi đăng ký")');

    // 4. Verify success
    await expect(page.locator('.toast-success')).toContainText('Đăng ký thành công');
    
    // 5. Wait for approval (simulate BQL action in test setup)
    // ... BQL approval via API or separate test
    
    // 6. Student views contract
    await page.click('a[href="/Student/Contracts"]');
    await expect(page.locator('table tbody tr')).toHaveCount(1);
    await expect(page.locator(`td:has-text("${roomNumber}")`)).toBeVisible();
  });
});
```

---

## Test Data Management

### Strategy
```
┌──────────────────────────────────────────────────────────────┐
│                    TEST DATA LAYERS                          │
├──────────────────────────────────────────────────────────────┤
│  1. STATIC SEED (Migration)                                  │
│     - Roles, RoomTypes, InvoiceTypes, Areas (reference data) │
│     - Run once per test DB creation                          │
├──────────────────────────────────────────────────────────────┤
│  2. SCENARIO SEED (Per Test Class/Suite)                     │
│     - Builders/Factories: StudentBuilder, RoomBuilder, etc.  │
│     - Isolated per test class (transaction rollback)         │
├──────────────────────────────────────────────────────────────┤
│  3. INLINE TEST DATA (Per Test Method)                       │
│     - AutoFixture for anonymous data                         │
│     - Explicit values for business rule verification         │
└──────────────────────────────────────────────────────────────┘
```

### Test Data Builders (C#)
```csharp
// TestData/Builders/StudentBuilder.cs
public class StudentBuilder
{
    private Student _student = new()
    {
        UserName = "SV" + Random.Shared.Next(100000, 999999),
        Email = $"sv{Random.Shared.Next(100000)}@student.tdu.edu.vn",
        FullName = "Test Student",
        PhoneNumber = "09" + Random.Shared.Next(10000000, 99999999),
        RoleId = 3, // SinhVien
        IsActive = true,
        IsEmailConfirmed = true,
        StudentCode = "SV" + Random.Shared.Next(100000, 999999),
        Department = "CNTT",
        ClassName = "CNTT-K64",
        CreatedAt = DateTime.UtcNow
    };

    public StudentBuilder WithCode(string code) { _student.StudentCode = code; return this; }
    public StudentBuilder WithName(string name) { _student.FullName = name; return this; }
    public StudentBuilder Inactive() { _student.IsActive = false; return this; }
    public StudentBuilder InClass(string className) { _student.ClassName = className; return this; }
    public Student Build() => _student;
}

// Usage in tests
var student = new StudentBuilder().WithCode("SV001234").InClass("CNTT-K64").Build();
```

### Database Reset Strategy
```csharp
// TestBase.cs - Base class for integration tests
public abstract class TestBase : IAsyncLifetime
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly IServiceScope Scope;
    protected readonly ApplicationDbContext DbContext;

    protected TestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Scope = factory.Services.CreateScope();
        DbContext = Scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    public async Task InitializeAsync()
    {
        // Respawn: Fast DB reset (truncates tables, resets identity)
        var checkpoint = new Checkpoint
        {
            TablesToIgnore = new[] { "__EFMigrationsHistory", "Roles", "RoomTypes", "InvoiceTypes", "Areas" },
            DbAdapter = DbAdapter.SqlServer
        };
        await checkpoint.Reset(DbContext.Database.GetConnectionString());
        
        // Reseed reference data
        await SeedReferenceDataAsync();
    }

    public Task DisposeAsync() => Scope.DisposeAsync().AsTask();
}
```

---

## Test Categories & Tags

```csharp
// Traits for filtering
[Trait("Category", "Unit")]
[Trait("Category", "Integration")]
[Trait("Category", "E2E")]
[Trait("Priority", "P0")] // Critical
[Trait("Priority", "P1")] // High
[Trait("Priority", "P2")] // Medium
[Trait("Module", "Auth")]
[Trait("Module", "Rooms")]
[Trait("Module", "Contracts")]
[Trait("Module", "Invoices")]
[Trait("Module", "Maintenance")]
[Trait("Module", "Notifications")]
```

**Run Commands:**
```bash
# Unit tests only (fast)
dotnet test --filter "Category=Unit"

# Integration tests
dotnet test --filter "Category=Integration"

# Critical path only
dotnet test --filter "Priority=P0"

# Specific module
dotnet test --filter "Module=Contracts"

# CI Pipeline stages
# Stage 1: Unit (every PR)
# Stage 2: Integration (merge to develop)
# Stage 3: E2E (nightly / release candidate)
```

---

## Test Coverage Requirements

| Metric | Target | Tool | Enforcement |
|--------|--------|------|-------------|
| **Line Coverage** | ≥ 80% | coverlet + ReportGenerator | Fail build if < 80% |
| **Branch Coverage** | ≥ 70% | coverlet | Warning if < 70% |
| **Critical Modules** | ≥ 90% | coverlet | Contracts, Invoices, Payments |
| **Mutation Testing** | ≥ 60% | Stryker.NET | Nightly run |

**Coverage Config (coverlet.runsettings):**
```xml
<RunSettings>
  <DataCollectionRunSettings>
    <DataCollectors>
      <DataCollector friendlyName="XPlat code coverage">
        <Configuration>
          <Format>cobertura,opencover,json</Format>
          <ExcludeByAttribute>Obsolete,GeneratedCode,CompilerGenerated</ExcludeByAttribute>
          <Exclude>[*]*.Migrations.*</Exclude>
          <Exclude>[*]*.Views.*</Exclude>
          <Exclude>[*]*.Program*</Exclude>
          <IncludeTestAssembly>false</IncludeTestAssembly>
          <SkipAutoProps>true</SkipAutoProps>
          <DeterministicReport>true</DeterministicReport>
        </Configuration>
      </DataCollector>
    </DataCollectors>
  </DataCollectionRunSettings>
</RunSettings>
```

---

## CI/CD Integration

### GitHub Actions Workflow (`.github/workflows/test.yml`)
```yaml
name: Test Pipeline

on:
  push:
    branches: [main, develop, release/*]
  pull_request:
    branches: [main, develop]

jobs:
  unit-tests:
    name: Unit Tests
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'
      - name: Restore
        run: dotnet restore QLKTX.sln
      - name: Build
        run: dotnet build QLKTX.sln --configuration Release --no-restore
      - name: Run Unit Tests
        run: dotnet test QLKTX.Tests/QLKTX.Tests.csproj --configuration Release --no-build --filter "Category=Unit" --collect:"XPlat Code Coverage" --results-directory TestResults
      - name: Upload Coverage
        uses: codecov/codecov-action@v4
        with:
          files: ./TestResults/**/coverage.cobertura.xml
          flags: unittests

  integration-tests:
    name: Integration Tests
    runs-on: windows-latest  # SQL Server container needs Windows or use Linux SQL image
    services:
      sqlserver:
        image: mcr.microsoft.com/mssql/server:2019-latest
        env:
          SA_PASSWORD: "Test@123456"
          ACCEPT_EULA: "Y"
        ports:
          - 1433:1433
        options: >-
          --health-cmd "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P Test@123456 -Q 'SELECT 1'"
          --health-interval 10s
          --health-timeout 5s
          --health-retries 10
    steps:
      - uses: actions/checkout@v4
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'
      - name: Run Integration Tests
        run: dotnet test QLKTX.IntegrationTests/QLKTX.IntegrationTests.csproj --configuration Release --filter "Category=Integration"
        env:
          ConnectionStrings__Default: "Server=localhost;Database=QLKTX_Test;User=sa;Password=Test@123456;TrustServerCertificate=True"

  e2e-tests:
    name: E2E Tests
    runs-on: ubuntu-latest
    needs: [unit-tests, integration-tests]
    if: github.event_name == 'push' || github.event.pull_request.head.ref == 'release/*'
    steps:
      - uses: actions/checkout@v4
      - name: Deploy to Staging
        uses: azure/webapps-deploy@v2
        with:
          publish-profile: ${{ secrets.STAGING_PUBLISH_PROFILE }}
      - name: Setup Node
        uses: actions/setup-node@v4
        with:
          node-version: '20'
      - name: Install Playwright
        run: npx playwright install --with-deps chromium
      - name: Run E2E Tests
        run: npx playwright test --project=chromium
        env:
          BASE_URL: https://staging-ktx.thanhdong.edu.vn
      - name: Upload Playwright Report
        uses: actions/upload-artifact@v4
        if: always()
        with:
          name: playwright-report
          path: playwright-report/
```

---

## Security Testing

| Test Type | Tool | Frequency | Scope |
|-----------|------|-----------|-------|
| **SAST** | SonarCloud / CodeQL | Every PR | Source code |
| **DAST** | OWASP ZAP | Nightly / Pre-release | Running app (Staging) |
| **Dependency Scan** | GitHub Dependabot / Snyk | Daily | NuGet packages |
| **Secret Scan** | GitLeaks / TruffleHog | Every PR | Git history |
| **Penetration Test** | Manual / External | Quarterly / Major release | Full app |

**OWASP ZAP Baseline Scan:**
```yaml
# .github/workflows/security-zap.yml
- name: OWASP ZAP Baseline Scan
  uses: zaproxy/action-baseline@v0.12.0
  with:
    target: 'https://staging-ktx.thanhdong.edu.vn'
    rules: |
      - 10096: WARN  # Server Leaks Version
      - 10038: WARN  # Content Security Policy
      - 90019: FAIL  # SQL Injection
      - 90020: FAIL  # XSS Reflected
      - 90022: FAIL  # XSS Stored
```

---

## Performance Testing

| Test | Tool | Target | When |
|------|------|--------|------|
| **Load Test** | k6 | 100 concurrent users, 5 min | Pre-release |
| **Stress Test** | k6 | Ramp to 500 users, find breaking point | Quarterly |
| **Soak Test** | k6 | 50 users, 2 hours | Monthly |
| **DB Query Perf** | SQL Query Store / pg_stat_statements | p95 < 200ms | Continuous |

**k6 Script Example:**
```javascript
// tests/performance/load-test.js
import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate } from 'k6/metrics';

const errorRate = new Rate('errors');

export const options = {
  stages: [
    { duration: '2m', target: 50 },   // Ramp up
    { duration: '5m', target: 100 },  // Stay at 100
    { duration: '2m', target: 0 },    // Ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<500'], // 95% requests < 500ms
    http_req_failed: ['rate<0.01'],   // Error rate < 1%
    errors: ['rate<0.01'],
  },
};

const BASE_URL = 'https://staging-ktx.thanhdong.edu.vn';
const TOKEN = __ENV.AUTH_TOKEN;

export default function () {
  const headers = {
    'Authorization': `Bearer ${TOKEN}`,
    'Content-Type': 'application/json',
  };

  // Critical endpoints
  const endpoints = [
    '/api/v1/students?page=1&pageSize=20',
    '/api/v1/rooms?areaId=1&status=Available',
    '/api/v1/contracts?page=1&pageSize=10',
    '/api/v1/invoices/my',
    '/api/v1/notifications/unread-count',
  ];

  for (const endpoint of endpoints) {
    const res = http.get(`${BASE_URL}${endpoint}`, { headers });
    check(res, { 'status 200': (r) => r.status === 200 });
    errorRate.add(res.status !== 200);
  }

  sleep(1);
}
```

---

## Accessibility Testing

| Level | Tool | Scope | Frequency |
|-------|------|-------|-----------|
| **Automated** | axe-core (Playwright) | All pages | Every PR |
| **Automated** | Lighthouse CI | Key pages | Nightly |
| **Manual** | NVDA + Chrome / VoiceOver + Safari | Critical flows | Pre-release |
| **Audit** | WCAG 2.1 AA Checklist | Full app | Quarterly |

**Playwright + axe Example:**
```typescript
// tests/a11y/accessibility.spec.ts
import { test, expect } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

const pages = [
  { name: 'Student Login', url: '/Account/Login', role: 'public' },
  { name: 'Student Dashboard', url: '/Student/Dashboard', role: 'student' },
  { name: 'Room Search', url: '/Student/RoomSearch', role: 'student' },
  { name: 'Admin Dashboard', url: '/Admin', role: 'admin' },
  { name: 'BQL Contracts', url: '/BQL/Contracts', role: 'bql' },
];

for (const page of pages) {
  test(`${page.name} - WCAG 2.1 AA`, async ({ page: pwPage }) => {
    await pwPage.goto(page.url);
    // Login if needed
    if (page.role !== 'public') {
      await loginAs(pwPage, page.role);
    }
    
    const results = await new AxeBuilder({ page: pwPage })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
      .analyze();
    
    expect(results.violations).toEqual([]);
  });
}
```

---

## Test Documentation & Reporting

### Test Case Template (Markdown)
```markdown
## TC-CTR-001: Tạo hợp đồng từ đăng ký đã duyệt

**Module:** Contracts  
**Priority:** P0  
**Preconditions:** 
- Có 1 đăng ký ở trạng thái "Approved" với phòng đã phân bổ
- Phòng ở trạng thái "Available"

**Test Steps:**
1. Gọi API POST /api/v1/contracts với registrationId hợp lệ
2. Kiểm tra response 201 Created
3. Kiểm tra Contract.Status = "Active"
4. Kiểm tra Room.Status = "Occupied"
5. Kiểm tra CurrentOccupancy tăng 1
6. Kiểm tra AuditLog ghi nhận hành động

**Expected Result:** Hợp đồng được tạo, phòng chuyển sang "Occupied"

**Test Data:** RegistrationBuilder.Approved().WithAssignedRoom().Build()

**Automation:** Integration Test (ContractsControllerIntegrationTests.CreateContract_ApprovedRegistration_ReturnsContract)
```

### Test Run Report
```
## Test Execution Report - Sprint 3
**Date:** 2024-08-15
**Build:** v1.3.0-rc.2
**Environment:** Staging

| Category | Total | Passed | Failed | Skipped | Coverage |
|----------|-------|--------|--------|---------|----------|
| Unit | 452 | 448 | 2 | 2 | 83.2% |
| Integration | 87 | 85 | 1 | 1 | N/A |
| E2E | 12 | 11 | 1 | 0 | N/A |
| **Total** | **551** | **544** | **4** | **3** | **83.2%** |

**Failed Tests:**
1. Unit: InvoiceServiceTests.GenerateMonthlyInvoices_OverlappingPeriod_Throws
   - Reason: Date comparison bug in service
   - Fix: PR #234
2. Integration: InvoicesControllerIntegrationTests.VNPayIPN_ValidChecksum_ReturnsOk
   - Reason: VNPAY sandbox config mismatch
   - Fix: Update test config
3. E2E: StudentPaymentFlow.spec.ts
   - Reason: Flaky VNPAY redirect
   - Fix: Add waitForNavigation

**Coverage by Module:**
- Contracts: 91.5% ✅
- Invoices: 88.2% ✅
- Rooms: 85.7% ✅
- Students: 82.1% ✅
- Maintenance: 79.3% ⚠️ (target 80%)
- Notifications: 76.8% ⚠️
```

---

## Defect Management

### Bug Report Template
```markdown
## Bug: [Module] Short Description

**Severity:** Critical / High / Medium / Low
**Priority:** P0 / P1 / P2 / P3
**Environment:** Dev / Staging / Production
**Build:** v1.x.x

**Steps to Reproduce:**
1. 
2. 
3. 

**Expected Behavior:**
 
**Actual Behavior:**

**Screenshots/Logs:**
 
**Root Cause (if known):**

**Suggested Fix:**

**Test Case to Add (Regression):**
```

### Bug Triage Process
```
New Bug → Triage (PM + Tech Lead) → Assign → Fix → Code Review → Test → Deploy Staging → Verify → Close
    │
    └─ Severity: Critical (data loss, security, payment) → Fix within 4 hours
       High (major feature broken) → Fix within 24 hours
       Medium (minor feature, workaround exists) → Next sprint
       Low (cosmetic, enhancement) → Backlog
```

---

## Test Environments

| Environment | Purpose | Data | Access |
|-------------|---------|------|--------|
| **Local** | Dev testing | Seed + Dev data | Developer |
| **CI** | Automated tests | Clean + Seed per run | GitHub Actions |
| **Staging** | Integration, E2E, UAT | Production-like (anonymized) | Team, BQL, SV test users |
| **Production** | Monitoring only | Real data | Read-only for test team |

---

## Test Metrics Dashboard (Grafana/Datadog)

| Metric | Target | Alert |
|--------|--------|-------|
| Test Pass Rate | > 95% | < 90% |
| Flaky Test Rate | < 2% | > 5% |
| Avg Test Execution Time | < 10 min (Unit+Int) | > 20 min |
| E2E Execution Time | < 30 min | > 45 min |
| Coverage Delta | ≥ 0% | < -1% |
| Defect Escape Rate | < 5% | > 10% |

---

## Liên Kết
- [[sdlc-plan]] - Test phases trong SDLC
- [[api-design]] - API endpoints to test
- [[database-design]] - Test data, stored proc testing
- [[deployment-plan]] - CI/CD integration
- [[ai-collaboration]] - Codex generates test code