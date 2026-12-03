using System.Security.Claims;
using QLKTX.Core.Common.Interfaces;

namespace QLKTX.Api;

public sealed class HttpAuditContext : IAuditContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpAuditContext(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public int? UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? _accessor.HttpContext?.User.FindFirst("sub")?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public string? IpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent => _accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}
