using DataAnalysis.Domain.Entities.Permission;

namespace DataAnalysis.Domain.Entities.Identity;

/// <summary>
/// Panel rolü. Rol bilgisi ve hiyerarşi kodda değil bu tabloda tutulur;
/// kod rolleri adıyla değil aşağıdaki kolonlarla tanır.
/// </summary>
public class Role
{
    public int Id { get; set; }

    /// <summary>Değişmeyen teknik ad (ör. Kullanici, Admin, SuperAdmin).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Ekranda görünen ad (ör. Süper Admin).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Hiyerarşi seviyesi; büyük sayı daha yetkili rol demektir.</summary>
    public int Level { get; set; }

    /// <summary>true ise rol her yetki kontrolünü geçer (Süper Admin).</summary>
    public bool HasAllPermissions { get; set; }

    /// <summary>true ise yeni oluşturulan kullanıcılar bu rolle başlar (Kullanıcı).</summary>
    public bool IsDefault { get; set; }

    public string? Description { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
