using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using QLKTX.Data;
using QLKTX.Models.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace QLKTX.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _testDbName = $"QLKTX_Test_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Remove existing DbContext registration
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            // Add InMemory database for testing
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(_testDbName);
            });

            // Override JWT settings for testing
            services.Configure<JwtSettings>(options =>
            {
                options.SecretKey = "TestSecretKeyForTestingPurposesOnly12345678901234567890";
                options.Issuer = "TestIssuer";
                options.Audience = "TestAudience";
                options.ExpiryMinutes = 60;
            });

            // Build service provider and seed test data
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
            SeedTestData(db);
        });
    }

    private void SeedTestData(ApplicationDbContext db)
    {
        // Roles are seeded in OnModelCreating
        // Add test users
        var admin = new User
        {
            Id = 1,
            UserName = "admin",
            Email = "admin@tdtu.edu.vn",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            FullName = "Admin Test",
            RoleId = 1,
            IsActive = true,
            IsEmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var bql = new User
        {
            Id = 2,
            UserName = "bql001",
            Email = "bql@tdtu.edu.vn",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Bql@123"),
            FullName = "BQL Test",
            RoleId = 2,
            IsActive = true,
            IsEmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var student = new User
        {
            Id = 3,
            UserName = "SV001234",
            Email = "sv001234@student.tdu.edu.vn",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Student@123"),
            FullName = "Nguyễn Văn An",
            RoleId = 3,
            StudentCode = "SV001234",
            Department = "CNTT",
            ClassName = "CNTT-K64",
            IsActive = true,
            IsEmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.AddRange(admin, bql, student);

        // Add test area
        var area = new Area
        {
            Id = 1,
            Code = "A",
            Name = "Khu A - Nam",
            Description = "Khu nhà nam giới",
            IsActive = true,
            SortOrder = 1,
            CreatedAt = DateTime.UtcNow
        };
        db.Areas.Add(area);

        // Add test rooms
        var rooms = new List<Room>
        {
            new Room { Id = 1, AreaId = 1, RoomTypeId = 1, RoomNumber = "A-101", Floor = 1, Capacity = 1, Status = RoomStatus.Available, IsActive = true, CreatedAt = DateTime.UtcNow },
            new Room { Id = 2, AreaId = 1, RoomTypeId = 2, RoomNumber = "A-102", Floor = 1, Capacity = 2, Status = RoomStatus.Available, IsActive = true, CreatedAt = DateTime.UtcNow },
            new Room { Id = 3, AreaId = 1, RoomTypeId = 2, RoomNumber = "A-201", Floor = 2, Capacity = 2, Status = RoomStatus.Occupied, CurrentOccupancy = 2, IsActive = true, CreatedAt = DateTime.UtcNow },
        };
        db.Rooms.AddRange(rooms);

        // Add test registration period
        var period = new RegistrationPeriod
        {
            Id = 1,
            Code = "HK1_2024",
            Name = "Học kỳ 1 năm 2024",
            StartDate = new DateTime(2024, 6, 1),
            EndDate = new DateTime(2024, 7, 15),
            MoveInDate = new DateTime(2024, 8, 1),
            MoveOutDate = new DateTime(2025, 1, 15),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.RegistrationPeriods.Add(period);

        db.SaveChanges();
    }

    public string GetAuthToken(string role, int userId = 1)
    {
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, role == "Admin" ? "admin" : role == "BQL_KTX" ? "bql001" : "SV001234"),
            new Claim(JwtRegisteredClaimNames.Email, role == "Admin" ? "admin@tdtu.edu.vn" : role == "BQL_KTX" ? "bql@tdtu.edu.vn" : "sv001234@student.tdu.edu.vn"),
            new Claim(ClaimTypes.Role, role),
            new Claim("studentId", role == "SinhVien" ? "3" : "0")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("TestSecretKeyForTestingPurposesOnly12345678901234567890"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "TestIssuer",
            audience: "TestAudience",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class JwtSettings
{
    public string SecretKey { get; set; } = "";
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public int ExpiryMinutes { get; set; }
}