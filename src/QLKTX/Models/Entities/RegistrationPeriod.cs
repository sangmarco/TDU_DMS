namespace QLKTX.Models.Entities;

public class RegistrationPeriod : BaseEntity
{
    public string Code { get; set; } = null!;           // HK1_2024, SUMMER_2024, HK2_2024
    public string Name { get; set; } = null!;           // Học kỳ 1 năm 2024
    public DateTime StartDate { get; set; }             // Mở đăng ký
    public DateTime EndDate { get; set; }               // Đóng đăng ký
    public DateTime MoveInDate { get; set; }            // Ngày nhận phòng
    public DateTime MoveOutDate { get; set; }           // Ngày trả phòng
    public int MaxRegistrationsPerStudent { get; set; } = 1;
    public string? PriorityRules { get; set; }          // JSON: ưu tiên SV xa, khuyết tật, học bổng
    public bool IsActive { get; set; } = true;

    // Navigation
    public virtual ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    public virtual ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}