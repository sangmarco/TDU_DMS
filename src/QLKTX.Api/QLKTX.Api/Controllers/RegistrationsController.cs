using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Application.Registrations.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/registrations")]
[Authorize]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public RegistrationsController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpPost]
    [Authorize(Roles = "SinhVien")]
    public async Task<ActionResult<Result<RegistrationDto>>> Submit(
        [FromBody] RegisterForRoomRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _registrationService.SubmitAsync(GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<RegistrationDto>>> GetMy(CancellationToken cancellationToken = default)
    {
        return Ok(await _registrationService.GetMyAsync(GetUserId(), cancellationToken));
    }

    [HttpGet]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<PagedResult<RegistrationDto>>> GetAll(
        [FromQuery] RegistrationFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _registrationService.GetPagedAsync(filter, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _registrationService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpPut("{id:int}/review")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationDto>>> Review(
        int id, [FromBody] ReviewRegistrationRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _registrationService.ReviewAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/assign")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationDto>>> Assign(
        int id, [FromBody] AssignRoomRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _registrationService.AssignRoomAsync(id, GetUserId(), request.RoomId, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/auto-assign")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationDto>>> AutoAssign(int id, CancellationToken cancellationToken = default)
    {
        var result = await _registrationService.AutoAssignRoomAsync(id, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    private int GetUserId()
    {
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? "0";

        return int.TryParse(value, out var id) ? id : 0;
    }
}
