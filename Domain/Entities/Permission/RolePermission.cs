using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Domain.Entities.Permission;

/// <summary>
/// Bir rolün varsayılan yetkisi. Rolündeki herkes bu yetkiye sahip sayılır;
/// kişisel atamalar (<see cref="UserPermission"/>) bunun üstüne eklenir.
/// Her yetkiye sahip rol (HasAllPermissions) için satır tutulmaz.
/// </summary>
public class RolePermission
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public int PermissionId { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public int? CreatedBy { get; set; }

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
