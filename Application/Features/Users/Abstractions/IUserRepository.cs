using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Application.Features.Users.Abstractions;

public interface IUserRepository
{
    // Queries
    IQueryable<User> GetUsersQuery();
    Task<User?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<User?> FindByIdAsNoTrackingAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? excludeUserId = null, CancellationToken ct = default);

    // MFA
    Task<UserMfa?> FindMfaByUserIdAsync(int userId, CancellationToken ct = default);
    Task<bool> HasActiveMfaAsync(int userId, CancellationToken ct = default);
    Task<List<int>> GetActiveMfaUserIdsAsync(List<int> userIds, CancellationToken ct = default);
    Task AddMfaAsync(UserMfa userMfa, CancellationToken ct = default);

    // Commands
    Task AddAsync(User user, CancellationToken ct = default);

    // Roles
    /// <summary>Aktif kullanıcının rolü; kullanıcı yoksa ya da pasifse null.</summary>
    Task<Role?> GetActiveUserRoleAsync(int userId, CancellationToken ct = default);

    /// <summary>
    /// Rolü her yetkiye sahip (HasAllPermissions) aktif kullanıcı sayısı;
    /// <paramref name="excludeUserId"/> sayılmaz. Son Süper Admin korumasında kullanılır.
    /// </summary>
    Task<int> CountActiveAllPermissionUsersAsync(int? excludeUserId = null, CancellationToken ct = default);

    /// <summary>Yeni kullanıcıların başlayacağı rol (Roles.IsDefault).</summary>
    Task<int> GetDefaultRoleIdAsync(CancellationToken ct = default);

    /// <summary>En alt rol seviyesi (Roles.Level'ın en küçüğü).</summary>
    Task<int> GetLowestRoleLevelAsync(CancellationToken ct = default);
}
