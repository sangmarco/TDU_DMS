using System.Globalization;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Reporting.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Reporting.Services;

public interface IReportingService
{
    Task<DashboardReportDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<Result<RevenueReportDto>> GetRevenueAsync(
        DateTime? from, DateTime? to, string? groupBy, CancellationToken cancellationToken = default);
    Task<OccupancyReportDto> GetOccupancyAsync(int? periodId, CancellationToken cancellationToken = default);
    Task<ReceivablesReportDto> GetReceivablesAsync(DateTime? asOf, CancellationToken cancellationToken = default);
    Task<Result<ReportFileDto>> ExportAsync(ReportExportRequest request, CancellationToken cancellationToken = default);
}

public class ReportingService : IReportingService
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private readonly IRepository<Invoice> _invoiceRepository;
    private readonly IRepository<Contract> _contractRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IRepository<Area> _areaRepository;
    private readonly IRepository<RoomType> _roomTypeRepository;
    private readonly IRepository<MaintenanceRequest> _maintenanceRepository;
    private readonly IRepository<User> _userRepository;
    private readonly ReportExportGenerator _exportGenerator;

    public ReportingService(
        IRepository<Invoice> invoiceRepository,
        IRepository<Contract> contractRepository,
        IRepository<Room> roomRepository,
        IRepository<Area> areaRepository,
        IRepository<RoomType> roomTypeRepository,
        IRepository<MaintenanceRequest> maintenanceRepository,
        IRepository<User> userRepository,
        ReportExportGenerator exportGenerator)
    {
        _invoiceRepository = invoiceRepository;
        _contractRepository = contractRepository;
        _roomRepository = roomRepository;
        _areaRepository = areaRepository;
        _roomTypeRepository = roomTypeRepository;
        _maintenanceRepository = maintenanceRepository;
        _userRepository = userRepository;
        _exportGenerator = exportGenerator;
    }

    public async Task<DashboardReportDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var monthKey = today.ToString("yyyy-MM");

        var rooms = await _roomRepository.GetAllAsync(cancellationToken);
        var invoices = await _invoiceRepository.GetAllAsync(
            i => i.Status != InvoiceStatus.Cancelled, cancellationToken);
        var requests = await _maintenanceRepository.GetAllAsync(cancellationToken);
        var contracts = await _contractRepository.GetAllAsync(
            c => c.Status == ContractStatus.Active, cancellationToken);
        var users = await _userRepository.GetAllAsync(u => u.RoleId == 3 && u.IsActive, cancellationToken);
        var areas = await _areaRepository.GetAllAsync(cancellationToken);

        var payable = invoices
            .Where(i => i.Status.IsPayable() && i.Amount - i.PaidAmount > 0)
            .ToList();
        var overdue = payable
            .Where(i => i.Status == InvoiceStatus.Overdue || i.DueDate.Date < today)
            .ToList();

        var revenueTrend = BuildRevenuePoints(
            invoices, today.AddMonths(-5), today);

        var monthInvoices = invoices
            .Where(i => i.BillingMonth == monthKey)
            .ToList();
        var monthInvoiced = monthInvoices.Sum(i => i.Amount);
        var monthCollected = invoices
            .Where(i => i.PaidAt.HasValue && i.PaidAt.Value.Year == today.Year && i.PaidAt.Value.Month == today.Month)
            .Sum(i => i.PaidAmount);

        var monthStart = DateTime.SpecifyKind(new DateTime(today.Year, today.Month, 1), DateTimeKind.Utc);

        return new DashboardReportDto
        {
            Occupancy = BuildOccupancySummary(rooms, null),
            Finance = new FinanceSummaryDto
            {
                Month = monthKey,
                InvoicedAmount = monthInvoiced,
                CollectedAmount = monthCollected,
                CollectionRate = monthInvoiced == 0
                    ? 0
                    : Math.Round(monthCollected * 100m / monthInvoiced, 1),
                TotalOutstanding = payable.Sum(i => i.Amount - i.PaidAmount),
                OverdueAmount = overdue.Sum(i => i.Amount - i.PaidAmount),
                OverdueInvoices = overdue.Count
            },
            Maintenance = new MaintenanceSummaryDto
            {
                Open = requests.Count(r => !r.Status.IsTerminal()),
                Urgent = requests.Count(r => r.Priority == MaintenancePriority.Urgent && !r.Status.IsTerminal()),
                CompletedThisMonth = requests.Count(r => r.CompletedAt.HasValue && r.CompletedAt.Value >= monthStart),
                CreatedThisMonth = requests.Count(r => r.CreatedAt >= monthStart)
            },
            Students = new StudentSummaryDto
            {
                ActiveStudents = users.Count,
                ActiveContracts = contracts.Count
            },
            RevenueTrend = revenueTrend,
            OccupancyByArea = BuildOccupancyByArea(rooms, areas),
            InvoiceStatuses = invoices
                .GroupBy(i => i.Status)
                .OrderBy(g => (int)g.Key)
                .Select(g => new InvoiceStatusBreakdownDto
                {
                    Status = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(i => i.Amount)
                })
                .ToList()
        };
    }

    public async Task<Result<RevenueReportDto>> GetRevenueAsync(
        DateTime? from, DateTime? to, string? groupBy, CancellationToken cancellationToken = default)
    {
        var normalizedGroup = string.IsNullOrWhiteSpace(groupBy) ? "month" : groupBy.Trim().ToLowerInvariant();
        if (normalizedGroup != "month")
        {
            return Result<RevenueReportDto>.Failure(
                "Chỉ hỗ trợ nhóm theo tháng (groupBy=month)", "INVALID_GROUP_BY");
        }

        var (fromDate, toDate) = NormalizeRange(from, to);
        var invoices = await _invoiceRepository.GetAllAsync(
            i => i.Status != InvoiceStatus.Cancelled, cancellationToken);

        var fromKey = fromDate.ToString("yyyy-MM");
        var toKey = toDate.ToString("yyyy-MM");
        var scopedInvoices = invoices
            .Where(i => string.Compare(i.BillingMonth, fromKey, StringComparison.Ordinal) >= 0 &&
                        string.Compare(i.BillingMonth, toKey, StringComparison.Ordinal) <= 0)
            .ToList();

        var items = BuildRevenuePoints(invoices, fromDate, toDate);

        var paidInScope = invoices
            .Where(i => i.PaidAt.HasValue &&
                        i.PaidAt.Value >= DateTime.SpecifyKind(fromDate, DateTimeKind.Utc) &&
                        i.PaidAt.Value < DateTime.SpecifyKind(toDate.AddDays(1), DateTimeKind.Utc))
            .ToList();

        return Result<RevenueReportDto>.Success(new RevenueReportDto
        {
            From = fromDate,
            To = toDate,
            GroupBy = normalizedGroup,
            TotalInvoiced = scopedInvoices.Sum(i => i.Amount),
            TotalCollected = paidInScope.Sum(i => i.PaidAmount),
            Outstanding = scopedInvoices.Where(i => i.Status.IsPayable()).Sum(i => i.Amount - i.PaidAmount),
            Items = items
        });
    }

    public async Task<OccupancyReportDto> GetOccupancyAsync(int? periodId, CancellationToken cancellationToken = default)
    {
        var rooms = await _roomRepository.GetAllAsync(cancellationToken);
        var areas = await _areaRepository.GetAllAsync(cancellationToken);
        var roomTypes = await _roomTypeRepository.GetAllAsync(cancellationToken);

        Dictionary<int, int>? periodOccupancy = null;
        if (periodId.HasValue)
        {
            var contracts = await _contractRepository.GetAllAsync(
                c => c.RegistrationPeriodId == periodId.Value &&
                     c.Status != ContractStatus.Terminated,
                cancellationToken);

            periodOccupancy = contracts
                .GroupBy(c => c.RoomId)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        var byArea = BuildOccupancyByArea(rooms, areas, periodOccupancy);
        var byRoomType = rooms
            .GroupBy(r => r.RoomTypeId)
            .Select(g =>
            {
                var type = roomTypes.FirstOrDefault(t => t.Id == g.Key);
                var capacity = g.Sum(r => r.Capacity);
                var occupancy = periodOccupancy == null
                    ? g.Sum(r => r.CurrentOccupancy)
                    : g.Sum(r => periodOccupancy.GetValueOrDefault(r.Id));

                return new RoomTypeOccupancyDto
                {
                    RoomTypeId = g.Key,
                    Code = type?.Code ?? string.Empty,
                    Name = type?.Name ?? "—",
                    TotalRooms = g.Count(),
                    Capacity = capacity,
                    Occupancy = occupancy
                };
            })
            .OrderByDescending(t => t.TotalRooms)
            .ToList();

        return new OccupancyReportDto
        {
            PeriodId = periodId,
            Summary = BuildOccupancySummary(rooms, periodOccupancy),
            ByArea = byArea,
            ByRoomType = byRoomType,
            ByStatus = rooms
                .GroupBy(r => r.Status)
                .OrderBy(g => (int)g.Key)
                .Select(g => new RoomStatusCountDto { Status = g.Key, Count = g.Count() })
                .ToList()
        };
    }

    public async Task<ReceivablesReportDto> GetReceivablesAsync(
        DateTime? asOf, CancellationToken cancellationToken = default)
    {
        var asOfDate = (asOf?.Date ?? DateTime.UtcNow.Date);
        asOfDate = DateTime.SpecifyKind(asOfDate, DateTimeKind.Utc);

        var invoices = await _invoiceRepository.GetAllAsync(
            i => i.Status == InvoiceStatus.Unpaid ||
                 i.Status == InvoiceStatus.Partial ||
                 i.Status == InvoiceStatus.Overdue,
            cancellationToken);

        var pending = invoices
            .Where(i => i.Amount - i.PaidAmount > 0)
            .ToList();

        var users = await _userRepository.GetAllAsync(cancellationToken);
        var userById = users.ToDictionary(u => u.Id);

        var buckets = new[]
        {
            new AgingBucketDto { Label = "Chưa đến hạn" },
            new AgingBucketDto { Label = "1-30 ngày" },
            new AgingBucketDto { Label = "31-60 ngày" },
            new AgingBucketDto { Label = "61-90 ngày" },
            new AgingBucketDto { Label = "Trên 90 ngày" }
        }.ToList();

        foreach (var invoice in pending)
        {
            var overdueDays = (asOfDate - DateTime.SpecifyKind(invoice.DueDate.Date, DateTimeKind.Utc)).Days;
            var index = overdueDays <= 0 ? 0
                : overdueDays <= 30 ? 1
                : overdueDays <= 60 ? 2
                : overdueDays <= 90 ? 3
                : 4;

            buckets[index].InvoiceCount++;
            buckets[index].Amount += invoice.Amount - invoice.PaidAmount;
        }

        var topDebtors = pending
            .GroupBy(i => i.StudentId)
            .Select(g =>
            {
                userById.TryGetValue(g.Key, out var student);
                var overdueAmount = g
                    .Where(i => i.Status == InvoiceStatus.Overdue || i.DueDate.Date < asOfDate)
                    .Sum(i => i.Amount - i.PaidAmount);

                return new DebtorDto
                {
                    StudentId = g.Key,
                    StudentCode = student?.StudentCode ?? string.Empty,
                    FullName = student?.FullName ?? "—",
                    ClassName = student?.ClassName,
                    Outstanding = g.Sum(i => i.Amount - i.PaidAmount),
                    OverdueAmount = overdueAmount,
                    InvoiceCount = g.Count()
                };
            })
            .OrderByDescending(d => d.Outstanding)
            .ThenBy(d => d.FullName)
            .Take(10)
            .ToList();

        return new ReceivablesReportDto
        {
            AsOf = asOfDate,
            TotalOutstanding = pending.Sum(i => i.Amount - i.PaidAmount),
            TotalInvoices = pending.Count,
            OverdueAmount = pending
                .Where(i => i.Status == InvoiceStatus.Overdue || i.DueDate.Date < asOfDate)
                .Sum(i => i.Amount - i.PaidAmount),
            OverdueInvoices = pending.Count(i => i.Status == InvoiceStatus.Overdue || i.DueDate.Date < asOfDate),
            Buckets = buckets,
            TopDebtors = topDebtors
        };
    }

    public async Task<Result<ReportFileDto>> ExportAsync(
        ReportExportRequest request, CancellationToken cancellationToken = default)
    {
        var type = request.Type?.Trim().ToLowerInvariant();
        var format = request.Format?.Trim().ToLowerInvariant();

        if (type is not ("revenue" or "occupancy" or "receivables"))
        {
            return Result<ReportFileDto>.Failure(
                "Loại báo cáo không hợp lệ (revenue, occupancy, receivables)", "INVALID_TYPE");
        }

        if (format is not ("excel" or "pdf"))
        {
            return Result<ReportFileDto>.Failure(
                "Định dạng không hợp lệ (excel, pdf)", "INVALID_FORMAT");
        }

        string title;
        string subtitle;
        string[] headers;
        List<IReadOnlyList<string>> rows;

        switch (type)
        {
            case "revenue":
            {
                var revenue = await GetRevenueAsync(request.From, request.To, request.GroupBy, cancellationToken);
                if (!revenue.IsSuccess)
                {
                    return Result<ReportFileDto>.Failure(revenue.Error!, revenue.ErrorCode!);
                }

                var value = revenue.Value!;
                title = "BÁO CÁO DOANH THU";
                subtitle = $"Từ {value.From:dd/MM/yyyy} đến {value.To:dd/MM/yyyy} · Nhóm theo tháng";
                headers = new[] { "Kỳ", "Phát hành (đ)", "Đã thu (đ)", "Số hóa đơn", "HĐ đã thu đủ" };
                rows = value.Items.Select(item => (IReadOnlyList<string>)new[]
                {
                    item.Period,
                    item.InvoicedAmount.ToString("N0", Vi),
                    item.CollectedAmount.ToString("N0", Vi),
                    item.InvoiceCount.ToString(),
                    item.PaidInvoiceCount.ToString()
                }).ToList();
                break;
            }
            case "occupancy":
            {
                var occupancy = await GetOccupancyAsync(request.PeriodId, cancellationToken);
                title = "BÁO CÁO TỶ LỆ LẤP ĐẦY";
                subtitle = $"Tính đến {DateTime.UtcNow:dd/MM/yyyy HH:mm}" +
                           (occupancy.PeriodId.HasValue ? $" · Kỳ #{occupancy.PeriodId}" : string.Empty);
                headers = new[] { "Khu", "Số phòng", "Sức chứa", "Đang ở", "Tỷ lệ lấp đầy (%)" };
                rows = occupancy.ByArea.Select(area => (IReadOnlyList<string>)new[]
                {
                    $"{area.AreaCode} - {area.AreaName}",
                    area.TotalRooms.ToString(),
                    area.Capacity.ToString(),
                    area.Occupancy.ToString(),
                    area.OccupancyRate.ToString("0.#", Vi)
                }).ToList();
                break;
            }
            default:
            {
                var receivables = await GetReceivablesAsync(null, cancellationToken);
                title = "BÁO CÁO CÔNG NỢ";
                subtitle = $"Tính đến {receivables.AsOf:dd/MM/yyyy} · Tổng còn phải thu " +
                           $"{receivables.TotalOutstanding.ToString("N0", Vi)} đ";
                headers = new[] { "Mã SV", "Sinh viên", "Lớp", "Còn nợ (đ)", "Quá hạn (đ)", "Số hóa đơn" };
                rows = receivables.TopDebtors.Select(debtor => (IReadOnlyList<string>)new[]
                {
                    debtor.StudentCode,
                    debtor.FullName,
                    debtor.ClassName ?? "—",
                    debtor.Outstanding.ToString("N0", Vi),
                    debtor.OverdueAmount.ToString("N0", Vi),
                    debtor.InvoiceCount.ToString()
                }).ToList();
                break;
            }
        }

        var content = format == "excel"
            ? _exportGenerator.GenerateExcel(title, headers, rows)
            : _exportGenerator.GeneratePdf(title, subtitle, headers, rows);

        var extension = format == "excel" ? "xlsx" : "pdf";
        return Result<ReportFileDto>.Success(new ReportFileDto
        {
            FileName = $"bao-cao-{type}-{DateTime.UtcNow:yyyyMMddHHmm}.{extension}",
            ContentType = format == "excel"
                ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                : "application/pdf",
            Content = content
        });
    }

    private static List<RevenuePointDto> BuildRevenuePoints(
        IReadOnlyList<Invoice> invoices, DateTime from, DateTime to)
    {
        var result = new List<RevenuePointDto>();
        var fromUtc = DateTime.SpecifyKind(from, DateTimeKind.Utc);
        var toExclusive = DateTime.SpecifyKind(to.Date.AddDays(1), DateTimeKind.Utc);
        var collected = invoices
            .Where(i => i.PaidAt.HasValue && i.PaidAt.Value >= fromUtc && i.PaidAt.Value < toExclusive)
            .ToList();

        for (var cursor = new DateTime(from.Year, from.Month, 1); cursor <= new DateTime(to.Year, to.Month, 1);
             cursor = cursor.AddMonths(1))
        {
            var key = cursor.ToString("yyyy-MM");
            var monthInvoices = invoices.Where(i => i.BillingMonth == key).ToList();
            result.Add(new RevenuePointDto
            {
                Period = key,
                InvoicedAmount = monthInvoices.Sum(i => i.Amount),
                CollectedAmount = collected
                    .Where(i => i.PaidAt!.Value.Year == cursor.Year && i.PaidAt.Value.Month == cursor.Month)
                    .Sum(i => i.PaidAmount),
                InvoiceCount = monthInvoices.Count,
                PaidInvoiceCount = monthInvoices.Count(i => i.Status == InvoiceStatus.Paid)
            });
        }

        return result;
    }

    private static OccupancySummaryReportDto BuildOccupancySummary(
        IReadOnlyList<Room> rooms, Dictionary<int, int>? periodOccupancy)
    {
        var occupancy = periodOccupancy == null
            ? rooms.Sum(r => r.CurrentOccupancy)
            : rooms.Sum(r => periodOccupancy.GetValueOrDefault(r.Id));

        return new OccupancySummaryReportDto
        {
            TotalRooms = rooms.Count,
            Available = rooms.Count(r => r.Status == RoomStatus.Available),
            Occupied = periodOccupancy == null
                ? rooms.Count(r => r.Status == RoomStatus.Occupied)
                : rooms.Count(r => periodOccupancy.ContainsKey(r.Id)),
            Maintenance = rooms.Count(r => r.Status == RoomStatus.Maintenance),
            Locked = rooms.Count(r => r.Status == RoomStatus.Locked),
            TotalCapacity = rooms.Sum(r => r.Capacity),
            TotalOccupancy = occupancy
        };
    }

    private static List<OccupancyByAreaDto> BuildOccupancyByArea(
        IReadOnlyList<Room> rooms, IReadOnlyList<Area> areas, Dictionary<int, int>? periodOccupancy = null)
    {
        return rooms
            .GroupBy(r => r.AreaId)
            .Select(g =>
            {
                var area = areas.FirstOrDefault(a => a.Id == g.Key);
                return new OccupancyByAreaDto
                {
                    AreaId = g.Key,
                    AreaCode = area?.Code ?? string.Empty,
                    AreaName = area?.Name ?? "—",
                    TotalRooms = g.Count(),
                    Capacity = g.Sum(r => r.Capacity),
                    Occupancy = periodOccupancy == null
                        ? g.Sum(r => r.CurrentOccupancy)
                        : g.Sum(r => periodOccupancy.GetValueOrDefault(r.Id))
                };
            })
            .OrderByDescending(a => a.TotalRooms)
            .ToList();
    }

    private static (DateTime FromDate, DateTime ToDate) NormalizeRange(DateTime? from, DateTime? to)
    {
        var today = DateTime.UtcNow.Date;
        var fromDate = (from?.Date ?? new DateTime(today.Year, today.Month, 1).AddMonths(-5));
        var toDate = to?.Date ?? today;

        if (fromDate > toDate)
        {
            (fromDate, toDate) = (toDate, fromDate);
        }

        return (fromDate, toDate);
    }
}
