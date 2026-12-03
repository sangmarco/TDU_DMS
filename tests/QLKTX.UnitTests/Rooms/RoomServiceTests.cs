using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Rooms;

public class RoomServiceTests
{
    [Fact]
    public async Task CreateRoom_UsesRoomTypeCapacity_AndStartsAvailable()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();

        var result = await h.Rooms.CreateAsync(new RoomRequest
        {
            AreaId = area.Id,
            RoomTypeId = 2,
            RoomNumber = "A-101",
            Floor = 1
        });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Capacity.Should().Be(2);
        result.Value.CurrentOccupancy.Should().Be(0);
        result.Value.Status.Should().Be(RoomStatus.Available);
        result.Value.AreaName.Should().Be("Khu A");
    }

    [Fact]
    public async Task CreateRoom_DuplicateNumberInSameArea_Fails()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        await h.SeedRoomAsync(area.Id, "A-101");

        var result = await h.Rooms.CreateAsync(new RoomRequest
        {
            AreaId = area.Id,
            RoomTypeId = 1,
            RoomNumber = "A-101",
            Floor = 1
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROOM_NUMBER_EXISTS");
    }

    [Fact]
    public async Task ChangeStatus_AvailableToMaintenance_Succeeds()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);

        var result = await h.Rooms.ChangeStatusAsync(room.Id, RoomStatus.Maintenance);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(RoomStatus.Maintenance);
    }

    [Fact]
    public async Task ChangeStatus_MaintenanceToOccupied_Fails()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);
        await h.Rooms.ChangeStatusAsync(room.Id, RoomStatus.Maintenance);

        var result = await h.Rooms.ChangeStatusAsync(room.Id, RoomStatus.Occupied);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("INVALID_STATUS_TRANSITION");
    }

    [Fact]
    public async Task ChangeStatus_ToOccupiedWithoutResidents_Fails()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);

        var result = await h.Rooms.ChangeStatusAsync(room.Id, RoomStatus.Occupied);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROOM_EMPTY");
    }

    [Fact]
    public async Task ChangeStatus_ToAvailableWithResidents_Fails()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);

        room.CurrentOccupancy = 1;
        room.Status = RoomStatus.Occupied;
        await h.Db.SaveChangesAsync();

        var result = await h.Rooms.ChangeStatusAsync(room.Id, RoomStatus.Available);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROOM_OCCUPIED");
    }

    [Fact]
    public async Task UpdateRoom_CapacityBelowOccupancy_Fails()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);

        room.CurrentOccupancy = 2;
        await h.Db.SaveChangesAsync();

        var result = await h.Rooms.UpdateAsync(room.Id, new RoomRequest
        {
            AreaId = area.Id,
            RoomTypeId = 2,
            RoomNumber = room.RoomNumber,
            Floor = room.Floor,
            Capacity = 1
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("CAPACITY_BELOW_OCCUPANCY");
    }

    [Fact]
    public async Task DeleteArea_WithRooms_Fails()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        await h.SeedRoomAsync(area.Id);

        var result = await h.Areas.DeleteAsync(area.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("AREA_HAS_ROOMS");
    }

    [Fact]
    public async Task OccupancySummary_CountsRoomsByStatus()
    {
        using var h = new RoomTestHarness();
        var area = await h.SeedAreaAsync();
        await h.SeedRoomAsync(area.Id, "A-101");
        var maintenanceRoom = await h.SeedRoomAsync(area.Id, "A-102");
        await h.Rooms.ChangeStatusAsync(maintenanceRoom.Id, RoomStatus.Maintenance);

        var summary = await h.Rooms.GetOccupancySummaryAsync();

        summary.TotalRooms.Should().Be(2);
        summary.Available.Should().Be(1);
        summary.Maintenance.Should().Be(1);
        summary.TotalCapacity.Should().Be(4);
        summary.TotalOccupancy.Should().Be(0);
        summary.OccupancyRate.Should().Be(0);
    }
}
