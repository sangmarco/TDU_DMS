using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Maintenance.DTOs;
using QLKTX.Application.Maintenance.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/maintenance")]
[Authorize]
public class MaintenanceController : ControllerBase
{
    private readonly IMaintenanceService _maintenanceService;

    public MaintenanceController(IMaintenanceService maintenanceService)
    {
        _maintenanceService = maintenanceService;
    }

    [HttpPost]
    [Authorize(Roles = "SinhVien")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> Create(
        [FromBody] CreateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.CreateAsync(GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("my")]
    public async Task<ActionResult<PagedResult<MaintenanceRequestDto>>> GetMy(
        [FromQuery] MaintenanceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _maintenanceService.GetMyAsync(GetUserId(), filter, cancellationToken));
    }

    [HttpGet]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<PagedResult<MaintenanceRequestDto>>> GetAll(
        [FromQuery] MaintenanceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _maintenanceService.GetPagedAsync(filter, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(result);
        }

        if (!IsStaff && result.Value!.StudentId != GetUserId())
        {
            return Forbid();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}/assign")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> Assign(
        int id, [FromBody] AssignMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.AssignAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}/update")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> UpdateProgress(
        int id, [FromBody] UpdateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.UpdateProgressAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> Complete(
        int id, [FromBody] CompleteMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.CompleteAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> Reject(
        int id, [FromBody] RejectMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.RejectAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "SinhVien")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> Cancel(int id, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.CancelAsync(id, GetUserId(), cancellationToken);
        if (!result.IsSuccess)
        {
            return result.ErrorCode == "FORBIDDEN" ? Forbid() : BadRequest(result);
        }

        return Ok(result);
    }

    [HttpPost("{id:int}/rate")]
    [Authorize(Roles = "SinhVien")]
    public async Task<ActionResult<Result<MaintenanceRequestDto>>> Rate(
        int id, [FromBody] RateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _maintenanceService.RateAsync(id, GetUserId(), request, cancellationToken);
        if (!result.IsSuccess)
        {
            return result.ErrorCode == "FORBIDDEN" ? Forbid() : BadRequest(result);
        }

        return Ok(result);
    }

    private int GetUserId()
    {
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? "0";

        return int.TryParse(value, out var id) ? id : 0;
    }

    private bool IsStaff => User.IsInRole("BQL_KTX") || User.IsInRole("Admin");
}
