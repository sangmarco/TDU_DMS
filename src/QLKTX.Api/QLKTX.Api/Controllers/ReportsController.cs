using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Reporting.DTOs;
using QLKTX.Application.Reporting.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "BQL_Or_Admin")]
public class ReportsController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportsController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardReportDto>> GetDashboard(CancellationToken cancellationToken = default)
    {
        return Ok(await _reportingService.GetDashboardAsync(cancellationToken));
    }

    [HttpGet("revenue")]
    public async Task<ActionResult<RevenueReportDto>> GetRevenue(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? groupBy,
        CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.GetRevenueAsync(from, to, groupBy, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result);
    }

    [HttpGet("occupancy")]
    public async Task<ActionResult<OccupancyReportDto>> GetOccupancy(
        [FromQuery] int? periodId, CancellationToken cancellationToken = default)
    {
        return Ok(await _reportingService.GetOccupancyAsync(periodId, cancellationToken));
    }

    [HttpGet("receivables")]
    public async Task<ActionResult<ReceivablesReportDto>> GetReceivables(
        [FromQuery] DateTime? asOf, CancellationToken cancellationToken = default)
    {
        return Ok(await _reportingService.GetReceivablesAsync(asOf, cancellationToken));
    }

    [HttpPost("export")]
    public async Task<IActionResult> Export(
        [FromBody] ReportExportRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.ExportAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(result);
        }

        var file = result.Value!;
        return File(file.Content, file.ContentType, file.FileName);
    }
}
