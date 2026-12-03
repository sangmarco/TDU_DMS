using QLKTX.Application.Maintenance.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Maintenance;

public class MaintenanceServiceTests
{
    private static CreateMaintenanceRequest NewRequest(int priority = 2) => new()
    {
        Title = "Đèn phòng bị hỏng",
        Description = "Bóng đèn phòng 101 không sáng",
        Category = "Điện",
        Priority = priority
    };

    private static async Task<(MaintenanceTestHarness Harness, User Student, Room Room, User Staff)> SeedAsync()
    {
        var harness = new MaintenanceTestHarness();
        var student = await harness.SeedStudentAsync();
        var room = await harness.SeedRoomAsync();
        var staff = await harness.SeedStaffAsync();
        await harness.SeedContractAsync(student.Id, room.Id);
        return (harness, student, room, staff);
    }

    [Fact]
    public async Task Create_WithoutActiveContract_Fails()
    {
        using var harness = new MaintenanceTestHarness();
        var student = await harness.SeedStudentAsync();
        var room = await harness.SeedRoomAsync();
        await harness.SeedContractAsync(student.Id, room.Id, ContractStatus.Expired);

        var result = await harness.Maintenance.CreateAsync(student.Id, NewRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal("NO_ACTIVE_CONTRACT", result.ErrorCode);
    }

    [Fact]
    public async Task Create_WithActiveContract_Succeeds_AndNotifiesStudentAndStaff()
    {
        var (harness, student, room, staff) = await SeedAsync();
        using var _h = harness;

        var result = await harness.Maintenance.CreateAsync(student.Id, NewRequest(priority: 3));

        Assert.True(result.IsSuccess);
        Assert.Matches(@"^YC\d{4}0001$", result.Value!.RequestCode);
        Assert.Equal(MaintenanceStatus.Submitted, result.Value.Status);
        Assert.Equal(MaintenancePriority.High, result.Value.Priority);
        Assert.Equal(student.Id, result.Value.StudentId);
        Assert.Equal(room.Id, result.Value.RoomId);
        Assert.Single(result.Value.Updates);

        Assert.Contains(harness.Notifications.Sent, n => n.UserId == student.Id && n.Type == NotificationType.Success);
        Assert.Contains(harness.Notifications.Sent, n => n.UserId == staff.Id && n.Type == NotificationType.MaintenanceUpdate);
    }

    [Fact]
    public async Task Create_WithMismatchedRoom_Fails()
    {
        var (harness, student, _, _) = await SeedAsync();
        using var _h = harness;

        var request = NewRequest();
        request.RoomId = 999_999;

        var result = await harness.Maintenance.CreateAsync(student.Id, request);

        Assert.False(result.IsSuccess);
        Assert.Equal("ROOM_NOT_ASSIGNED", result.ErrorCode);
    }

    [Fact]
    public async Task Assign_ToStudent_Fails_ButStaff_Succeeds()
    {
        var (harness, student, _, staff) = await SeedAsync();
        using var _h = harness;
        var otherStudent = await harness.SeedStudentAsync("Lê Văn C");
        var created = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;

        var invalid = await harness.Maintenance.AssignAsync(created.Id, staff.Id,
            new AssignMaintenanceRequest { AssignedTo = otherStudent.Id });

        Assert.False(invalid.IsSuccess);
        Assert.Equal("ASSIGNEE_NOT_FOUND", invalid.ErrorCode);

        var valid = await harness.Maintenance.AssignAsync(created.Id, staff.Id,
            new AssignMaintenanceRequest { AssignedTo = staff.Id, EstimatedCost = 150_000 });

        Assert.True(valid.IsSuccess);
        Assert.Equal(MaintenanceStatus.Assigned, valid.Value!.Status);
        Assert.Equal(staff.Id, valid.Value.AssignedTo);
        Assert.Equal(150_000m, valid.Value.EstimatedCost);
        Assert.Equal(2, valid.Value.Updates.Count);
    }

    [Fact]
    public async Task Progress_FromSubmitted_Fails()
    {
        var (harness, student, _, _) = await SeedAsync();
        using var _h = harness;
        var created = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;

        var result = await harness.Maintenance.UpdateProgressAsync(created.Id, 1,
            new UpdateMaintenanceRequest { Status = (int)MaintenanceStatus.InProgress, Description = "Bắt đầu" });

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_STATUS", result.ErrorCode);
    }

    [Fact]
    public async Task FullFlow_AssignInProgressComplete_ThenRate()
    {
        var (harness, student, _, staff) = await SeedAsync();
        using var _h = harness;
        var created = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;

        await harness.Maintenance.AssignAsync(created.Id, staff.Id,
            new AssignMaintenanceRequest { AssignedTo = staff.Id, EstimatedCost = 100_000 });

        var inProgress = await harness.Maintenance.UpdateProgressAsync(created.Id, staff.Id,
            new UpdateMaintenanceRequest { Status = (int)MaintenanceStatus.InProgress, Description = "Đang thay bóng" });

        Assert.True(inProgress.IsSuccess);
        Assert.NotNull(inProgress.Value!.StartedAt);

        var waiting = await harness.Maintenance.UpdateProgressAsync(created.Id, staff.Id,
            new UpdateMaintenanceRequest { Status = (int)MaintenanceStatus.WaitingParts, Description = "Chờ vật tư" });

        Assert.True(waiting.IsSuccess);
        Assert.Equal(MaintenanceStatus.WaitingParts, waiting.Value!.Status);

        var completed = await harness.Maintenance.CompleteAsync(created.Id, staff.Id,
            new CompleteMaintenanceRequest { ActualCost = 120_000, Description = "Đã thay bóng mới" });

        Assert.True(completed.IsSuccess);
        Assert.Equal(MaintenanceStatus.Completed, completed.Value!.Status);
        Assert.NotNull(completed.Value.CompletedAt);
        Assert.Equal(120_000m, completed.Value.ActualCost);
        Assert.True(completed.Value.CanRate);

        var rate = await harness.Maintenance.RateAsync(created.Id, student.Id,
            new RateMaintenanceRequest { Rating = 5, Feedback = "Nhanh và thân thiện" });

        Assert.True(rate.IsSuccess);
        Assert.Equal((byte)5, rate.Value!.StudentRating);
        Assert.False(rate.Value.CanRate);

        var secondRate = await harness.Maintenance.RateAsync(created.Id, student.Id,
            new RateMaintenanceRequest { Rating = 4 });

        Assert.False(secondRate.IsSuccess);
        Assert.Equal("RATE_EXISTS", secondRate.ErrorCode);

        Assert.Contains(harness.Notifications.Sent,
            n => n.UserId == student.Id && n.Type == NotificationType.Success && n.Title.Contains("hoàn thành"));
    }

    [Fact]
    public async Task Rate_BeforeCompleted_Fails()
    {
        var (harness, student, _, _) = await SeedAsync();
        using var _h = harness;
        var created = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;

        var result = await harness.Maintenance.RateAsync(created.Id, student.Id, new RateMaintenanceRequest { Rating = 4 });

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_STATUS", result.ErrorCode);
    }

    [Fact]
    public async Task Cancel_ByOtherStudent_IsForbidden_AndOwnerCanCancel()
    {
        var (harness, student, _, _) = await SeedAsync();
        using var _h = harness;
        var created = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;
        var intruder = await harness.SeedStudentAsync("Phạm Văn D");

        var forbidden = await harness.Maintenance.CancelAsync(created.Id, intruder.Id);

        Assert.False(forbidden.IsSuccess);
        Assert.Equal("FORBIDDEN", forbidden.ErrorCode);

        var cancelled = await harness.Maintenance.CancelAsync(created.Id, student.Id);

        Assert.True(cancelled.IsSuccess);
        Assert.Equal(MaintenanceStatus.Cancelled, cancelled.Value!.Status);
    }

    [Fact]
    public async Task Reject_SetsReason_AndBlocksFurtherCancel()
    {
        var (harness, student, _, staff) = await SeedAsync();
        using var _h = harness;
        var created = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;

        var rejected = await harness.Maintenance.RejectAsync(created.Id, staff.Id,
            new RejectMaintenanceRequest { Reason = "Không thuộc phạm vi ký túc xá" });

        Assert.True(rejected.IsSuccess);
        Assert.Equal(MaintenanceStatus.Rejected, rejected.Value!.Status);
        Assert.Equal("Không thuộc phạm vi ký túc xá", rejected.Value.RejectionReason);

        var cancel = await harness.Maintenance.CancelAsync(created.Id, student.Id);

        Assert.False(cancel.IsSuccess);
        Assert.Equal("INVALID_STATUS", cancel.ErrorCode);

        Assert.Contains(harness.Notifications.Sent,
            n => n.UserId == student.Id && n.Type == NotificationType.Warning);
    }

    [Fact]
    public async Task GetMy_ReturnsOnlyOwnRequests_AndFilterWorks()
    {
        var (harness, student, _, _) = await SeedAsync();
        using var _h = harness;
        var otherStudent = await harness.SeedStudentAsync("Hoàng Văn E");
        var otherRoom = await harness.SeedRoomAsync();
        await harness.SeedContractAsync(otherStudent.Id, otherRoom.Id);

        var mine = (await harness.Maintenance.CreateAsync(student.Id, NewRequest())).Value!;
        await harness.Maintenance.CreateAsync(otherStudent.Id, NewRequest(priority: 4));

        var page = await harness.Maintenance.GetMyAsync(student.Id, new MaintenanceFilterRequest());

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(mine.Id, page.Items[0].Id);
        Assert.Equal("Điện", page.Items[0].Category);

        var noMatch = await harness.Maintenance.GetMyAsync(student.Id,
            new MaintenanceFilterRequest { Status = MaintenanceStatus.Completed });

        Assert.Equal(0, noMatch.TotalCount);
    }
}
