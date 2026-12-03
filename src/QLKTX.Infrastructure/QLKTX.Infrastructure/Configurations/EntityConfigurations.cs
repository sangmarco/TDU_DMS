using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QLKTX.Core.Entities;

namespace QLKTX.Infrastructure.Configurations;

// Unique index chỉ áp dụng cho bản ghi chưa soft-delete để có thể tái sử dụng mã sau khi xóa.
internal static class UniqueIndex
{
    public const string NotDeleted = "\"IsDeleted\" = false";
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasIndex(u => u.UserName).IsUnique().HasFilter(UniqueIndex.NotDeleted);
        builder.HasIndex(u => u.Email).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasIndex(r => r.Name).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class AreaConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> builder)
    {
        builder.HasIndex(a => a.Code).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.HasIndex(t => t.Code).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasIndex(r => new { r.AreaId, r.RoomNumber }).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class RegistrationPeriodConfiguration : IEntityTypeConfiguration<RegistrationPeriod>
{
    public void Configure(EntityTypeBuilder<RegistrationPeriod> builder)
    {
        builder.HasIndex(p => p.Code).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> builder)
    {
        // Mỗi sinh viên chỉ có một đăng ký cho mỗi kỳ
        builder.HasIndex(r => new { r.StudentId, r.RegistrationPeriodId })
            .IsUnique()
            .HasFilter(UniqueIndex.NotDeleted);

        // Tên khóa ngoại không theo quy ước nên phải chỉ định rõ
        builder.HasOne(r => r.PreferredArea2)
            .WithMany()
            .HasForeignKey(r => r.PreferredAreaId2)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Reviewer)
            .WithMany()
            .HasForeignKey(r => r.ReviewedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InvoiceTypeConfiguration : IEntityTypeConfiguration<InvoiceType>
{
    public void Configure(EntityTypeBuilder<InvoiceType> builder)
    {
        builder.HasIndex(t => t.Code).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class SystemConfigConfiguration : IEntityTypeConfiguration<SystemConfig>
{
    public void Configure(EntityTypeBuilder<SystemConfig> builder)
    {
        builder.HasIndex(c => c.Key).IsUnique().HasFilter(UniqueIndex.NotDeleted);
    }
}

public class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.HasIndex(c => c.ContractCode).IsUnique().HasFilter(UniqueIndex.NotDeleted);
        builder.HasIndex(c => c.StudentId);
        builder.HasIndex(c => c.RoomId);

        builder.HasOne(c => c.Registration)
            .WithMany()
            .HasForeignKey(c => c.RegistrationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tên khóa ngoại không theo quy ước (Approver -> ApprovedBy) nên phải chỉ định rõ
        builder.HasOne(c => c.Approver)
            .WithMany()
            .HasForeignKey(c => c.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.HasIndex(i => i.InvoiceCode).IsUnique().HasFilter(UniqueIndex.NotDeleted);
        builder.HasIndex(i => new { i.StudentId, i.Status });
        builder.HasIndex(i => new { i.RoomId, i.BillingMonth });
        builder.HasIndex(i => new { i.DueDate, i.Status });
    }
}

public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.HasIndex(t => t.TransactionCode).IsUnique().HasFilter(UniqueIndex.NotDeleted);
        builder.HasIndex(t => t.InvoiceId);
    }
}

public class MaintenanceRequestConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
{
    public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
    {
        builder.HasIndex(r => r.RequestCode).IsUnique().HasFilter(UniqueIndex.NotDeleted);
        builder.HasIndex(r => new { r.StudentId, r.Status });
        builder.HasIndex(r => new { r.AssignedTo, r.Status });
        builder.HasIndex(r => r.Status);

        builder.HasOne(r => r.Student)
            .WithMany()
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Room)
            .WithMany()
            .HasForeignKey(r => r.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tên khóa ngoại không theo quy ước (Assignee -> AssignedTo) nên phải chỉ định rõ
        builder.HasOne(r => r.Assignee)
            .WithMany()
            .HasForeignKey(r => r.AssignedTo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MaintenanceUpdateConfiguration : IEntityTypeConfiguration<MaintenanceUpdate>
{
    public void Configure(EntityTypeBuilder<MaintenanceUpdate> builder)
    {
        builder.HasIndex(u => u.RequestId);

        builder.HasOne(u => u.Request)
            .WithMany(r => r.Updates)
            .HasForeignKey(u => u.RequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(u => u.Updater)
            .WithMany()
            .HasForeignKey(u => u.UpdaterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
