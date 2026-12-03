using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Reporting.DTOs;
using QLKTX.Application.Reporting.Services;

namespace QLKTX.Admin.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IReportingService _reportingService;

    public HomeController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await _reportingService.GetDashboardAsync(cancellationToken));

    [HttpGet]
    public IActionResult Privacy() => View();
}
