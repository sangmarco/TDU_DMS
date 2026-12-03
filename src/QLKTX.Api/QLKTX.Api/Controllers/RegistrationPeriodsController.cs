using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Application.Registrations.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/registration-periods")]
public class RegistrationPeriodsController : ControllerBase
{
    private readonly IRegistrationPeriodService _periodService;

    public RegistrationPeriodsController(IRegistrationPeriodService periodService)
    {
        _periodService = periodService;
    }

    [HttpGet]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<PagedResult<RegistrationPeriodDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _periodService.GetPagedAsync(search, page, pageSize, cancellationToken));
    }

    [HttpGet("open")]
    [Authorize]
    public async Task<ActionResult<Result<RegistrationPeriodDto>>> GetOpen(CancellationToken cancellationToken = default)
    {
        var result = await _periodService.GetOpenAsync(cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationPeriodDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _periodService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationPeriodDto>>> Create(
        [FromBody] RegistrationPeriodRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _periodService.CreateAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RegistrationPeriodDto>>> Update(
        int id, [FromBody] RegistrationPeriodRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _periodService.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result>> Delete(int id, CancellationToken cancellationToken = default)
    {
        var result = await _periodService.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
