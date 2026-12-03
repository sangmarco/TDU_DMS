using BCrypt.Net;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Auth.Services;

// Chỉ seed Admin khi Seed:AdminPassword được cấu hình (tránh tài khoản mặc định trên production).
public class AdminAccountSeeder
{
    private readonly IRepository<User> _userRepository;
    private readonly IRepository<Role> _roleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AdminAccountSeeder(
        IRepository<User> userRepository,
        IRepository<Role> roleRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task EnsureAdminAsync(string userName, string email, string password)
    {
        var existing = await _userRepository.FirstOrDefaultAsync(
            u => u.UserName == userName || u.Email == email);

        if (existing != null)
        {
            return;
        }

        var adminRole = await _roleRepository.FirstOrDefaultAsync(r => r.Name == "Admin");
        if (adminRole == null)
        {
            return;
        }

        await _userRepository.AddAsync(new User
        {
            UserName = userName,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FullName = "Quản trị viên hệ thống",
            RoleId = adminRole.Id,
            IsActive = true,
            IsEmailConfirmed = true
        });

        await _unitOfWork.SaveChangesAsync();
    }
}
