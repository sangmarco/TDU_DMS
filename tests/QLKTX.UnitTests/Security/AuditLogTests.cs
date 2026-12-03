using Microsoft.EntityFrameworkCore;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;

namespace QLKTX.UnitTests.Security;

public class AuditLogTests
{
    private sealed class FakeAuditContext : IAuditContext
    {
        public int? UserId { get; init; } = 42;
        public string? IpAddress { get; init; } = "127.0.0.1";
        public string? UserAgent { get; init; } = "xunit-test";
    }

    private static ApplicationDbContext CreateDb(IAuditContext? auditContext = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-audit-tests-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options, auditContext);
    }

    [Fact]
    public async Task Create_WritesAuditLog_WithGeneratedEntityIdAndContext()
    {
        using var db = CreateDb(new FakeAuditContext());
        var area = new Area { Code = "AU1", Name = "Khu Audit" };

        db.Areas.Add(area);
        await db.SaveChangesAsync();

        var log = Assert.Single(db.AuditLogs);
        Assert.Equal("Create", log.Action);
        Assert.Equal("Area", log.EntityType);
        Assert.Equal(area.Id, log.EntityId);
        Assert.Equal(42, log.UserId);
        Assert.Equal("127.0.0.1", log.IpAddress);
        Assert.Equal("xunit-test", log.UserAgent);
        Assert.Contains("Khu Audit", log.NewValues);
        Assert.Null(log.OldValues);
    }

    [Fact]
    public async Task Update_WritesOldAndNewValues_ForOnlyModifiedProperties()
    {
        using var db = CreateDb(new FakeAuditContext());
        var area = new Area { Code = "AU2", Name = "old-name" };
        db.Areas.Add(area);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var tracked = await db.Areas.SingleAsync(a => a.Id == area.Id);
        tracked.Name = "new-name";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var log = await db.AuditLogs.SingleAsync(l => l.Action == "Update");
        Assert.Equal("Area", log.EntityType);
        Assert.Equal(area.Id, log.EntityId);
        Assert.Contains("old-name", log.OldValues);
        Assert.Contains("new-name", log.NewValues);
        Assert.DoesNotContain("\"Code\"", log.OldValues);
    }

    [Fact]
    public async Task SoftDelete_WritesDeleteAction_AndKeepsRow()
    {
        using var db = CreateDb(new FakeAuditContext());
        var area = new Area { Code = "AU3", Name = "Khu xóa" };
        db.Areas.Add(area);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var tracked = await db.Areas.SingleAsync(a => a.Id == area.Id);
        db.Areas.Remove(tracked);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var log = await db.AuditLogs.SingleAsync(l => l.Action == "Delete");
        Assert.Equal(area.Id, log.EntityId);
        Assert.Null(log.NewValues);

        var deleted = await db.Areas.IgnoreQueryFilters().SingleAsync(a => a.Id == area.Id);
        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAt);
        Assert.Empty(db.Areas.ToList());
    }

    [Fact]
    public async Task SensitiveEntities_DoNotPersistValues()
    {
        using var db = CreateDb(new FakeAuditContext());
        var user = new User
        {
            UserName = "audit-user",
            Email = "audit@qlktx.local",
            PasswordHash = "$2a$11$secret-hash",
            FullName = "Audit User",
            RoleId = 1
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var create = await db.AuditLogs.SingleAsync(l => l.Action == "Create" && l.EntityType == "User");
        Assert.Null(create.NewValues);
        Assert.Equal(user.Id, create.EntityId);

        var tracked = await db.Users.SingleAsync(u => u.Id == user.Id);
        tracked.PasswordHash = "$2a$11$another-secret-hash";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var update = await db.AuditLogs.SingleAsync(l => l.Action == "Update" && l.EntityType == "User");
        Assert.Null(update.OldValues);
        Assert.Null(update.NewValues);
    }

    [Fact]
    public async Task WithoutAuditContext_StillLogs_WithNullActor()
    {
        using var db = CreateDb();
        db.Areas.Add(new Area { Code = "AU4", Name = "Không ngữ cảnh" });
        await db.SaveChangesAsync();

        var log = Assert.Single(db.AuditLogs);
        Assert.Equal("Create", log.Action);
        Assert.Null(log.UserId);
        Assert.Null(log.IpAddress);
    }
}
