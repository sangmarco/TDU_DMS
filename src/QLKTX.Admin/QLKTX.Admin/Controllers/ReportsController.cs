using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Admin.Models;
using QLKTX.Application.Reporting.DTOs;
using QLKTX.Application.Reporting.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Controllers;

[Authorize(Roles = "Admin,BQL_KTX")]
public class ReportsController : Controller
{
    private readonly IReportingService _reportingService;
    private readonly IRepository<RegistrationPeriod> _periodRepository;

    public ReportsController(
        IReportingService reportingService,
        IRepository<RegistrationPeriod> periodRepository)
    {
        _reportingService = reportingService;
        _periodRepository = periodRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await _reportingService.GetDashboardAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Revenue(
        DateTime? from, DateTime? to, string? groupBy, CancellationToken cancellationToken)
    {
        var result = await _reportingService.GetRevenueAsync(from, to, groupBy, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
        }

        return View(new RevenueReportViewModel
        {
            Report = result.Value,
            From = from,
            To = to,
            GroupBy = string.IsNullOrWhiteSpace(groupBy) ? "month" : groupBy
        });
    }

    [HttpGet]
    public async Task<IActionResult> Occupancy(int? periodId, CancellationToken cancellationToken)
    {
        var periods = await _periodRepository.GetAllAsync(cancellationToken);

        return View(new OccupancyReportViewModel
        {
            Report = await _reportingService.GetOccupancyAsync(periodId, cancellationToken),
            PeriodId = periodId,
            Periods = periods.OrderByDescending(p => p.StartDate).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Receivables(DateTime? asOf, CancellationToken cancellationToken)
        => View(await _reportingService.GetReceivablesAsync(asOf, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Export(
        string type, string format, DateTime? from, DateTime? to, int? periodId, CancellationToken cancellationToken)
    {
        var result = await _reportingService.ExportAsync(new ReportExportRequest
        {
            Type = type,
            Format = format,
            From = from,
            To = to,
            PeriodId = periodId
        }, cancellationToken);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var file = result.Value!;
        return File(file.Content, file.ContentType, file.FileName);
    }
}
