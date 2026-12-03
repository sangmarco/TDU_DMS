using FluentAssertions;
using QLKTX.Application.Auth.DTOs;

namespace QLKTX.UnitTests.Auth;

public class AuthServiceTests
{
    private const string AdminPassword = "Admin@123";

    [Fact]
    public async Task SeededAdmin_CanLogin_WithAdminRole()
    {
        using var h = new AuthTestHarness();
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);

        var result = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = AdminPassword });

        result.IsSuccess.Should().BeTrue();
        result.Value!.User.RoleName.Should().Be("Admin");
        result.Value.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task EnsureAdmin_IsIdempotent()
    {
        using var h = new AuthTestHarness();

        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);

        h.Db.Users.Count().Should().Be(1);
    }

    [Fact]
    public async Task Register_ThenLogin_ReturnsStudentRole()
    {
        using var h = new AuthTestHarness();

        var register = await h.Auth.RegisterAsync(new RegisterRequest
        {
            Email = "sv01@student.edu.vn",
            Password = "Student@123",
            FullName = "Nguyễn Văn A",
            StudentCode = "SV001",
            ClassName = "CNTT01"
        });

        register.IsSuccess.Should().BeTrue();

        var login = await h.Auth.LoginAsync(new LoginRequest
        {
            UserName = "sv01@student.edu.vn",
            Password = "Student@123"
        });

        login.IsSuccess.Should().BeTrue();
        login.Value!.User.RoleName.Should().Be("SinhVien");
        login.Value.User.StudentCode.Should().Be("SV001");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Fails()
    {
        using var h = new AuthTestHarness();
        var request = new RegisterRequest
        {
            Email = "dup@student.edu.vn",
            Password = "Student@123",
            FullName = "Trùng Email"
        };

        (await h.Auth.RegisterAsync(request)).IsSuccess.Should().BeTrue();

        var second = await h.Auth.RegisterAsync(request);

        second.IsSuccess.Should().BeFalse();
        second.ErrorCode.Should().Be("EMAIL_EXISTS");
    }

    [Fact]
    public async Task Login_WrongPassword_Fails()
    {
        using var h = new AuthTestHarness();
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);

        var result = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = "wrong-password" });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task RefreshToken_Rotates_AndRejectsReusedToken()
    {
        using var h = new AuthTestHarness();
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);
        var login = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = AdminPassword });
        var oldRefreshToken = login.Value!.RefreshToken;

        var refresh = await h.Auth.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = oldRefreshToken });

        refresh.IsSuccess.Should().BeTrue();
        refresh.Value!.RefreshToken.Should().NotBe(oldRefreshToken);
        refresh.Value.AccessToken.Should().NotBeNullOrWhiteSpace();

        var reuse = await h.Auth.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = oldRefreshToken });

        reuse.IsSuccess.Should().BeFalse();
        reuse.ErrorCode.Should().Be("INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task ChangePassword_RevokesRefreshTokens_AndUpdatesLogin()
    {
        using var h = new AuthTestHarness();
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);
        var login = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = AdminPassword });

        var change = await h.Auth.ChangePasswordAsync(login.Value!.User.Id, new ChangePasswordRequest
        {
            CurrentPassword = AdminPassword,
            NewPassword = "NewAdmin@456"
        });

        change.IsSuccess.Should().BeTrue();

        var refresh = await h.Auth.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = login.Value.RefreshToken });
        refresh.IsSuccess.Should().BeFalse();

        var oldLogin = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = AdminPassword });
        oldLogin.IsSuccess.Should().BeFalse();

        var newLogin = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = "NewAdmin@456" });
        newLogin.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsProfileWithRole()
    {
        using var h = new AuthTestHarness();
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);
        var login = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = AdminPassword });

        var result = await h.Auth.GetCurrentUserAsync(login.Value!.User.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value!.UserName.Should().Be("admin");
        result.Value.Email.Should().Be("admin@qlktx.local");
        result.Value.RoleName.Should().Be("Admin");
    }

    [Fact]
    public async Task RevokeRefreshToken_MakesRefreshFail()
    {
        using var h = new AuthTestHarness();
        await h.Seeder.EnsureAdminAsync("admin", "admin@qlktx.local", AdminPassword);
        var login = await h.Auth.LoginAsync(new LoginRequest { UserName = "admin", Password = AdminPassword });

        await h.Auth.RevokeRefreshTokenAsync(login.Value!.RefreshToken);

        var refresh = await h.Auth.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = login.Value.RefreshToken });
        refresh.IsSuccess.Should().BeFalse();
    }
}
