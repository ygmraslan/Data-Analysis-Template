using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Users;
using DataAnalysis.Application.Features.Users.Abstractions;
using DataAnalysis.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Application.Features.Permissions.Commands.AssignPermissions;

public class AssignPermissionsCommandHandler : IRequestHandler<AssignPermissionsCommand, Result>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUserRepository _userRepository;
    private readonly UserManagementAccess _access;
    private readonly IAuditTrail _auditTrail;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AssignPermissionsCommandHandler> _logger;

    public AssignPermissionsCommandHandler(
        IPermissionRepository permissionRepository,
        IUserRepository userRepository,
        UserManagementAccess access,
        IAuditTrail auditTrail,
        IUnitOfWork unitOfWork,
        ILogger<AssignPermissionsCommandHandler> logger)
    {
        _permissionRepository = permissionRepository;
        _userRepository = userRepository;
        _access = access;
        _auditTrail = auditTrail;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(
        AssignPermissionsCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.FindByIdAsNoTrackingAsync(request.UserId, cancellationToken);

        if (user == null || !await _access.CanManageAsync(user, allowSelf: false, cancellationToken))
        {
            _logger.LogWarning("Permission assignment failed: User {UserId} not found or out of scope for {ActingUserId}.",
                request.UserId, _access.ActingUserId);
            return Result.Fail("User not found.", ErrorCodes.Users.UserNotFound);
        }

        if (user.Role.HasAllPermissions)
            return Result.Fail($"{user.Role.Name} tüm yetkilere sahiptir.", ErrorCodes.Permissions.SuperAdminHasAll);

        var actorHasAll = await _access.HasAllPermissionsAsync(cancellationToken);

        // Değişiklik yalnızca aktif izinler üzerinden hesaplanır; ekranda görünmeyen
        // pasif izinlerin eski atamalarına dokunulmaz.
        var currentIds = await _permissionRepository.GetUserPermissionIdsAsync(user.Id, cancellationToken);
        var currentActive = (await _permissionRepository.GetActivePermissionsByIdsAsync(currentIds, cancellationToken))
            .ToDictionary(p => p.Id);
        var inactiveKept = currentIds.Where(id => !currentActive.ContainsKey(id));

        var requested = await _permissionRepository.GetActivePermissionsByIdsAsync(request.PermissionIds, cancellationToken);
        if (requested.Count != request.PermissionIds.Distinct().Count())
            return Result.Fail("Geçersiz yetki seçimi.", ErrorCodes.Permissions.InvalidPermission);

        var requestedIds = requested.Select(p => p.Id).ToHashSet();
        var added = requested.Where(p => !currentActive.ContainsKey(p.Id)).ToList();
        var removed = currentActive.Values.Where(p => !requestedIds.Contains(p.Id)).ToList();

        var notAssignable = added.Where(p => !PermissionRules.IsAssignableTo(p, user.Role)).ToList();
        if (notAssignable.Count > 0)
            return Result.Fail(
                $"Bu yetkiler {user.Role.Name} rolüne atanamaz: {string.Join(", ", notAssignable.Select(PermissionRules.Describe))}",
                ErrorCodes.Permissions.NotAssignableToRole);

        // Süper Admin olmayan kişi kendinde olmayan bir izni veremez ve alamaz;
        // aksi hâlde yeni açtığı bir hesaba kendisine kapalı izinleri verebilirdi.
        if (!actorHasAll && _access.ActingUserId is { } actorId)
        {
            var actorIds = (await _permissionRepository.GetEffectivePermissionsAsync(actorId, cancellationToken))
                .Select(p => p.Id).ToHashSet();
            var notHeld = added.Concat(removed).Where(p => !actorIds.Contains(p.Id)).ToList();
            if (notHeld.Count > 0)
                return Result.Fail(
                    $"Kendinizde olmayan yetkileri değiştiremezsiniz: {string.Join(", ", notHeld.Select(PermissionRules.Describe))}",
                    ErrorCodes.Permissions.NotHeldByActor);
        }

        if (added.Count == 0 && removed.Count == 0)
            return Result.Ok("Permissions updated successfully.");

        try
        {
            await _unitOfWork.BeginTransactionAsync();
            await _permissionRepository.SyncUserPermissionsAsync(
                request.UserId, requestedIds.Concat(inactiveKept).ToList(), cancellationToken);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Permission assignment failed for UserId: {UserId}", request.UserId);
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var name = $"{user.FirstName} {user.LastName}";
        PermissionRules.Record(_auditTrail, $"{name} için", name, added, removed);
        _logger.LogInformation("Permissions successfully synced for UserId: {UserId}", request.UserId);
        return Result.Ok("Permissions updated successfully.");
    }
}
