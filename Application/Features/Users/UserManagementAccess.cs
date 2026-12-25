using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Users.Abstractions;
using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Application.Features.Users;

/// <summary>
/// Kullanıcı yönetimi kapsamı: isteği yapan kişi hangi kullanıcıları görüp
/// yönetebilir? Policy (ör. Users.Update) "bu işlemi yapabilir mi"yi, bu sınıf
/// "kimin üzerinde yapabilir"i belirler. Kural Roles tablosundaki hiyerarşiden okunur:
///
/// - Rolü her yetkiye sahip (HasAllPermissions) olan herkesi yönetir.
/// - Diğerleri yalnızca kendi seviyesinden düşük roldekileri ya da en alt
///   seviyedeki roldekileri (Kullanıcı) yönetir; eş ve üst seviyeler görünmez.
/// </summary>
public sealed class UserManagementAccess
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _userRepository;
    private Role? _actingRole;
    private bool _roleLoaded;
    private int? _lowestLevel;

    public UserManagementAccess(ICurrentUserService currentUser, IUserRepository userRepository)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
    }

    public int? ActingUserId => _currentUser.UserId;

    /// <summary>İsteği yapanın rolü; oturum yoksa ya da kullanıcı pasifse null.</summary>
    public async Task<Role?> GetActingRoleAsync(CancellationToken ct = default)
    {
        if (!_roleLoaded)
        {
            _actingRole = ActingUserId is { } id
                ? await _userRepository.GetActiveUserRoleAsync(id, ct)
                : null;
            _roleLoaded = true;
        }
        return _actingRole;
    }

    /// <summary>İsteği yapanın rolü her yetkiye sahip mi (Süper Admin)?</summary>
    public async Task<bool> HasAllPermissionsAsync(CancellationToken ct = default)
        => (await GetActingRoleAsync(ct))?.HasAllPermissions == true;

    /// <summary>
    /// Hedef kullanıcı üzerinde işlem yapılabilir mi? Hedefin <c>Role</c>'ü yüklü olmalı.
    /// <paramref name="allowSelf"/> kendi kaydını görüntüleme/güncelleme gibi işlemler içindir.
    /// </summary>
    public async Task<bool> CanManageAsync(User target, bool allowSelf, CancellationToken ct = default)
    {
        var role = await GetActingRoleAsync(ct);
        if (role is null) return false;
        if (role.HasAllPermissions) return true;
        if (target.Id == ActingUserId) return allowSelf;

        var lowest = await GetLowestLevelAsync(ct);
        return target.Role.Level < role.Level || target.Role.Level == lowest;
    }

    /// <summary>Listeleme filtresi: <see cref="CanManageAsync"/> ile aynı kural (+ kendisi).</summary>
    public async Task<IQueryable<User>> ApplyVisibilityAsync(IQueryable<User> query, CancellationToken ct = default)
    {
        var role = await GetActingRoleAsync(ct);
        if (role is null) return query.Where(_ => false);
        if (role.HasAllPermissions) return query;

        var self = ActingUserId ?? 0;
        var level = role.Level;
        var lowest = await GetLowestLevelAsync(ct);
        return query.Where(u => u.Id == self || u.Role.Level < level || u.Role.Level == lowest);
    }

    private async Task<int> GetLowestLevelAsync(CancellationToken ct)
        => _lowestLevel ??= await _userRepository.GetLowestRoleLevelAsync(ct);
}
