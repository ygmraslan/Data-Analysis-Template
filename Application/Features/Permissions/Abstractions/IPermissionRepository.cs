using DataAnalysis.Domain.Entities.Identity;
using DataAnalysis.Domain.Entities.Permission;

namespace DataAnalysis.Application.Features.Permissions.Abstractions;

public interface IPermissionRepository
{
    /// <summary>Aktif izinleriyle modüller; izinlerin MinimumRole'ü yüklüdür.</summary>
    Task<List<Module>> GetModulesWithPermissionsAsync(CancellationToken ct = default);

    /// <summary>Kullanıcıya kişisel olarak atanmış izinler (rolden gelenler hariç).</summary>
    Task<List<int>> GetUserPermissionIdsAsync(int userId, CancellationToken ct = default);
    Task SyncUserPermissionsAsync(int userId, List<int> permissionIds, CancellationToken ct = default);

    // Roller
    Task<List<Role>> GetRolesAsync(CancellationToken ct = default);
    Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken ct = default);

    /// <summary>Rolün varsayılan izinleri.</summary>
    Task<List<int>> GetRolePermissionIdsAsync(int roleId, CancellationToken ct = default);
    Task SyncRolePermissionsAsync(int roleId, List<int> permissionIds, int? actingUserId, CancellationToken ct = default);

    /// <summary>Aktif izinleri kimliklerine göre getirir (MinimumRole yüklü); olmayan/pasif kimlikler dönmez.</summary>
    Task<List<Permission>> GetActivePermissionsByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default);

    /// <summary>
    /// Etkin izin kontrolü: pasif kullanıcı hiçbir izni geçemez; rolü
    /// HasAllPermissions olan her izni geçer; diğerleri için rol varsayılanları ∪
    /// kişisel atamalar, iznin MinimumRole seviyesi kullanıcının rol seviyesini aşmıyorsa.
    /// </summary>
    Task<bool> UserHasPermissionAsync(int userId, string permissionName, CancellationToken ct = default);

    /// <summary><see cref="UserHasPermissionAsync"/> ile aynı kurala göre etkin izinlerin listesi.</summary>
    Task<List<Permission>> GetEffectivePermissionsAsync(int userId, CancellationToken ct = default);

    Task<(string Module, string Action, string ActionDescription)?> FindByPolicyNameAsync(string policyName, CancellationToken ct = default);
}
