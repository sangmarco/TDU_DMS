using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QLKTX.Application.Auth.Services;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Auth;

internal sealed class AuthTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public AuthService Auth { get; }
    public JwtService Jwt { get; }
    public AdminAccountSeeder Seeder { get; }
    public JwtSettings Settings { get; }

    public AuthTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        var userRepository = new EfRepository<User>(Db);
        var tokenRepository = new EfRepository<UserToken>(Db);
        var roleRepository = new EfRepository<Role>(Db);
        var unitOfWork = new UnitOfWork(Db);

        Settings = new JwtSettings
        {
            Issuer = "QLKTX",
            Audience = "QLKTX-Users",
            SigningKey = "unit-test-signing-key-at-least-32-characters-long-for-hmac-sha256",
            AccessTokenExpiryMinutes = 15,
            RefreshTokenExpiryDays = 7
        };

        var optionsSnapshot = Options.Create(Settings);
        Jwt = new JwtService(optionsSnapshot);
        Auth = new AuthService(userRepository, tokenRepository, roleRepository, unitOfWork, Jwt, optionsSnapshot);
        Seeder = new AdminAccountSeeder(userRepository, roleRepository, unitOfWork);
    }

    public void Dispose() => Db.Dispose();
}
