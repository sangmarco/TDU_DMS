using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Application.Contracts.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
public class ContractsController : ControllerBase
{
    private readonly IContractService _contractService;

    public ContractsController(IContractService contractService)
    {
        _contractService = contractService;
    }

    [HttpPost]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<ContractDto>>> Create(
        [FromBody] CreateContractRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _contractService.CreateAsync(request, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}/sign")]
    public async Task<ActionResult<Result<ContractDto>>> Sign(int id, CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var isStaff = User.IsInRole("BQL_KTX") || User.IsInRole("Admin");

        if (!isStaff)
        {
            var current = await _contractService.GetByIdAsync(id, cancellationToken);
            if (!current.IsSuccess)
            {
                return NotFound(current);
            }

            if (current.Value!.StudentId != userId)
            {
                return Forbid();
            }
        }

        var result = await _contractService.SignAsync(id, userId, isStaff, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/terminate")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<ContractDto>>> Terminate(
        int id, [FromBody] TerminateContractRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _contractService.TerminateAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/renew")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<ContractDto>>> Renew(
        int id, [FromBody] RenewContractRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _contractService.RenewAsync(id, GetUserId(), request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<PagedResult<ContractDto>>> GetAll(
        [FromQuery] ContractFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _contractService.GetPagedAsync(filter, cancellationToken));
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<ContractDto>>> GetMy(CancellationToken cancellationToken = default)
    {
        return Ok(await _contractService.GetMyAsync(GetUserId(), cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<ContractDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _contractService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpGet("candidates")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<IReadOnlyList<ContractCandidateDto>>> GetCandidates(CancellationToken cancellationToken = default)
    {
        return Ok(await _contractService.GetCandidatesAsync(cancellationToken));
    }

    private int GetUserId()
    {
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? "0";

        return int.TryParse(value, out var id) ? id : 0;
    }
}
