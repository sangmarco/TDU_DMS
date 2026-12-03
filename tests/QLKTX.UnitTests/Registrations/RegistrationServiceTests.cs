using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Registrations;

public class RegistrationServiceTests
{
    private const int ReviewerId = 1;

    [Fact]
    public async Task Submit_WithoutOpenPeriod_Fails()
    {
        using var h = new RegistrationTestHarness();
        var area = await h.SeedAreaAsync();
        var student = await h.SeedStudentAsync();
        await h.SeedPeriodAsync(open: DateTime.UtcNow.AddDays(1), close: DateTime.UtcNow.AddDays(10));

        var result = await h.Registrations.SubmitAsync(student.Id, new RegisterForRoomRequest { PreferredAreaId = area.Id });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task Submit_CreatesSubmittedRegistration_WithPreferences()
    {
        using var h = new RegistrationTestHarness();
        var area = await h.SeedAreaAsync();
        var area2 = await h.SeedAreaAsync("B");
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();

        var result = await h.Registrations.SubmitAsync(student.Id, new RegisterForRoomRequest
        {
            PreferredAreaId = area.Id,
            PreferredAreaId2 = area2.Id,
            PreferredRoomTypeId = 2,
            PreferredFloor = 3,
            Notes = "Cần phòng yên tĩnh"
        });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(RegistrationStatus.Submitted);
        result.Value.PreferredAreaName.Should().Be("Khu A");
        result.Value.PreferredArea2Name.Should().Be("Khu B");
        result.Value.PreferredFloor.Should().Be(3);
        result.Value.PeriodCode.Should().Be(period.Code);

        var stored = await h.Db.Registrations.SingleAsync();
        stored.Status.Should().Be(RegistrationStatus.Submitted);
    }

    [Fact]
    public async Task Submit_DuplicateActiveRegistration_Fails()
    {
        using var h = new RegistrationTestHarness();
        var area = await h.SeedAreaAsync();
        var student = await h.SeedStudentAsync();
        await h.SeedPeriodAsync();

        var first = await h.Registrations.SubmitAsync(student.Id, new RegisterForRoomRequest { PreferredAreaId = area.Id });
        var second = await h.Registrations.SubmitAsync(student.Id, new RegisterForRoomRequest { PreferredAreaId = area.Id });

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeFalse();
        second.ErrorCode.Should().Be("REGISTRATION_EXISTS");
    }

    [Fact]
    public async Task Submit_AfterRejection_ReusesRowAndResubmits()
    {
        using var h = new RegistrationTestHarness();
        var area = await h.SeedAreaAsync();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var existing = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Rejected);
        existing.RejectionReason = "Hết chỗ";
        await h.Db.SaveChangesAsync();

        var result = await h.Registrations.SubmitAsync(student.Id, new RegisterForRoomRequest
        {
            PreferredAreaId = area.Id,
            PreferredFloor = 2
        });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(existing.Id);
        result.Value.Status.Should().Be(RegistrationStatus.Submitted);
        result.Value.RejectionReason.Should().BeNull();
        (await h.Db.Registrations.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Review_Approve_SetsApprovedAndNotifiesStudent()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Submitted);

        var result = await h.Registrations.ReviewAsync(registration.Id, ReviewerId, new ReviewRegistrationRequest { Approve = true });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(RegistrationStatus.Approved);
        result.Value.ReviewedById.Should().Be(ReviewerId);
        result.Value.ReviewedAt.Should().NotBeNull();
        h.Notifications.Sent.Should().ContainSingle(n =>
            n.UserId == student.Id && n.Type == NotificationType.RegistrationApproved);
    }

    [Fact]
    public async Task Review_RejectWithoutReason_FailsValidation()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Submitted);

        var result = await h.Registrations.ReviewAsync(registration.Id, ReviewerId, new ReviewRegistrationRequest { Approve = false });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task Review_AlreadyApproved_FailsInvalidStatus()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Approved);

        var result = await h.Registrations.ReviewAsync(registration.Id, ReviewerId, new ReviewRegistrationRequest { Approve = true });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("INVALID_STATUS");
    }

    [Fact]
    public async Task Assign_UnapprovedRegistration_Fails()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Submitted);

        var result = await h.Registrations.AssignRoomAsync(registration.Id, ReviewerId, room.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("REGISTRATION_NOT_APPROVED");
    }

    [Fact]
    public async Task Assign_FullRoom_Fails()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id, capacity: 2, occupancy: 2);
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Approved);

        var result = await h.Registrations.AssignRoomAsync(registration.Id, ReviewerId, room.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROOM_FULL");
    }

    [Fact]
    public async Task Assign_CountsReservedSlotsFromApprovedRegistrations()
    {
        using var h = new RegistrationTestHarness();
        var period = await h.SeedPeriodAsync();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id, capacity: 2);

        var first = await h.SeedStudentAsync("SV Một", "sv1@qlktx.local");
        var second = await h.SeedStudentAsync("SV Hai", "sv2@qlktx.local");
        var third = await h.SeedStudentAsync("SV Ba", "sv3@qlktx.local");

        var reg1 = await h.SeedRegistrationAsync(first.Id, period.Id, RegistrationStatus.Approved, room.Id);
        await h.SeedRegistrationAsync(second.Id, period.Id, RegistrationStatus.Approved, room.Id);
        var reg3 = await h.SeedRegistrationAsync(third.Id, period.Id, RegistrationStatus.Approved);

        var assignThird = await h.Registrations.AssignRoomAsync(reg3.Id, ReviewerId, room.Id);

        // Phòng sức chứa 2, đã giữ 2 chỗ (reg1 + reg2 đã duyệt) => hết chỗ
        assignThird.IsSuccess.Should().BeFalse();
        assignThird.ErrorCode.Should().Be("ROOM_FULL");
        reg1.Id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Assign_Success_SetsRoomAndNotifies()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id, roomNumber: "A-205");
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Approved);

        var result = await h.Registrations.AssignRoomAsync(registration.Id, ReviewerId, room.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value!.AssignedRoomId.Should().Be(room.Id);
        result.Value.AssignedRoomNumber.Should().Be("A-205");
        result.Value.AssignedRoomAreaName.Should().Be("Khu A");
        h.Notifications.Sent.Should().ContainSingle(n => n.Type == NotificationType.RoomAssigned);
    }

    [Fact]
    public async Task AutoAssign_PrefersMatchingAreaTypeAndFloor()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var areaA = await h.SeedAreaAsync("A", sortOrder: 0);
        var areaB = await h.SeedAreaAsync("B", sortOrder: 1);

        await h.SeedRoomAsync(areaA.Id, "A-101", floor: 1, roomTypeId: 2);
        await h.SeedRoomAsync(areaB.Id, "B-201", floor: 2, roomTypeId: 2);
        var matching = await h.SeedRoomAsync(areaA.Id, "A-202", floor: 2, roomTypeId: 2);

        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Approved);
        registration.PreferredAreaId = areaA.Id;
        registration.PreferredRoomTypeId = 2;
        registration.PreferredFloor = 2;
        await h.Db.SaveChangesAsync();

        var result = await h.Registrations.AutoAssignRoomAsync(registration.Id, ReviewerId);

        result.IsSuccess.Should().BeTrue();
        result.Value!.AssignedRoomId.Should().Be(matching.Id);
        result.Value.AssignedRoomNumber.Should().Be("A-202");
    }

    [Fact]
    public async Task AutoAssign_NoAvailableRoom_Fails()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var area = await h.SeedAreaAsync();
        await h.SeedRoomAsync(area.Id, capacity: 1, occupancy: 1);
        await h.SeedRoomAsync(area.Id, roomNumber: "A-102", status: RoomStatus.Maintenance);
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Approved);

        var result = await h.Registrations.AutoAssignRoomAsync(registration.Id, ReviewerId);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("NO_ROOM_AVAILABLE");
    }

    [Fact]
    public async Task AutoAssign_AlreadyAssigned_Fails()
    {
        using var h = new RegistrationTestHarness();
        var student = await h.SeedStudentAsync();
        var period = await h.SeedPeriodAsync();
        var area = await h.SeedAreaAsync();
        var room = await h.SeedRoomAsync(area.Id);
        var registration = await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Approved, room.Id);

        var result = await h.Registrations.AutoAssignRoomAsync(registration.Id, ReviewerId);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ALREADY_ASSIGNED");
    }
}
