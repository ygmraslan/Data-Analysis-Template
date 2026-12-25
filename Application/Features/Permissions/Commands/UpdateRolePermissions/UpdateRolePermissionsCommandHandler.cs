using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Permissions.Queries.GetRolePermissions;
using DataAnalysis.Application.Features.Users;
using DataAnalysis.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Application.Features.Permissions.Commands.UpdateRolePermissions;

public class UpdateRolePermissionsCommandHandler : IRequestHandler<UpdateRolePermissionsCommand, Result>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly UserManagementAccess _access;
    private readonly IAuditTrail _auditTrail;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateRolePermissionsCommandHandler> _logger;

    public UpdateRolePermissionsCommandHandler(
        IPermissionRepository permissionRepository,
        UserManagementAccess access,
        IAuditTrail auditTrail,
        IUnitOfWork unitOfWork,
        ILogger<UpdateRolePermissionsCommandHandler> logger)
    {
        _permissionRepository = permissionRepository;
        _access = access;
        _auditTrail = auditTrail;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        // Policy (Roles.ManageDefaults) zaten yalnızca Süper Admin'e açık; ikinci kontrol.
        if (!await _access.HasAllPermissionsAsync(cancellationToken))
            return Result.Fail("Rol yetkilerini yalnızca Süper Admin düzenleyebilir.", ErrorCodes.Users.OutOfScope);

        var role = await _permissionRepository.GetRoleByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
            return Result.Fail("Rol bulunamadı.", ErrorCodes.Permissions.RoleNotFound);

        if (!GetRolePermissionsQueryHandler.HasEditableDefaults(role))
            return Result.Fail("Bu rolün varsayılan yetkileri düzenlenemez.", ErrorCodes.Permissions.RoleNotEditable);

        // Değişiklik aktif izinler üzerinden hesaplanır; pasif izinlerin satırları korunur.
        var currentIds = await _permissionRepository.GetRolePermissionIdsAsync(role.Id, cancellationToken);
        var currentActive = (await _permissionRepository.GetActivePermissionsByIdsAsync(currentIds, cancellationToken))
            .ToDictionary(p => p.Id);
        var inactiveKept = currentIds.Where(id => !currentActive.ContainsKey(id));

        var requested = await _permissionRepository.GetActivePermissionsByIdsAsync(request.PermissionIds, cancellationToken);
        if (requested.Count != request.PermissionIds.Distinct().Count())
            return Result.Fail("Geçersiz yetki seçimi.", ErrorCodes.Permissions.InvalidPermission);

        var requestedIds = requested.Select(p => p.Id).ToHashSet();
        var added = requested.Where(p => !currentActive.ContainsKey(p.Id)).ToList();
        var removed = currentActive.Values.Where(p => !requestedIds.Contains(p.Id)).ToList();

        var notAssignable = added.Where(p => !PermissionRules.IsAssignableTo(p, role)).ToList();
        if (notAssignable.Count > 0)
            return Result.Fail(
                $"Bu yetkiler {role.Name} rolüne eklenemez: {string.Join(", ", notAssignable.Select(PermissionRules.Describe))}",
                ErrorCodes.Permissions.NotAssignableToRole);

        if (added.Count == 0 && removed.Count == 0)
            return Result.Ok();

        await _permissionRepository.SyncRolePermissionsAsync(
            role.Id, requestedIds.Concat(inactiveKept).ToList(), _access.ActingUserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync();

        PermissionRules.Record(_auditTrail, $"{role.Name} rolünün varsayılanlarında", $"{role.Name} rolü", added, removed);
        _logger.LogInformation("Role {Role} default permissions updated by {ActingUserId}: +{Added} -{Removed}",
            role.Code, _access.ActingUserId, added.Count, removed.Count);

        return Result.Ok();
    }
}
