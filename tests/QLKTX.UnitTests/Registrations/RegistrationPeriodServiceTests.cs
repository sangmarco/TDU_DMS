using FluentAssertions;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Registrations;

public class RegistrationPeriodServiceTests
{
    private static RegistrationPeriodRequest ValidRequest(string code = "HK1") => new()
    {
        Code = code,
        Name = "Đăng ký KTX học kỳ 1",
        StartDate = DateTime.UtcNow.AddDays(10),
        EndDate = DateTime.UtcNow.AddMonths(5),
        RegistrationOpen = DateTime.UtcNow.AddDays(-1),
        RegistrationClose = DateTime.UtcNow.AddDays(7),
        IsActive = true
    };

    [Fact]
    public async Task Create_DuplicateCode_Fails()
    {
        using var h = new RegistrationTestHarness();
        await h.Periods.CreateAsync(ValidRequest());

        var result = await h.Periods.CreateAsync(ValidRequest());

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERIOD_CODE_EXISTS");
    }

    [Fact]
    public async Task Create_EndDateBeforeStartDate_FailsValidation()
    {
        using var h = new RegistrationTestHarness();
        var request = ValidRequest();
        request.EndDate = request.StartDate.AddDays(-1);

        var result = await h.Periods.CreateAsync(request);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task Delete_PeriodWithRegistrations_Fails()
    {
        using var h = new RegistrationTestHarness();
        var period = await h.SeedPeriodAsync();
        var student = await h.SeedStudentAsync();
        await h.SeedRegistrationAsync(student.Id, period.Id, RegistrationStatus.Submitted);

        var result = await h.Periods.DeleteAsync(period.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERIOD_HAS_REGISTRATIONS");
    }

    [Fact]
    public async Task GetOpen_ReturnsActivePeriodWithinWindow()
    {
        using var h = new RegistrationTestHarness();
        var closed = await h.SeedPeriodAsync(open: DateTime.UtcNow.AddDays(-10), close: DateTime.UtcNow.AddDays(-5), code: "OLD");
        var open = await h.SeedPeriodAsync(code: "NEW");

        var result = await h.Periods.GetOpenAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(open.Id);
        result.Value.Id.Should().NotBe(closed.Id);
        result.Value.IsOpen.Should().BeTrue();
    }

    [Fact]
    public async Task GetOpen_OutsideWindow_Fails()
    {
        using var h = new RegistrationTestHarness();
        await h.SeedPeriodAsync(open: DateTime.UtcNow.AddDays(1), close: DateTime.UtcNow.AddDays(10));
        await h.SeedPeriodAsync(open: DateTime.UtcNow.AddDays(-10), close: DateTime.UtcNow.AddDays(-5), code: "OLD");

        var result = await h.Periods.GetOpenAsync();

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERIOD_NOT_OPEN");
    }
}
