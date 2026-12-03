using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using BCrypt.Net;
using Microsoft.Extensions.Options;
using QLKTX.Application.Auth.DTOs;
using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Auth.Services;

public interface IAuthService
{
    Task<Result<LoginResponse>> LoginAsync(LoginRequest request);
    Task<Result<RefreshTokenResponse>> RefreshTokenAsync(RefreshTokenRequest request);
    Task<Result> RegisterAsync(RegisterRequest request);
    Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request);
    Task<Result> ResetPasswordAsync(ResetPasswordRequest request);
    Task<Result> ChangePasswordAsync(int userId, ChangePasswordRequest request);
    Task<Result> RevokeRefreshTokenAsync(string refreshToken);
    Task<Result<UserDto>> GetCurrentUserAsync(int userId);
}

public class AuthService : IAuthService
{
    private readonly IRepository<User> _userRepository;
    private readonly IRepository<UserToken> _tokenRepository;
    private readonly IRepository<Role> _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtService _jwtService;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        IRepository<User> userRepository,
        IRepository<UserToken> tokenRepository,
        IRepository<Role> roleRepository,
        IUnitOfWork unitOfWork,
        IJwtService jwtService,
        IOptions<JwtSettings> jwtSettings)
    {
        _userRepository = userRepository;
        _tokenRepository = tokenRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _jwtService = jwtService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request)
    {
        var user = await FindUserWithRoleAsync(
            u => u.UserName == request.UserName || u.Email == request.UserName);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Result<LoginResponse>.Failure("Tên đăng nhập hoặc mật khẩu không đúng", "INVALID_CREDENTIALS");
        }

        if (!user.IsActive)
        {
            return Result<LoginResponse>.Failure("Tài khoản đã bị khóa", "ACCOUNT_LOCKED");
        }

        var permissions = GetPermissions(user.Role.Name);
        var accessToken = _jwtService.GenerateAccessToken(user, permissions);
        var refreshToken = _jwtService.GenerateRefreshToken();

        var tokenEntity = new UserToken
        {
            UserId = user.Id,
            TokenHash = BCrypt.Net.BCrypt.HashPassword(refreshToken),
            TokenType = TokenType.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays),
            IsRevoked = false
        };

        await _tokenRepository.AddAsync(tokenEntity);

        user.LastLoginAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();

        return Result<LoginResponse>.Success(new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            User = MapToDto(user)
        });
    }

    public async Task<Result<RefreshTokenResponse>> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var now = DateTime.UtcNow;
        var candidates = await _tokenRepository.GetAllAsync(t =>
            t.TokenType == TokenType.RefreshToken &&
            !t.IsRevoked &&
            t.ExpiresAt > now);

        var storedToken = candidates.FirstOrDefault(t =>
            BCrypt.Net.BCrypt.Verify(request.RefreshToken, t.TokenHash));

        if (storedToken == null)
        {
            return Result<RefreshTokenResponse>.Failure("Refresh token không hợp lệ hoặc đã hết hạn", "INVALID_REFRESH_TOKEN");
        }

        var user = await FindUserWithRoleAsync(u => u.Id == storedToken.UserId);
        if (user == null || !user.IsActive)
        {
            return Result<RefreshTokenResponse>.Failure("Người dùng không tồn tại hoặc đã bị khóa", "USER_NOT_FOUND");
        }

        // Revoke old refresh token
        storedToken.IsRevoked = true;

        // Generate new tokens
        var permissions = GetPermissions(user.Role.Name);
        var newAccessToken = _jwtService.GenerateAccessToken(user, permissions);
        var newRefreshToken = _jwtService.GenerateRefreshToken();

        var newTokenEntity = new UserToken
        {
            UserId = user.Id,
            TokenHash = BCrypt.Net.BCrypt.HashPassword(newRefreshToken),
            TokenType = TokenType.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays),
            IsRevoked = false
        };

        await _tokenRepository.UpdateAsync(storedToken);
        await _tokenRepository.AddAsync(newTokenEntity);
        await _unitOfWork.SaveChangesAsync();

        return Result<RefreshTokenResponse>.Success(new RefreshTokenResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken
        });
    }

    public async Task<Result> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _userRepository.FirstOrDefaultAsync(
            u => u.Email == request.Email || u.UserName == request.Email);

        if (existingUser != null)
        {
            return Result.Failure("Email đã được sử dụng", "EMAIL_EXISTS");
        }

        var studentRole = await _roleRepository.FirstOrDefaultAsync(r => r.Name == "SinhVien");

        if (studentRole == null)
        {
            return Result.Failure("Cấu hình vai trò không hợp lệ", "ROLE_NOT_FOUND");
        }

        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FullName = request.FullName,
            PhoneNumber = request.PhoneNumber,
            StudentCode = request.StudentCode,
            Department = request.Department,
            ClassName = request.ClassName,
            RoleId = studentRole.Id,
            IsActive = true,
            IsEmailConfirmed = false
        };

        await _userRepository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _userRepository.FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null)
        {
            // Không tiết lộ thông tin user tồn tại hay không
            return Result.Success();
        }

        var resetToken = Guid.NewGuid().ToString("N");
        var tokenEntity = new UserToken
        {
            UserId = user.Id,
            TokenHash = BCrypt.Net.BCrypt.HashPassword(resetToken),
            TokenType = TokenType.PasswordReset,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            IsRevoked = false
        };

        await _tokenRepository.AddAsync(tokenEntity);
        await _unitOfWork.SaveChangesAsync();

        // TODO: Gửi email chứa resetToken đến user.Email
        // await _emailService.SendPasswordResetEmailAsync(user.Email, resetToken);

        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var now = DateTime.UtcNow;
        var candidates = await _tokenRepository.GetAllAsync(t =>
            t.TokenType == TokenType.PasswordReset &&
            !t.IsRevoked &&
            t.ExpiresAt > now);

        var storedToken = candidates.FirstOrDefault(t =>
            BCrypt.Net.BCrypt.Verify(request.Token, t.TokenHash));

        if (storedToken == null)
        {
            return Result.Failure("Token đặt lại mật khẩu không hợp lệ hoặc đã hết hạn", "INVALID_RESET_TOKEN");
        }

        var user = await _userRepository.GetByIdAsync(storedToken.UserId);
        if (user == null)
        {
            return Result.Failure("Người dùng không tồn tại", "USER_NOT_FOUND");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _userRepository.UpdateAsync(user);

        storedToken.IsRevoked = true;
        await _tokenRepository.UpdateAsync(storedToken);

        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return Result.Failure("Người dùng không tồn tại", "USER_NOT_FOUND");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return Result.Failure("Mật khẩu hiện tại không đúng", "INVALID_CURRENT_PASSWORD");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _userRepository.UpdateAsync(user);

        // Revoke all refresh tokens
        var userTokens = await _tokenRepository.GetAllAsync(t =>
            t.UserId == userId &&
            t.TokenType == TokenType.RefreshToken &&
            !t.IsRevoked);

        foreach (var token in userTokens)
        {
            token.IsRevoked = true;
            await _tokenRepository.UpdateAsync(token);
        }

        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> RevokeRefreshTokenAsync(string refreshToken)
    {
        var candidates = await _tokenRepository.GetAllAsync(t =>
            t.TokenType == TokenType.RefreshToken &&
            !t.IsRevoked);

        var storedToken = candidates.FirstOrDefault(t =>
            BCrypt.Net.BCrypt.Verify(refreshToken, t.TokenHash));

        if (storedToken != null)
        {
            storedToken.IsRevoked = true;
            await _tokenRepository.UpdateAsync(storedToken);
            await _unitOfWork.SaveChangesAsync();
        }

        return Result.Success();
    }

    public async Task<Result<UserDto>> GetCurrentUserAsync(int userId)
    {
        var user = await FindUserWithRoleAsync(u => u.Id == userId);
        if (user == null)
        {
            return Result<UserDto>.Failure("Người dùng không tồn tại", "USER_NOT_FOUND");
        }

        return Result<UserDto>.Success(MapToDto(user));
    }

    private async Task<User?> FindUserWithRoleAsync(Expression<Func<User, bool>> criteria)
    {
        var users = await _userRepository.GetAllAsync(new UserWithRoleSpecification(criteria));
        return users.FirstOrDefault();
    }

    private static UserDto MapToDto(User user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        Email = user.Email,
        FullName = user.FullName,
        PhoneNumber = user.PhoneNumber,
        RoleName = user.Role.Name,
        StudentCode = user.StudentCode,
        Department = user.Department,
        ClassName = user.ClassName,
        AvatarUrl = user.AvatarUrl,
        IsActive = user.IsActive,
        IsEmailConfirmed = user.IsEmailConfirmed,
        LastLoginAt = user.LastLoginAt
    };

    private sealed class UserWithRoleSpecification : BaseSpecification<User>
    {
        public UserWithRoleSpecification(Expression<Func<User, bool>> criteria)
        {
            AddCriteria(criteria);
            AddInclude(u => u.Role);
        }
    }

    private IEnumerable<string> GetPermissions(string roleName)
    {
        return roleName switch
        {
            "Admin" => new[] { "admin:*" },
            "BQL_KTX" => new[] { "room:*", "registration:*", "contract:*", "billing:*", "maintenance:*", "report:*" },
            "SinhVien" => new[] { "registration:create", "registration:read:own", "contract:read:own", "billing:read:own", "maintenance:create", "maintenance:read:own" },
            _ => Array.Empty<string>()
        };
    }
}