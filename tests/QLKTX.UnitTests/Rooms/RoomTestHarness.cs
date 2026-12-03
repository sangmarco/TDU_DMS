using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Application.Rooms.Services;
using QLKTX.Application.Rooms.Validators;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Rooms;

internal sealed class RoomTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public AreaService Areas { get; }
    public RoomTypeService RoomTypes { get; }
    public RoomService Rooms { get; }

    public RoomTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-room-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        var areaRepository = new EfRepository<Area>(Db);
        var roomTypeRepository = new EfRepository<RoomType>(Db);
        var roomRepository = new EfRepository<Room>(Db);
        var unitOfWork = new UnitOfWork(Db);

        Areas = new AreaService(areaRepository, roomRepository, unitOfWork, new AreaRequestValidator());
        RoomTypes = new RoomTypeService(roomTypeRepository, roomRepository, unitOfWork, new RoomTypeRequestValidator());
        Rooms = new RoomService(roomRepository, areaRepository, roomTypeRepository, unitOfWork, new RoomRequestValidator());
    }

    public async Task<Area> SeedAreaAsync(string code = "A")
    {
        var result = await Areas.CreateAsync(new AreaRequest
        {
            Code = code,
            Name = $"Khu {code}",
            IsActive = true
        });

        result.IsSuccess.Should().BeTrue();
        return await Db.Areas.SingleAsync(a => a.Code == code);
    }

    public async Task<Room> SeedRoomAsync(int areaId, string roomNumber = "A-101")
    {
        var result = await Rooms.CreateAsync(new RoomRequest
        {
            AreaId = areaId,
            RoomTypeId = 2,
            RoomNumber = roomNumber,
            Floor = 1
        });

        result.IsSuccess.Should().BeTrue();
        return await Db.Rooms.SingleAsync(r => r.RoomNumber == roomNumber);
    }

    public void Dispose() => Db.Dispose();
}
