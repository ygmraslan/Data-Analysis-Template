using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Permissions.Dtos;
using DataAnalysis.Application.Features.Users;
using DataAnalysis.Application.Features.Users.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Application.Features.Permissions.Queries.GetPermissions;

public class GetPermissionsQueryHandler : IRequestHandler<GetPermissionsQuery, Result<GetPermissionsQueryResponse>>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IUserRepository _userRepository;
    private readonly UserManagementAccess _access;
    private readonly ILogger<GetPermissionsQueryHandler> _logger;

    public GetPermissionsQueryHandler(
        IPermissionRepository permissionRepository,
        IUserRepository userRepository,
        UserManagementAccess access,
        ILogger<GetPermissionsQueryHandler> logger)
    {
        _permissionRepository = permissionRepository;
        _userRepository = userRepository;
        _access = access;
        _logger = logger;
    }

    public async Task<Result<GetPermissionsQueryResponse>> Handle(
        GetPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching permissions for UserId: {UserId}", request.UserId);

        var target = await _userRepository.FindByIdAsNoTrackingAsync(request.UserId, cancellationToken);

        if (target is null || !await _access.CanManageAsync(target, allowSelf: true, cancellationToken))
            return Result<GetPermissionsQueryResponse>.Fail("User not found.", ErrorCodes.Users.UserNotFound);

        var actorHasAll = await _access.HasAllPermissionsAsync(cancellationToken);
        var isSelf = target.Id == _access.ActingUserId;
        var targetRole = target.Role;

        var modules = await _permissionRepository.GetModulesWithPermissionsAsync(cancellationToken);
        var personalIds = (await _permissionRepository.GetUserPermissionIdsAsync(target.Id, cancellationToken)).ToHashSet();
        var roleIds = (await _permissionRepository.GetRolePermissionIdsAsync(targetRole.Id, cancellationToken)).ToHashSet();

        // Her yetkiye sahip olmayan kişi yalnızca kendinde olan izinleri verip alabilir.
        var actorIds = actorHasAll || _access.ActingUserId is not { } actorId
            ? new HashSet<int>()
            : (await _permissionRepository.GetEffectivePermissionsAsync(actorId, cancellationToken))
                .Select(p => p.Id).ToHashSet();

        var canEdit = !targetRole.HasAllPermissions && !isSelf;

        var response = new GetPermissionsQueryResponse
        {
            Role = RoleDto.From(targetRole),
            CanEdit = canEdit,
            CanChangeRole = actorHasAll && !isSelf,
            Modules = PermissionRules.ToModuleDtos(modules, p =>
            {
                var dto = PermissionRules.ToDto(p);
                var assignable = PermissionRules.IsAssignableTo(p, targetRole);
                dto.IsAssigned = personalIds.Contains(p.Id);
                dto.IsInherited = targetRole.HasAllPermissions || (roleIds.Contains(p.Id) && assignable);
                // Rol için uygun olmayan eski bir kişisel atama yalnızca kaldırılabilir.
                dto.CanChange = canEdit
                    && (assignable || dto.IsAssigned)
                    && (actorHasAll || actorIds.Contains(p.Id));
                return dto;
            }),
        };

        return Result<GetPermissionsQueryResponse>.Ok(response);
    }
}
