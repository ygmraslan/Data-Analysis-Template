namespace DataAnalysis.Persistence.SeedData;

/// <summary>
/// Kodun kendisinin eklediği izinler ve rol varsayılanları. DataSeeder açılışta uygular;
/// her adım tekrar çalıştırılabilir (var olan kayda dokunmaz).
///
/// Yeni bir izin eklemek için <see cref="SystemPermissions"/> listesine bir satır eklemek yeterli:
/// <code>
/// new("Sample.Report.View", "Örnek raporu görüntüle", "/sample-report", "Örnek Rapor",
///     RoleSeed.KullaniciId),
/// </code>
/// Kural: yeni izinler hiçbir role (Admin dahil) kendiliğinden verilmez. Süper Admin zaten bütün
/// yetkilere sahiptir; başkalarına Süper Admin, Yetki Yönetimi'nden kendisi atar.
/// <c>GrantToRoleIds</c> yalnız eski kayıtlar için duruyor; yeni izinlerde kullanılmamalı.
/// </summary>
public static class PermissionSeed
{
    public sealed record Definition(
        string Name,
        string Description,
        string Route,
        string ModuleName,
        int MinimumRoleId,
        string? SameModuleAs = null,
        int[]? GrantToRoleIds = null);

    public static readonly Definition[] SystemPermissions =
    {
        new("Roles.Assign", "Kullanıcılara rol ata", "/users", "Yetki Yönetimi",
            RoleSeed.SuperAdminId, SameModuleAs: "Permissions.Assign"),
        new("Roles.ManageDefaults", "Rol varsayılan yetkilerini düzenle", "/permissions", "Yetki Yönetimi",
            RoleSeed.SuperAdminId, SameModuleAs: "Permissions.Assign"),
        new("Profitability.Report.View", "Karlılık raporunu görüntüle", "/profitability", "Karlılık Raporu",
            RoleSeed.KullaniciId, GrantToRoleIds: new[] { RoleSeed.AdminId }),
        new("Profitability.Report.Export", "Karlılık raporunu Excel'e aktar", "/profitability", "Karlılık Raporu",
            RoleSeed.KullaniciId, SameModuleAs: "Profitability.Report.View", GrantToRoleIds: new[] { RoleSeed.AdminId }),
        // Formül değişikliği herkesin gördüğü rakamları değiştirir: en az Admin,
        // kimseye varsayılan verilmez; Süper Admin kişiye/role açıkça atar.
        new("Profitability.Measure.Edit", "Karlılık ölçülerini düzenle (taslak, yayın, geri alma)", "/profitability/measures", "Karlılık Raporu",
            RoleSeed.AdminId, SameModuleAs: "Profitability.Report.View"),
    };

    /// <summary>
    /// Rollerin ilk varsayılanları. Bir rolün hiç varsayılan yetkisi yoksa bir kez
    /// uygulanır; sonrasında Süper Admin'in panelden yaptığı değişikliklere dokunulmaz.
    /// Desen tam ad (Users.View) ya da önek (Dashboard.*) olabilir.
    /// </summary>
    public static readonly Dictionary<int, string[]> InitialRoleDefaults = new()
    {
        [RoleSeed.AdminId] = new[]
        {
            "Dashboard.*", "ExecSummary.*", "CustomSegment.*", "Region.*", "Brand.*",
            "City.*", "Vehicle.*", "Company.*", "Agency.*", "Demo.*", "Conversion.*",
            "Permissions.View", "Permissions.Assign",
            "Users.View", "Users.ViewDetail", "Users.Create", "Users.Update",
        },
    };

    public static bool Matches(string permissionName, IEnumerable<string> patterns)
        => patterns.Any(pattern => pattern.EndsWith(".*", StringComparison.Ordinal)
            ? permissionName.StartsWith(pattern[..^1], StringComparison.Ordinal)
            : permissionName == pattern);
}
