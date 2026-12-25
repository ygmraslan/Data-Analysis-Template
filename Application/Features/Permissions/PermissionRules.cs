using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Permissions.Dtos;
using DataAnalysis.Domain.Entities.Identity;
using DataAnalysis.Domain.Entities.Permission;

namespace DataAnalysis.Application.Features.Permissions;

internal static class PermissionRules
{
    /// <summary>
    /// İzin bu role verilebilir mi? İznin en düşük rolünün seviyesi rolün
    /// seviyesini aşmamalı. <c>permission.MinimumRole</c> yüklü olmalı.
    /// </summary>
    public static bool IsAssignableTo(Permission permission, Role role)
        => permission.MinimumRole.Level <= role.Level;

    public static string Describe(Permission permission)
        => string.IsNullOrWhiteSpace(permission.Description) ? permission.Name : permission.Description!;

    /// <summary>Denetim kaydı: "Ali Veli için 2 yetki eklendi, 1 yetki kaldırıldı" ve yetki yetki önce/sonra.</summary>
    public static void Record(
        IAuditTrail audit,
        string subject,
        string target,
        IReadOnlyCollection<Permission> added,
        IReadOnlyCollection<Permission> removed)
    {
        var parts = new List<string>();
        if (added.Count > 0) parts.Add($"{added.Count} yetki eklendi");
        if (removed.Count > 0) parts.Add($"{removed.Count} yetki kaldırıldı");
        audit.Describe($"{subject} {string.Join(", ", parts)}", target);

        foreach (var p in added) audit.Change(Describe(p), "Yok", "Var");
        foreach (var p in removed) audit.Change(Describe(p), "Var", "Yok");
    }

    public static PermissionDto ToDto(Permission p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description ?? string.Empty,
        Route = p.Route,
        MinimumRoleId = p.MinimumRoleId,
        MinimumRoleName = p.MinimumRole.Name,
        MinimumRoleLevel = p.MinimumRole.Level,
    };

    public static List<ModuleDto> ToModuleDtos(
        IEnumerable<Module> modules,
        Func<Permission, PermissionDto> map)
        => modules
            .OrderBy(m => m.Id)
            .Select(m => new ModuleDto
            {
                Id = m.Id,
                Name = m.Name,
                Permissions = m.Permissions.OrderBy(p => p.Id).Select(map).ToList(),
            })
            .Where(m => m.Permissions.Count > 0)
            .ToList();
}
