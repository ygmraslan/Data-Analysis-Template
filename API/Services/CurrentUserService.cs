using DataAnalysis.Application.Common.Interfaces;
using System.Security.Claims;

namespace DataAnalysis.API.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? UserId
        => int.TryParse(
            _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var id)
            ? id
            : null;

    public string IpAddress
    {
        get
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
            return (ip is { IsIPv4MappedToIPv6: true } ? ip.MapToIPv4() : ip)?.ToString() ?? string.Empty;
        }
    }

    public string UserAgent
        => _httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? string.Empty;
}
