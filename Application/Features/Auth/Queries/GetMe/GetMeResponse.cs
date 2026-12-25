using DataAnalysis.Application.Features.Permissions.Dtos;

namespace DataAnalysis.Application.Features.Auth.Queries.GetMe;

public class GetMeResponse
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    /// <summary>Kullanıcının rolü (Roles tablosu).</summary>
    public RoleDto Role { get; set; } = new();

    /// <summary>Etkin izinler: Süper Admin için tüm aktif izinler, diğerleri için rol varsayılanları ∪ kişisel atamalar.</summary>
    public List<string> Permissions { get; set; } = new();
}
