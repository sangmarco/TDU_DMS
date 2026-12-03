using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Admin.Models;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Application.Rooms.Services;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Controllers;

[Authorize(Roles = "Admin,BQL_KTX")]
public class RoomController : Controller
{
    private readonly IAreaService _areaService;
    private readonly IRoomTypeService _roomTypeService;
    private readonly IRoomService _roomService;

    public RoomController(IAreaService areaService, IRoomTypeService roomTypeService, IRoomService roomService)
    {
        _areaService = areaService;
        _roomTypeService = roomTypeService;
        _roomService = roomService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] RoomFilterRequest filter, CancellationToken cancellationToken)
    {
        var viewModel = new RoomListViewModel
        {
            Filter = filter,
            Rooms = await _roomService.GetPagedAsync(filter, cancellationToken),
            Areas = await _areaService.GetAllAsync(true, cancellationToken),
            RoomTypes = await _roomTypeService.GetAllAsync(true, cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
        => View(await BuildRoomFormAsync(null, cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomFormViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildRoomFormAsync(null, cancellationToken, form.Room));
        }

        var result = await _roomService.CreateAsync(form.Room, cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(await BuildRoomFormAsync(null, cancellationToken, form.Room));
        }

        TempData["Success"] = $"Đã thêm phòng {result.Value!.RoomNumber}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _roomService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var room = result.Value!;
        var request = new RoomRequest
        {
            AreaId = room.AreaId,
            RoomTypeId = room.RoomTypeId,
            RoomNumber = room.RoomNumber,
            Floor = room.Floor,
            Capacity = room.Capacity,
            PricePerMonth = room.PricePerMonth,
            Description = room.Description
        };

        return View(await BuildRoomFormAsync(id, cancellationToken, request));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomFormViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildRoomFormAsync(id, cancellationToken, form.Room));
        }

        var result = await _roomService.UpdateAsync(id, form.Room, cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(await BuildRoomFormAsync(id, cancellationToken, form.Room));
        }

        TempData["Success"] = $"Đã cập nhật phòng {result.Value!.RoomNumber}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _roomService.DeleteAsync(id, cancellationToken);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Đã xóa phòng" : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, RoomStatus status, CancellationToken cancellationToken)
    {
        var result = await _roomService.ChangeStatusAsync(id, status, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Phòng {result.Value!.RoomNumber}: {result.Value.StatusName}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AreaIndex(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var viewModel = new AreaListViewModel
        {
            Search = search,
            Areas = await _areaService.GetPagedAsync(search, page, 10, cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult AreaCreate() => View(new AreaRequest());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AreaCreate(AreaRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await _areaService.CreateAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(request);
        }

        TempData["Success"] = $"Đã thêm khu nhà {result.Value!.Name}";
        return RedirectToAction(nameof(AreaIndex));
    }

    [HttpGet]
    public async Task<IActionResult> AreaEdit(int id, CancellationToken cancellationToken)
    {
        var result = await _areaService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(AreaIndex));
        }

        var area = result.Value!;
        ViewData["AreaId"] = area.Id;
        return View(new AreaRequest
        {
            Code = area.Code,
            Name = area.Name,
            Description = area.Description,
            IsActive = area.IsActive,
            SortOrder = area.SortOrder
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AreaEdit(int id, AreaRequest request, CancellationToken cancellationToken)
    {
        ViewData["AreaId"] = id;

        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await _areaService.UpdateAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(request);
        }

        TempData["Success"] = $"Đã cập nhật khu nhà {result.Value!.Name}";
        return RedirectToAction(nameof(AreaIndex));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AreaDelete(int id, CancellationToken cancellationToken)
    {
        var result = await _areaService.DeleteAsync(id, cancellationToken);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Đã xóa khu nhà" : result.Error;
        return RedirectToAction(nameof(AreaIndex));
    }

    [HttpGet]
    public async Task<IActionResult> RoomTypeIndex(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var viewModel = new RoomTypeListViewModel
        {
            Search = search,
            RoomTypes = await _roomTypeService.GetPagedAsync(search, page, 10, cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult RoomTypeCreate() => View(new RoomTypeRequest());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoomTypeCreate(RoomTypeRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await _roomTypeService.CreateAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(request);
        }

        TempData["Success"] = $"Đã thêm loại phòng {result.Value!.Name}";
        return RedirectToAction(nameof(RoomTypeIndex));
    }

    [HttpGet]
    public async Task<IActionResult> RoomTypeEdit(int id, CancellationToken cancellationToken)
    {
        var result = await _roomTypeService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(RoomTypeIndex));
        }

        var roomType = result.Value!;
        ViewData["RoomTypeId"] = roomType.Id;
        return View(new RoomTypeRequest
        {
            Code = roomType.Code,
            Name = roomType.Name,
            Capacity = roomType.Capacity,
            BasePrice = roomType.BasePrice,
            Description = roomType.Description,
            IsActive = roomType.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoomTypeEdit(int id, RoomTypeRequest request, CancellationToken cancellationToken)
    {
        ViewData["RoomTypeId"] = id;

        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await _roomTypeService.UpdateAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(request);
        }

        TempData["Success"] = $"Đã cập nhật loại phòng {result.Value!.Name}";
        return RedirectToAction(nameof(RoomTypeIndex));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoomTypeDelete(int id, CancellationToken cancellationToken)
    {
        var result = await _roomTypeService.DeleteAsync(id, cancellationToken);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Đã xóa loại phòng" : result.Error;
        return RedirectToAction(nameof(RoomTypeIndex));
    }

    private async Task<RoomFormViewModel> BuildRoomFormAsync(
        int? id, CancellationToken cancellationToken, RoomRequest? room = null)
    {
        return new RoomFormViewModel
        {
            Id = id,
            Room = room ?? new RoomRequest(),
            Areas = await _areaService.GetAllAsync(id.HasValue, cancellationToken),
            RoomTypes = await _roomTypeService.GetAllAsync(id.HasValue, cancellationToken)
        };
    }
}
