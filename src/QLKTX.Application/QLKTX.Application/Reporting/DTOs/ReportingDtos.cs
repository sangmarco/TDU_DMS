using System.ComponentModel.DataAnnotations;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Reporting.DTOs;

public class DashboardReportDto
{
    public OccupancySummaryReportDto Occupancy { get; set; } = new();
    public FinanceSummaryDto Finance { get; set; } = new();
    public MaintenanceSummaryDto Maintenance { get; set; } = new();
    public StudentSummaryDto Students { get; set; } = new();
    public IReadOnlyList<RevenuePointDto> RevenueTrend { get; set; } = Array.Empty<RevenuePointDto>();
    public IReadOnlyList<OccupancyByAreaDto> OccupancyByArea { get; set; } = Array.Empty<OccupancyByAreaDto>();
    public IReadOnlyList<InvoiceStatusBreakdownDto> InvoiceStatuses { get; set; } = Array.Empty<InvoiceStatusBreakdownDto>();
}

public class OccupancySummaryReportDto
{
    public int TotalRooms { get; set; }
    public int Available { get; set; }
    public int Occupied { get; set; }
    public int Maintenance { get; set; }
    public int Locked { get; set; }
    public int TotalCapacity { get; set; }
    public int TotalOccupancy { get; set; }
    public double OccupancyRate => TotalCapacity == 0 ? 0 : Math.Round(TotalOccupancy * 100.0 / TotalCapacity, 1);
}

public class FinanceSummaryDto
{
    public string Month { get; set; } = string.Empty;
    public decimal InvoicedAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal CollectionRate { get; set; }
    public decimal TotalOutstanding { get; set; }
    public decimal OverdueAmount { get; set; }
    public int OverdueInvoices { get; set; }
}

public class MaintenanceSummaryDto
{
    public int Open { get; set; }
    public int Urgent { get; set; }
    public int CompletedThisMonth { get; set; }
    public int CreatedThisMonth { get; set; }
}

public class StudentSummaryDto
{
    public int ActiveStudents { get; set; }
    public int ActiveContracts { get; set; }
}

public class RevenuePointDto
{
    public string Period { get; set; } = string.Empty;
    public decimal InvoicedAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public int InvoiceCount { get; set; }
    public int PaidInvoiceCount { get; set; }
}

public class OccupancyByAreaDto
{
    public int AreaId { get; set; }
    public string AreaCode { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public int TotalRooms { get; set; }
    public int Capacity { get; set; }
    public int Occupancy { get; set; }
    public double OccupancyRate => Capacity == 0 ? 0 : Math.Round(Occupancy * 100.0 / Capacity, 1);
}

public class InvoiceStatusBreakdownDto
{
    public InvoiceStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public int Count { get; set; }
    public decimal Amount { get; set; }
}

public class RevenueReportDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string GroupBy { get; set; } = "month";
    public decimal TotalInvoiced { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal Outstanding { get; set; }
    public IReadOnlyList<RevenuePointDto> Items { get; set; } = Array.Empty<RevenuePointDto>();
}

public class OccupancyReportDto
{
    public int? PeriodId { get; set; }
    public OccupancySummaryReportDto Summary { get; set; } = new();
    public IReadOnlyList<OccupancyByAreaDto> ByArea { get; set; } = Array.Empty<OccupancyByAreaDto>();
    public IReadOnlyList<RoomTypeOccupancyDto> ByRoomType { get; set; } = Array.Empty<RoomTypeOccupancyDto>();
    public IReadOnlyList<RoomStatusCountDto> ByStatus { get; set; } = Array.Empty<RoomStatusCountDto>();
}

public class RoomTypeOccupancyDto
{
    public int RoomTypeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int TotalRooms { get; set; }
    public int Capacity { get; set; }
    public int Occupancy { get; set; }
    public double OccupancyRate => Capacity == 0 ? 0 : Math.Round(Occupancy * 100.0 / Capacity, 1);
}

public class RoomStatusCountDto
{
    public RoomStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public int Count { get; set; }
}

public class ReceivablesReportDto
{
    public DateTime AsOf { get; set; }
    public decimal TotalOutstanding { get; set; }
    public int TotalInvoices { get; set; }
    public decimal OverdueAmount { get; set; }
    public int OverdueInvoices { get; set; }
    public IReadOnlyList<AgingBucketDto> Buckets { get; set; } = Array.Empty<AgingBucketDto>();
    public IReadOnlyList<DebtorDto> TopDebtors { get; set; } = Array.Empty<DebtorDto>();
}

public class AgingBucketDto
{
    public string Label { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal Amount { get; set; }
}

public class DebtorDto
{
    public int StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? ClassName { get; set; }
    public decimal Outstanding { get; set; }
    public decimal OverdueAmount { get; set; }
    public int InvoiceCount { get; set; }
}

public class ReportExportRequest
{
    [Required(ErrorMessage = "Loại báo cáo là bắt buộc")]
    public string Type { get; set; } = string.Empty;

    [Required(ErrorMessage = "Định dạng file là bắt buộc")]
    public string Format { get; set; } = string.Empty;

    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? GroupBy { get; set; }
    public int? PeriodId { get; set; }
}

public class ReportFileDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Content { get; set; } = Array.Empty<byte>();
}
