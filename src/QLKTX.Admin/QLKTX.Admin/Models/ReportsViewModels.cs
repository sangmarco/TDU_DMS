using QLKTX.Application.Reporting.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Models;

public class RevenueReportViewModel
{
    public RevenueReportDto? Report { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string GroupBy { get; set; } = "month";
}

public class OccupancyReportViewModel
{
    public OccupancyReportDto Report { get; set; } = new();
    public int? PeriodId { get; set; }
    public IReadOnlyList<RegistrationPeriod> Periods { get; set; } = Array.Empty<RegistrationPeriod>();
}
