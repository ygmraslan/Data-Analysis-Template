using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Domain.Entities.Identity;
using DataAnalysis.Domain.Entities.Permission;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Repositories;

public class PermissionRepository : IPermissionRepository
{
    private readonly AppDbContext _context;

    public PermissionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Module>> GetModulesWithPermissionsAsync(CancellationToken ct = default)
        => await _context.Modules
            .Include(m => m.Permissions.Where(p => p.IsActive))
                .ThenInclude(p => p.MinimumRole)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task<List<int>> GetUserPermissionIdsAsync(int userId, CancellationToken ct = default)
        => await _context.UserPermissions
            .Where(up => up.UserId == userId && up.DeletedDate == null)
            .Select(up => up.PermissionId)
            .ToListAsync(ct);

    public async Task SyncUserPermissionsAsync(int userId, List<int> permissionIds, CancellationToken ct = default)
    {
        var existingPermissions = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .ToListAsync(ct);

        foreach (var up in existingPermissions.Where(up => up.DeletedDate == null && !permissionIds.Contains(up.PermissionId)))
            up.DeletedDate = DateTime.UtcNow;

        foreach (var up in existingPermissions.Where(up => up.DeletedDate != null && permissionIds.Contains(up.PermissionId)))
            up.DeletedDate = null;

        var existingPermissionIds = existingPermissions.Select(up => up.PermissionId).ToList();
        var toAdd = permissionIds
            .Where(id => !existingPermissionIds.Contains(id))
            .Select(id => new UserPermission
            {
                UserId = userId,
                PermissionId = id,
                CreatedDate = DateTime.UtcNow
            });

        await _context.UserPermissions.AddRangeAsync(toAdd, ct);
    }

    public async Task<List<Role>> GetRolesAsync(CancellationToken ct = default)
        => await _context.Roles
            .AsNoTracking()
            .OrderBy(r => r.Level)
            .ToListAsync(ct);

    public async Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken ct = default)
        => await _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == roleId, ct);

    public async Task<List<int>> GetRolePermissionIdsAsync(int roleId, CancellationToken ct = default)
        => await _context.RolePermissions
            .AsNoTracking()
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.PermissionId)
            .ToListAsync(ct);

    public async Task SyncRolePermissionsAsync(int roleId, List<int> permissionIds, int? actingUserId, CancellationToken ct = default)
    {
        var existing = await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(ct);

        _context.RolePermissions.RemoveRange(existing.Where(rp => !permissionIds.Contains(rp.PermissionId)));

        var existingIds = existing.Select(rp => rp.PermissionId).ToHashSet();
        var toAdd = permissionIds
            .Distinct()
            .Where(id => !existingIds.Contains(id))
            .Select(id => new RolePermission
            {
                RoleId = roleId,
                PermissionId = id,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = actingUserId,
            });

        await _context.RolePermissions.AddRangeAsync(toAdd, ct);
    }

    public async Task<List<Permission>> GetActivePermissionsByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        return await _context.Permissions
            .AsNoTracking()
            .Include(p => p.MinimumRole)
            .Where(p => p.IsActive && idList.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task<bool> UserHasPermissionAsync(int userId, string permissionName, CancellationToken ct = default)
    {
        var role = await GetActiveRoleAsync(userId, ct);

        if (role is null)
            return false;

        // Her yetkiye sahip rol (Süper Admin) her politikayı geçer; izin kaydı olmasa bile kilitlenmesin.
        if (role.HasAllPermissions)
            return true;

        var roleId = role.Id;
        var level = role.Level;

        return await _context.Permissions
            .AsNoTracking()
            .Where(p => p.Name == permissionName && p.MinimumRole.Level <= level)
            .AnyAsync(p =>
                p.RolePermissions.Any(rp => rp.RoleId == roleId) ||
                p.UserPermissions.Any(up => up.UserId == userId && up.DeletedDate == null), ct);
    }

    public async Task<List<Permission>> GetEffectivePermissionsAsync(int userId, CancellationToken ct = default)
    {
        var role = await GetActiveRoleAsync(userId, ct);

        if (role is null)
            return new();

        var query = _context.Permissions.AsNoTracking();

        if (role.HasAllPermissions)
            return await query.Where(p => p.IsActive).ToListAsync(ct);

        var roleId = role.Id;
        var level = role.Level;

        return await query
            .Where(p => p.MinimumRole.Level <= level &&
                (p.RolePermissions.Any(rp => rp.RoleId == roleId) ||
                 p.UserPermissions.Any(up => up.UserId == userId && up.DeletedDate == null)))
            .ToListAsync(ct);
    }

    private async Task<Role?> GetActiveRoleAsync(int userId, CancellationToken ct)
        => await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => u.Role)
            .FirstOrDefaultAsync(ct);

    public async Task<(string Module, string Action, string ActionDescription)?> FindByPolicyNameAsync(string policyName, CancellationToken ct = default)
    {
        var result = await _context.Permissions
            .AsNoTracking()
            .Where(p => p.Name == policyName && p.IsActive)
            .Select(p => new { p.Module.Name, p.Description, PermissionName = p.Name })
            .FirstOrDefaultAsync(ct);

        if (result == null) return null;

        return (result.Name, result.PermissionName, result.Description ?? result.PermissionName);
    }
}
