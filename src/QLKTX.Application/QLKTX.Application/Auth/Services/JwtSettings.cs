namespace QLKTX.Application.Auth.Services;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "QLKTX";
    public string Audience { get; set; } = "QLKTX-Users";
    public string SigningKey { get; set; } = null!;
    public int AccessTokenExpiryMinutes { get; set; } = 15;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}