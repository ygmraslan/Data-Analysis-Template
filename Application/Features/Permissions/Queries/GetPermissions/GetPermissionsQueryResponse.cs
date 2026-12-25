using DataAnalysis.Application.Features.Permissions.Dtos;

namespace DataAnalysis.Application.Features.Permissions.Queries.GetPermissions;

public class GetPermissionsQueryResponse
{
    public List<ModuleDto> Modules { get; set; } = new();

    /// <summary>Hedef kullanıcının rolü.</summary>
    public RoleDto Role { get; set; } = new();

    /// <summary>
    /// İsteği yapan kişi bu kullanıcının kişisel yetkilerini düzenleyebilir mi.
    /// Her yetkiye sahip rolde anlamsızdır; kendi kaydında kapalıdır.
    /// </summary>
    public bool CanEdit { get; set; }

    /// <summary>İsteği yapan kişi bu kullanıcının rolünü değiştirebilir mi.</summary>
    public bool CanChangeRole { get; set; }
}
