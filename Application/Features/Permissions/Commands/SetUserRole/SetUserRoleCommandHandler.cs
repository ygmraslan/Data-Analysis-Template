using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Users;
using DataAnalysis.Application.Features.Users.Abstractions;
using DataAnalysis.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Application.Features.Permissions.Commands.SetUserRole;

public class SetUserRoleCommandHandler : IRequestHandler<SetUserRoleCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly UserManagementAccess _access;
    private readonly IAuditTrail _auditTrail;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SetUserRoleCommandHandler> _logger;

    public SetUserRoleCommandHandler(
        IUserRepository userRepository,
        IPermissionRepository permissionRepository,
        UserManagementAccess access,
        IAuditTrail auditTrail,
        IUnitOfWork unitOfWork,
        ILogger<SetUserRoleCommandHandler> logger)
    {
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
        _access = access;
        _auditTrail = auditTrail;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(SetUserRoleCommand request, CancellationToken cancellationToken)
    {
        // Policy (Roles.Assign) zaten yalnızca Süper Admin'e açık; yine de rol
        // atamanın dışarı sızmaması için burada da kontrol edilir.
        if (!await _access.HasAllPermissionsAsync(cancellationToken))
            return Result.Fail("Rol atama yalnızca Süper Admin'e açıktır.", ErrorCodes.Users.OutOfScope);

        // Kendi rolünü değiştirme kapalı: kazara kilitlenmeyi önler.
        if (request.UserId == _access.ActingUserId)
        {
            _logger.LogWarning("User {UserId} attempted to change their own role.", request.UserId);
            return Result.Fail("Kendi rolünüzü değiştiremezsiniz. Bunu başka bir Süper Admin yapabilir.",
                ErrorCodes.Users.CannotChangeOwnRole);
        }

        var newRole = await _permissionRepository.GetRoleByIdAsync(request.RoleId, cancellationToken);
        if (newRole is null)
            return Result.Fail("Rol bulunamadı.", ErrorCodes.Permissions.RoleNotFound);

        var user = await _userRepository.FindByIdAsync(request.UserId, cancellationToken);

        if (user is null)
        {
            _logger.LogWarning("Role change failed: User {UserId} not found.", request.UserId);
            return Result.Fail("User not found.", ErrorCodes.Users.UserNotFound);
        }

        if (user.RoleId == newRole.Id)
            return Result.Ok();

        var previous = user.Role;

        // Her yetkiye sahip son aktif kullanıcı düşürülemez. (Kendi rolünü değiştirme
        // kapalı olduğundan pratikte hep başka biri vardır; bu kontrol son savunma hattı.)
        if (previous.HasAllPermissions && !newRole.HasAllPermissions && user.IsActive
            && await _userRepository.CountActiveAllPermissionUsersAsync(user.Id, cancellationToken) == 0)
        {
            return Result.Fail($"Sistemdeki son aktif {previous.Name}'in rolü düşürülemez.",
                ErrorCodes.Users.LastSuperAdmin);
        }

        user.RoleId = newRole.Id;
        await _unitOfWork.SaveChangesAsync();

        var name = $"{user.FirstName} {user.LastName}";
        _auditTrail.Describe($"{name} rolü değişti: {previous.Name} → {newRole.Name}", name);
        _auditTrail.Change("Rol", previous.Name, newRole.Name);
        _logger.LogInformation("User {UserId} role changed {Previous} -> {Role} by {ActingUserId}.",
            user.Id, previous.Code, newRole.Code, _access.ActingUserId);

        return Result.Ok();
    }
}
