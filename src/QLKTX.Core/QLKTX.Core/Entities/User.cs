using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class User : BaseEntity
{
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public int RoleId { get; set; }
    public string? StudentCode { get; set; }
    public string? Department { get; set; }
    public string? ClassName { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsEmailConfirmed { get; set; } = false;
    public DateTime? LastLoginAt { get; set; }

    public virtual Role Role { get; set; } = null!;
    public virtual ICollection<UserToken> Tokens { get; set; } = new List<UserToken>();
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}

public class Role : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string? Permissions { get; set; }

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}

public class UserToken : BaseEntity
{
    public int UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public TokenType TokenType { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; } = false;

    public virtual User User { get; set; } = null!;
}

public enum TokenType
{
    RefreshToken = 1,
    PasswordReset = 2,
    EmailConfirm = 3
}