using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Application.Rooms.Services;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[Authorize(Policy = "BQL_Or_Admin")]
public class RoomsController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomsController(IRoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<RoomDto>>> GetAll(
        [FromQuery] RoomFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _roomService.GetPagedAsync(filter, cancellationToken));
    }

    [HttpGet("occupancy-summary")]
    public async Task<ActionResult<OccupancySummaryDto>> GetOccupancySummary(CancellationToken cancellationToken = default)
    {
        return Ok(await _roomService.GetOccupancySummaryAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Result<RoomDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _roomService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    public async Task<ActionResult<Result<RoomDto>>> Create([FromBody] RoomRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _roomService.CreateAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Result<RoomDto>>> Update(int id, [FromBody] RoomRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _roomService.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<Result<RoomDto>>> ChangeStatus(
        int id, [FromBody] ChangeRoomStatusRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Status == null)
        {
            return BadRequest(Result.Failure("Trạng thái không được để trống", "VALIDATION_ERROR"));
        }

        var result = await _roomService.ChangeStatusAsync(id, request.Status.Value, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<Result>> Delete(int id, CancellationToken cancellationToken = default)
    {
        var result = await _roomService.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
