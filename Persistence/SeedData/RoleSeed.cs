using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Persistence.SeedData;

/// <summary>
/// Sistem rolleri. HasData ile migration'a girer; Id'ler sabittir ve
/// değiştirilmemelidir (Users.RoleId, Permissions.MinimumRoleId bunlara bağlı).
/// </summary>
public static class RoleSeed
{
    public const int KullaniciId = 1;
    public const int AdminId = 2;
    public const int SuperAdminId = 3;

    public static readonly Role[] All =
    {
        new()
        {
            Id = KullaniciId,
            Code = "Kullanici",
            Name = "Kullanıcı",
            Level = 0,
            HasAllPermissions = false,
            IsDefault = true,
            Description = "Varsayılan olarak hiçbir şey görmez; yalnızca kendisine atanan yetkiler.",
        },
        new()
        {
            Id = AdminId,
            Code = "Admin",
            Name = "Admin",
            Level = 1,
            HasAllPermissions = false,
            IsDefault = false,
            Description = "Admin rolünün varsayılan yetkileri + kendisine ayrıca atananlar.",
        },
        new()
        {
            Id = SuperAdminId,
            Code = "SuperAdmin",
            Name = "Süper Admin",
            Level = 2,
            HasAllPermissions = true,
            IsDefault = false,
            Description = "Tüm yetkilere sahip; rol atar ve Admin varsayılanlarını düzenler.",
        },
    };
}
