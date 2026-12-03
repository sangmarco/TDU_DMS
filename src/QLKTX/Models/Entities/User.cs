namespace QLKTX.Models.Entities;

public class User : BaseEntity
{
    public string UserName { get; set; } = null!;       // MSV cho SV, Email cho BQL/Admin
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public int RoleId { get; set; }                     // 1=Admin, 2=BQL_KTX, 3=SinhVien
    public string? StudentCode { get; set; }            // MSV (chỉ SV)
    public string? Department { get; set; }             // Khoa/Phòng ban
    public string? ClassName { get; set; }              // Lớp (chỉ SV)
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsEmailConfirmed { get; set; } = false;
    public DateTime? LastLoginAt { get; set; }

    // Navigation
    public virtual Role Role { get; set; } = null!;
    public virtual ICollection<UserToken> Tokens { get; set; } = new List<UserToken>();
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}

public class Role : BaseEntity
{
    public string Name { get; set; } = null!;           // Admin, BQL_KTX, SinhVien
    public string? Description { get; set; }
    public string? Permissions { get; set; }            // JSON permissions

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}

public class UserToken : BaseEntity
{
    public int UserId { get; set; }
    public string Token { get; set; } = null!;          // JWT refresh / Reset token hash
    public TokenType TokenType { get; set; }            // RefreshToken, PasswordReset, EmailConfirm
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