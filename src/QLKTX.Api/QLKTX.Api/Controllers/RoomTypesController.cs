using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Application.Rooms.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/room-types")]
public class RoomTypesController : ControllerBase
{
    private readonly IRoomTypeService _roomTypeService;

    public RoomTypesController(IRoomTypeService roomTypeService)
    {
        _roomTypeService = roomTypeService;
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<PagedResult<RoomTypeDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _roomTypeService.GetPagedAsync(search, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<Result<RoomTypeDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _roomTypeService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RoomTypeDto>>> Create([FromBody] RoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _roomTypeService.CreateAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<RoomTypeDto>>> Update(int id, [FromBody] RoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _roomTypeService.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result>> Delete(int id, CancellationToken cancellationToken = default)
    {
        var result = await _roomTypeService.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
