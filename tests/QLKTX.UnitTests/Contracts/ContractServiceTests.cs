using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Contracts;

public class ContractServiceTests
{
    private sealed record Scenario(
        ContractTestHarness Harness,
        User Student,
        User Staff,
        Registration Registration,
        Room Room,
        RegistrationPeriod Period);

    private static async Task<Scenario> SeedApprovedAsync(
        int capacity = 2, RoomStatus roomStatus = RoomStatus.Available, int occupancy = 0)
    {
        var harness = new ContractTestHarness();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync(1_500_000);
        var student = await harness.SeedStudentAsync();
        var staff = await harness.SeedStaffAsync();
        var period = await harness.SeedPeriodAsync();
        var room = await harness.SeedRoomAsync(area.Id, roomType.Id, capacity: capacity, status: roomStatus, occupancy: occupancy);
        var registration = await harness.SeedRegistrationAsync(
            student.Id, period.Id, RegistrationStatus.Approved, room.Id);

        return new Scenario(harness, student, staff, registration, room, period);
    }

    [Fact]
    public async Task Create_From_NonApproved_Registration_Fails()
    {
        using var harness = new ContractTestHarness();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync();
        var student = await harness.SeedStudentAsync();
        var staff = await harness.SeedStaffAsync();
        var period = await harness.SeedPeriodAsync();
        var room = await harness.SeedRoomAsync(area.Id, roomType.Id);
        var registration = await harness.SeedRegistrationAsync(
            student.Id, period.Id, RegistrationStatus.Submitted, room.Id);

        var result = await harness.Contracts.CreateAsync(
            new CreateContractRequest { RegistrationId = registration.Id }, staff.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("REGISTRATION_NOT_APPROVED");
    }

    [Fact]
    public async Task Create_Success_Creates_Draft_With_Deposit_And_FirstMonth_Invoices()
    {
        var scene = await SeedApprovedAsync();

        var result = await scene.Harness.Contracts.CreateAsync(
            new CreateContractRequest { RegistrationId = scene.Registration.Id }, scene.Staff.Id);

        result.IsSuccess.Should().BeTrue();
        var contract = result.Value!;
        contract.Status.Should().Be(ContractStatus.Draft);
        contract.ContractCode.Should().StartWith("HD");
        contract.MonthlyRent.Should().Be(1_500_000);
        contract.DepositAmount.Should().Be(1_500_000);
        contract.StartDate.Should().Be(scene.Period.StartDate.Date);
        contract.EndDate.Should().Be(scene.Period.EndDate.Date);
        contract.RoomId.Should().Be(scene.Room.Id);

        var invoices = await scene.Harness.Db.Invoices
            .Where(i => i.ContractId == contract.Id)
            .Include(i => i.InvoiceType)
            .ToListAsync();

        invoices.Should().HaveCount(2);
        invoices.Should().Contain(i => i.InvoiceType.Code == "DEPOSIT" && i.Amount == 1_500_000);
        invoices.Should().Contain(i => i.InvoiceType.Code == "ROOM_FEE" && i.Amount == 1_500_000);
        invoices.Should().OnlyContain(i => i.Status == InvoiceStatus.Unpaid);

        scene.Harness.Notifications.Sent.Should().Contain(n => n.Type == NotificationType.Info);
    }

    [Fact]
    public async Task Create_With_Dates_Outside_Period_Fails()
    {
        var scene = await SeedApprovedAsync();

        var result = await scene.Harness.Contracts.CreateAsync(new CreateContractRequest
        {
            RegistrationId = scene.Registration.Id,
            StartDate = scene.Period.StartDate.AddDays(-10),
            EndDate = scene.Period.EndDate.AddDays(10)
        }, scene.Staff.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DATES_OUTSIDE_PERIOD");
    }

    [Fact]
    public async Task Create_When_Room_Not_Available_Fails()
    {
        var scene = await SeedApprovedAsync(roomStatus: RoomStatus.Maintenance);

        var result = await scene.Harness.Contracts.CreateAsync(
            new CreateContractRequest { RegistrationId = scene.Registration.Id }, scene.Staff.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROOM_NOT_AVAILABLE");
    }

    [Fact]
    public async Task Create_Twice_For_Same_Registration_Fails()
    {
        var scene = await SeedApprovedAsync();
        var request = new CreateContractRequest { RegistrationId = scene.Registration.Id };

        var first = await scene.Harness.Contracts.CreateAsync(request, scene.Staff.Id);
        var second = await scene.Harness.Contracts.CreateAsync(request, scene.Staff.Id);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeFalse();
        second.ErrorCode.Should().Be("CONTRACT_EXISTS");
    }

    [Fact]
    public async Task Sign_Activates_Contract_And_Occupies_Room()
    {
        var scene = await SeedApprovedAsync();
        var created = await scene.Harness.Contracts.CreateAsync(
            new CreateContractRequest { RegistrationId = scene.Registration.Id }, scene.Staff.Id);

        var result = await scene.Harness.Contracts.SignAsync(created.Value!.Id, scene.Staff.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(ContractStatus.Active);
        result.Value.SignedAt.Should().NotBeNull();
        result.Value.ApprovedById.Should().Be(scene.Staff.Id);

        var room = await scene.Harness.Db.Rooms.FindAsync(scene.Room.Id);
        room!.Status.Should().Be(RoomStatus.Occupied);
        room.CurrentOccupancy.Should().Be(1);

        scene.Harness.Notifications.Sent.Should().Contain(n => n.Type == NotificationType.ContractSigned);

        var signAgain = await scene.Harness.Contracts.SignAsync(created.Value.Id, scene.Staff.Id);
        signAgain.IsSuccess.Should().BeFalse();
        signAgain.ErrorCode.Should().Be("INVALID_STATUS");
    }

    [Fact]
    public async Task Sign_When_Room_Full_Fails()
    {
        using var harness = new ContractTestHarness();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync();
        var staff = await harness.SeedStaffAsync();
        var period = await harness.SeedPeriodAsync();
        var room = await harness.SeedRoomAsync(area.Id, roomType.Id, capacity: 1);

        var studentA = await harness.SeedStudentAsync("Sinh viên A");
        var studentB = await harness.SeedStudentAsync("Sinh viên B");
        var regA = await harness.SeedRegistrationAsync(studentA.Id, period.Id, RegistrationStatus.Approved, room.Id);
        var regB = await harness.SeedRegistrationAsync(studentB.Id, period.Id, RegistrationStatus.Approved, room.Id);

        var first = await harness.Contracts.CreateAsync(new CreateContractRequest { RegistrationId = regA.Id }, staff.Id);
        var second = await harness.Contracts.CreateAsync(new CreateContractRequest { RegistrationId = regB.Id }, staff.Id);
        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();

        var signFirst = await harness.Contracts.SignAsync(first.Value!.Id, staff.Id);
        var signSecond = await harness.Contracts.SignAsync(second.Value!.Id, staff.Id);

        signFirst.IsSuccess.Should().BeTrue();
        signSecond.IsSuccess.Should().BeFalse();
        signSecond.ErrorCode.Should().Be("ROOM_FULL");

        var storedRoom = await harness.Db.Rooms.FindAsync(room.Id);
        storedRoom!.CurrentOccupancy.Should().Be(1);
    }

    [Fact]
    public async Task Terminate_Active_Contract_Frees_Room()
    {
        var scene = await SeedApprovedAsync();
        var created = await scene.Harness.Contracts.CreateAsync(
            new CreateContractRequest { RegistrationId = scene.Registration.Id }, scene.Staff.Id);
        await scene.Harness.Contracts.SignAsync(created.Value!.Id, scene.Staff.Id);

        var result = await scene.Harness.Contracts.TerminateAsync(
            created.Value.Id, scene.Staff.Id, new TerminateContractRequest { Reason = "Sinh viên chuyển trường" });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Status.Should().Be(ContractStatus.Terminated);
        result.Value.TerminatedAt.Should().NotBeNull();
        result.Value.TerminationReason.Should().Be("Sinh viên chuyển trường");

        var room = await scene.Harness.Db.Rooms.FindAsync(scene.Room.Id);
        room!.CurrentOccupancy.Should().Be(0);
        room.Status.Should().Be(RoomStatus.Available);
    }

    [Fact]
    public async Task Renew_Creates_Draft_Successor_And_Keeps_Occupancy_On_Sign()
    {
        var scene = await SeedApprovedAsync();
        var firstStart = scene.Period.StartDate;
        var firstEnd = firstStart.AddMonths(2);

        var created = await scene.Harness.Contracts.CreateAsync(new CreateContractRequest
        {
            RegistrationId = scene.Registration.Id,
            StartDate = firstStart,
            EndDate = firstEnd
        }, scene.Staff.Id);
        await scene.Harness.Contracts.SignAsync(created.Value!.Id, scene.Staff.Id);

        var newStart = firstEnd;
        var newEnd = firstEnd.AddMonths(2);
        var renewed = await scene.Harness.Contracts.RenewAsync(created.Value.Id, scene.Staff.Id,
            new RenewContractRequest { StartDate = newStart, EndDate = newEnd });

        renewed.IsSuccess.Should().BeTrue();
        var successor = renewed.Value!;
        successor.Id.Should().NotBe(created.Value.Id);
        successor.Status.Should().Be(ContractStatus.Draft);
        successor.ContractCode.Should().NotBe(created.Value.ContractCode);
        successor.StartDate.Should().Be(newStart);
        successor.EndDate.Should().Be(newEnd);
        successor.DepositAmount.Should().Be(0);

        var invoices = await scene.Harness.Db.Invoices.Where(i => i.ContractId == successor.Id).ToListAsync();
        invoices.Should().BeEmpty();

        var oldContract = await scene.Harness.Db.Contracts.FindAsync(created.Value.Id);
        oldContract!.Status.Should().Be(ContractStatus.Renewed);

        var signSuccessor = await scene.Harness.Contracts.SignAsync(successor.Id, scene.Staff.Id);
        signSuccessor.IsSuccess.Should().BeTrue();

        var room = await scene.Harness.Db.Rooms.FindAsync(scene.Room.Id);
        room!.CurrentOccupancy.Should().Be(1);
        room.Status.Should().Be(RoomStatus.Occupied);
    }

    [Fact]
    public async Task Renew_Before_Old_End_Date_Fails()
    {
        var scene = await SeedApprovedAsync();
        var created = await scene.Harness.Contracts.CreateAsync(
            new CreateContractRequest { RegistrationId = scene.Registration.Id }, scene.Staff.Id);
        await scene.Harness.Contracts.SignAsync(created.Value!.Id, scene.Staff.Id);

        var result = await scene.Harness.Contracts.RenewAsync(created.Value.Id, scene.Staff.Id,
            new RenewContractRequest
            {
                StartDate = created.Value.StartDate.AddDays(10),
                EndDate = created.Value.EndDate.AddMonths(1)
            });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("INVALID_START_DATE");
    }

    [Fact]
    public async Task GetMy_Returns_Only_Student_Contracts()
    {
        using var harness = new ContractTestHarness();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync();
        var staff = await harness.SeedStaffAsync();
        var period = await harness.SeedPeriodAsync();
        var roomA = await harness.SeedRoomAsync(area.Id, roomType.Id, roomNumber: "A-101");
        var roomB = await harness.SeedRoomAsync(area.Id, roomType.Id, roomNumber: "A-102");

        var studentA = await harness.SeedStudentAsync("Sinh viên A");
        var studentB = await harness.SeedStudentAsync("Sinh viên B");
        var regA = await harness.SeedRegistrationAsync(studentA.Id, period.Id, RegistrationStatus.Approved, roomA.Id);
        var regB = await harness.SeedRegistrationAsync(studentB.Id, period.Id, RegistrationStatus.Approved, roomB.Id);

        await harness.Contracts.CreateAsync(new CreateContractRequest { RegistrationId = regA.Id }, staff.Id);
        await harness.Contracts.CreateAsync(new CreateContractRequest { RegistrationId = regB.Id }, staff.Id);

        var mine = await harness.Contracts.GetMyAsync(studentA.Id);

        mine.Should().HaveCount(1);
        mine[0].StudentId.Should().Be(studentA.Id);
    }
}
