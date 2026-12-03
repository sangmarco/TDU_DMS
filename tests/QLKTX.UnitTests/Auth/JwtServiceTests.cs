using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using Microsoft.Extensions.Options;
using QLKTX.Application.Auth.Services;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Auth;

public class JwtServiceTests
{
    private static JwtService CreateService()
    {
        return new JwtService(Options.Create(new JwtSettings
        {
            Issuer = "QLKTX",
            Audience = "QLKTX-Users",
            SigningKey = "unit-test-signing-key-at-least-32-characters-long-for-hmac-sha256",
            AccessTokenExpiryMinutes = 15,
            RefreshTokenExpiryDays = 7
        }));
    }

    private static User CreateUser() => new()
    {
        Id = 42,
        UserName = "admin",
        Email = "admin@qlktx.local",
        FullName = "Quản trị viên",
        PasswordHash = "x",
        StudentCode = "ADM001",
        Role = new Role { Id = 1, Name = "Admin" }
    };

    [Fact]
    public void GenerateAccessToken_ContainsExpectedClaims()
    {
        var service = CreateService();

        var token = service.GenerateAccessToken(CreateUser(), new[] { "admin:*" });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == "42");
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "Admin");
        jwt.Claims.Should().Contain(c => c.Type == "permission" && c.Value == "admin:*");
        jwt.Issuer.Should().Be("QLKTX");
        jwt.Audiences.Should().Contain("QLKTX-Users");
    }

    [Fact]
    public void ValidateToken_ReturnsPrincipal_ForValidToken()
    {
        var service = CreateService();
        var token = service.GenerateAccessToken(CreateUser(), Array.Empty<string>());

        var principal = service.ValidateToken(token);

        principal.Should().NotBeNull();
        service.GetUserIdFromToken(token).Should().Be(42);
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsDifferentRandomValues()
    {
        var service = CreateService();

        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();

        first.Should().NotBe(second);
        first.Length.Should().BeGreaterThan(32);
    }
}
