using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Application.Rooms.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/areas")]
public class AreasController : ControllerBase
{
    private readonly IAreaService _areaService;

    public AreasController(IAreaService areaService)
    {
        _areaService = areaService;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<PagedResult<AreaDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _areaService.GetPagedAsync(search, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<Result<AreaDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _areaService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<AreaDto>>> Create([FromBody] AreaRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _areaService.CreateAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<AreaDto>>> Update(int id, [FromBody] AreaRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _areaService.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result>> Delete(int id, CancellationToken cancellationToken = default)
    {
        var result = await _areaService.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
