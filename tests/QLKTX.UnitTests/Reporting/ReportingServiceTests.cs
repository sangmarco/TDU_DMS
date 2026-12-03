using QLKTX.Application.Reporting.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Reporting;

public class ReportingServiceTests
{
    private static string MonthKey(int offsetMonths)
        => DateTime.UtcNow.Date.AddMonths(offsetMonths).ToString("yyyy-MM");

    [Fact]
    public async Task Dashboard_AggregatesOccupancyFinanceMaintenanceAndStudents()
    {
        using var harness = new ReportingTestHarness();
        var area = await harness.SeedAreaAsync();
        var type = await harness.SeedRoomTypeAsync();
        await harness.SeedRoomAsync(area.Id, type.Id, RoomStatus.Occupied, capacity: 2, occupancy: 2);
        await harness.SeedRoomAsync(area.Id, type.Id, RoomStatus.Available, capacity: 2, occupancy: 0);
        await harness.SeedRoomAsync(area.Id, type.Id, RoomStatus.Maintenance, capacity: 2, occupancy: 0);
        await harness.SeedRoomAsync(area.Id, type.Id, RoomStatus.Locked, capacity: 2, occupancy: 0);

        var student = await harness.SeedStudentAsync();
        await harness.SeedStaffAsync();
        await harness.SeedContractAsync(student.Id, 1);
        await harness.SeedMaintenanceAsync(student.Id, 1, MaintenanceStatus.Submitted);
        await harness.SeedMaintenanceAsync(student.Id, 1, MaintenanceStatus.InProgress, MaintenancePriority.Urgent);
        await harness.SeedMaintenanceAsync(student.Id, 1, MaintenanceStatus.Completed, completedAt: DateTime.UtcNow.AddHours(-1));

        await harness.SeedInvoiceAsync(student.Id, 1_000_000, MonthKey(0), InvoiceStatus.Unpaid);
        await harness.SeedInvoiceAsync(student.Id, 500_000, MonthKey(0), InvoiceStatus.Paid,
            paidAmount: 500_000, paidAt: DateTime.UtcNow.AddHours(-2));
        await harness.SeedInvoiceAsync(student.Id, 300_000, MonthKey(-1), InvoiceStatus.Cancelled);

        var dashboard = await harness.Reporting.GetDashboardAsync();

        Assert.Equal(4, dashboard.Occupancy.TotalRooms);
        Assert.Equal(1, dashboard.Occupancy.Available);
        Assert.Equal(1, dashboard.Occupancy.Occupied);
        Assert.Equal(1, dashboard.Occupancy.Maintenance);
        Assert.Equal(1, dashboard.Occupancy.Locked);
        Assert.Equal(8, dashboard.Occupancy.TotalCapacity);
        Assert.Equal(2, dashboard.Occupancy.TotalOccupancy);

        Assert.Equal(MonthKey(0), dashboard.Finance.Month);
        Assert.Equal(1_500_000m, dashboard.Finance.InvoicedAmount);
        Assert.Equal(500_000m, dashboard.Finance.CollectedAmount);
        Assert.Equal(1_000_000m, dashboard.Finance.TotalOutstanding);
        Assert.Equal(0, dashboard.Finance.OverdueInvoices);

        Assert.Equal(2, dashboard.Maintenance.Open);
        Assert.Equal(1, dashboard.Maintenance.Urgent);
        Assert.Equal(1, dashboard.Maintenance.CompletedThisMonth);

        Assert.Equal(1, dashboard.Students.ActiveStudents);
        Assert.Equal(1, dashboard.Students.ActiveContracts);
        Assert.Contains(dashboard.InvoiceStatuses, s => s.Status == InvoiceStatus.Unpaid && s.Count == 1);
    }

    [Fact]
    public async Task Dashboard_RevenueTrend_HasSixMonths()
    {
        using var harness = new ReportingTestHarness();

        var dashboard = await harness.Reporting.GetDashboardAsync();

        Assert.Equal(6, dashboard.RevenueTrend.Count);
        Assert.Equal(MonthKey(-5), dashboard.RevenueTrend[0].Period);
        Assert.Equal(MonthKey(0), dashboard.RevenueTrend[^1].Period);
    }

    [Fact]
    public async Task Revenue_GroupsByMonth_AndComputesTotals()
    {
        using var harness = new ReportingTestHarness();
        var student = await harness.SeedStudentAsync();
        await harness.SeedInvoiceAsync(student.Id, 2_000_000, MonthKey(0), InvoiceStatus.Paid,
            paidAmount: 2_000_000, paidAt: DateTime.UtcNow.AddHours(-1));
        await harness.SeedInvoiceAsync(student.Id, 1_000_000, MonthKey(-2), InvoiceStatus.Unpaid);
        await harness.SeedInvoiceAsync(student.Id, 400_000, MonthKey(0), InvoiceStatus.Unpaid);

        var today = DateTime.UtcNow.Date;
        var from = new DateTime(today.Year, today.Month, 1).AddMonths(-2);

        var result = await harness.Reporting.GetRevenueAsync(from, today, "month");

        Assert.True(result.IsSuccess);
        var report = result.Value!;
        Assert.Equal(3, report.Items.Count);
        Assert.Equal(3_400_000m, report.TotalInvoiced);
        Assert.Equal(2_000_000m, report.TotalCollected);
        Assert.Equal(1_400_000m, report.Outstanding);
        Assert.Equal(MonthKey(-2), report.Items[0].Period);
        Assert.Equal(1_000_000m, report.Items[0].InvoicedAmount);
        Assert.Equal(2, report.Items[^1].InvoiceCount);
        Assert.Equal(1, report.Items[^1].PaidInvoiceCount);
    }

    [Fact]
    public async Task Revenue_InvalidGroupBy_Fails()
    {
        using var harness = new ReportingTestHarness();

        var result = await harness.Reporting.GetRevenueAsync(null, null, "day");

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_GROUP_BY", result.ErrorCode);
    }

    [Fact]
    public async Task Revenue_ReversedRange_IsNormalized()
    {
        using var harness = new ReportingTestHarness();
        var today = DateTime.UtcNow.Date;
        var past = new DateTime(today.Year, today.Month, 1).AddMonths(-3);

        var result = await harness.Reporting.GetRevenueAsync(today, past, null);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.From < result.Value.To);
        Assert.Equal(4, result.Value.Items.Count);
    }

    [Fact]
    public async Task Receivables_BuildsAgingBuckets()
    {
        using var harness = new ReportingTestHarness();
        var student = await harness.SeedStudentAsync();
        var asOf = new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);

        await harness.SeedInvoiceAsync(student.Id, 100_000, "2026-06", InvoiceStatus.Unpaid, dueDate: asOf.AddDays(5));
        await harness.SeedInvoiceAsync(student.Id, 200_000, "2026-05", InvoiceStatus.Unpaid, dueDate: asOf.AddDays(-10));
        await harness.SeedInvoiceAsync(student.Id, 300_000, "2026-04", InvoiceStatus.Overdue, dueDate: asOf.AddDays(-45));
        await harness.SeedInvoiceAsync(student.Id, 400_000, "2026-03", InvoiceStatus.Overdue, dueDate: asOf.AddDays(-75));
        await harness.SeedInvoiceAsync(student.Id, 500_000, "2026-02", InvoiceStatus.Overdue, dueDate: asOf.AddDays(-120));
        await harness.SeedInvoiceAsync(student.Id, 900_000, "2026-01", InvoiceStatus.Paid,
            paidAmount: 900_000, dueDate: asOf.AddDays(-150));

        var report = await harness.Reporting.GetReceivablesAsync(asOf);

        Assert.Equal(1_500_000m, report.TotalOutstanding);
        Assert.Equal(5, report.TotalInvoices);
        Assert.Equal(1_400_000m, report.OverdueAmount);
        Assert.Equal(4, report.OverdueInvoices);
        Assert.Equal(5, report.Buckets.Count);
        Assert.Equal(100_000m, report.Buckets[0].Amount);
        Assert.Equal(200_000m, report.Buckets[1].Amount);
        Assert.Equal(300_000m, report.Buckets[2].Amount);
        Assert.Equal(400_000m, report.Buckets[3].Amount);
        Assert.Equal(500_000m, report.Buckets[4].Amount);
    }

    [Fact]
    public async Task Receivables_TopDebtors_OrderedByOutstanding()
    {
        using var harness = new ReportingTestHarness();
        var asOf = new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
        var big = await harness.SeedStudentAsync("Sinh viên nợ nhiều");
        var small = await harness.SeedStudentAsync("Sinh viên nợ ít");

        await harness.SeedInvoiceAsync(big.Id, 5_000_000, "2026-05", InvoiceStatus.Unpaid, dueDate: asOf.AddDays(-5));
        await harness.SeedInvoiceAsync(small.Id, 1_000_000, "2026-05", InvoiceStatus.Unpaid, dueDate: asOf.AddDays(-5));

        var report = await harness.Reporting.GetReceivablesAsync(asOf);

        Assert.Equal(2, report.TopDebtors.Count);
        Assert.Equal(big.Id, report.TopDebtors[0].StudentId);
        Assert.Equal(5_000_000m, report.TopDebtors[0].Outstanding);
        Assert.Equal(1, report.TopDebtors[1].InvoiceCount);
    }

    [Fact]
    public async Task Occupancy_GroupsByAreaAndRoomType()
    {
        using var harness = new ReportingTestHarness();
        var areaA = await harness.SeedAreaAsync("A", "Khu A");
        var areaB = await harness.SeedAreaAsync("B", "Khu B");
        var typeDouble = await harness.SeedRoomTypeAsync("T2", "Phòng đôi", capacity: 2);
        var typeQuad = await harness.SeedRoomTypeAsync("T4", "Phòng bốn", capacity: 4);

        await harness.SeedRoomAsync(areaA.Id, typeQuad.Id, RoomStatus.Occupied, capacity: 4, occupancy: 2);
        await harness.SeedRoomAsync(areaB.Id, typeDouble.Id, RoomStatus.Occupied, capacity: 2, occupancy: 2);

        var report = await harness.Reporting.GetOccupancyAsync(null);

        Assert.Equal(2, report.ByArea.Count);
        var areaAReport = report.ByArea.Single(a => a.AreaId == areaA.Id);
        Assert.Equal(4, areaAReport.Capacity);
        Assert.Equal(2, areaAReport.Occupancy);
        Assert.Equal(50, areaAReport.OccupancyRate);

        var typeQuadReport = report.ByRoomType.Single(t => t.RoomTypeId == typeQuad.Id);
        Assert.Equal(4, typeQuadReport.Capacity);
        Assert.Equal(2, typeQuadReport.Occupancy);
        Assert.Equal(50, typeQuadReport.OccupancyRate);
        Assert.Equal(2, report.ByStatus.Sum(s => s.Count));
    }

    [Fact]
    public async Task Occupancy_WithPeriodId_UsesContractsOfPeriod()
    {
        using var harness = new ReportingTestHarness();
        var area = await harness.SeedAreaAsync();
        var type = await harness.SeedRoomTypeAsync();
        var roomWithContract = await harness.SeedRoomAsync(area.Id, type.Id, RoomStatus.Occupied, capacity: 2, occupancy: 2);
        await harness.SeedRoomAsync(area.Id, type.Id, RoomStatus.Occupied, capacity: 2, occupancy: 2);

        var student = await harness.SeedStudentAsync();
        await harness.SeedContractAsync(student.Id, roomWithContract.Id, periodId: 7);

        var report = await harness.Reporting.GetOccupancyAsync(7);

        Assert.Equal(7, report.PeriodId);
        Assert.Equal(1, report.Summary.Occupied);
        Assert.Equal(1, report.Summary.TotalOccupancy);
        Assert.Equal(25, report.Summary.OccupancyRate);
    }

    [Fact]
    public async Task Export_RevenueExcel_ReturnsXlsxFile()
    {
        using var harness = new ReportingTestHarness();
        var student = await harness.SeedStudentAsync();
        await harness.SeedInvoiceAsync(student.Id, 1_000_000, MonthKey(0), InvoiceStatus.Unpaid);

        var result = await harness.Reporting.ExportAsync(new ReportExportRequest { Type = "revenue", Format = "excel" });

        Assert.True(result.IsSuccess);
        Assert.EndsWith(".xlsx", result.Value!.FileName);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.Value.ContentType);
        Assert.True(result.Value.Content.Length > 2);
        Assert.Equal((byte)'P', result.Value.Content[0]);
        Assert.Equal((byte)'K', result.Value.Content[1]);
    }

    [Fact]
    public async Task Export_ReceivablesPdf_ReturnsPdfFile()
    {
        using var harness = new ReportingTestHarness();
        var student = await harness.SeedStudentAsync();
        await harness.SeedInvoiceAsync(student.Id, 1_000_000, MonthKey(0), InvoiceStatus.Unpaid);

        var result = await harness.Reporting.ExportAsync(new ReportExportRequest { Type = "receivables", Format = "pdf" });

        Assert.True(result.IsSuccess);
        Assert.EndsWith(".pdf", result.Value!.FileName);
        Assert.Equal("application/pdf", result.Value.ContentType);
        Assert.True(result.Value.Content.Length > 4);
        Assert.Equal((byte)'%', result.Value.Content[0]);
        Assert.Equal((byte)'P', result.Value.Content[1]);
        Assert.Equal((byte)'D', result.Value.Content[2]);
        Assert.Equal((byte)'F', result.Value.Content[3]);
    }

    [Fact]
    public async Task Export_InvalidType_Fails()
    {
        using var harness = new ReportingTestHarness();

        var result = await harness.Reporting.ExportAsync(new ReportExportRequest { Type = "students", Format = "excel" });

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_TYPE", result.ErrorCode);
    }

    [Fact]
    public async Task Export_InvalidFormat_Fails()
    {
        using var harness = new ReportingTestHarness();

        var result = await harness.Reporting.ExportAsync(new ReportExportRequest { Type = "occupancy", Format = "csv" });

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_FORMAT", result.ErrorCode);
    }
}
