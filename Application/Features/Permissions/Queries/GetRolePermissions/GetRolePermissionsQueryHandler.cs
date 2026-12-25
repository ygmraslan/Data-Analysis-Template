using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Permissions.Dtos;
using DataAnalysis.Domain.Entities.Identity;
using MediatR;

namespace DataAnalysis.Application.Features.Permissions.Queries.GetRolePermissions;

public class GetRolePermissionsQueryHandler : IRequestHandler<GetRolePermissionsQuery, Result<GetRolePermissionsQueryResponse>>
{
    private readonly IPermissionRepository _permissionRepository;

    public GetRolePermissionsQueryHandler(IPermissionRepository permissionRepository)
    {
        _permissionRepository = permissionRepository;
    }

    public async Task<Result<GetRolePermissionsQueryResponse>> Handle(
        GetRolePermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var role = await _permissionRepository.GetRoleByIdAsync(request.RoleId, cancellationToken);

        if (role is null)
            return Result<GetRolePermissionsQueryResponse>.Fail("Rol bulunamadı.", ErrorCodes.Permissions.RoleNotFound);

        if (!HasEditableDefaults(role))
            return Result<GetRolePermissionsQueryResponse>.Fail(
                "Bu rolün varsayılan yetkileri düzenlenemez.", ErrorCodes.Permissions.RoleNotEditable);

        var modules = await _permissionRepository.GetModulesWithPermissionsAsync(cancellationToken);
        var roleIds = (await _permissionRepository.GetRolePermissionIdsAsync(role.Id, cancellationToken)).ToHashSet();

        return Result<GetRolePermissionsQueryResponse>.Ok(new GetRolePermissionsQueryResponse
        {
            Role = RoleDto.From(role),
            Modules = PermissionRules.ToModuleDtos(modules, p =>
            {
                var dto = PermissionRules.ToDto(p);
                dto.IsAssigned = roleIds.Contains(p.Id);
                // Seviyesi rolün üstünde kalan izinler role eklenemez (varsa kaldırılabilir).
                dto.CanChange = PermissionRules.IsAssignableTo(p, role) || dto.IsAssigned;
                return dto;
            }),
        });
    }

    /// <summary>
    /// Varsayılanları düzenlenebilen roller: her yetkiye sahip olmayan ve yeni
    /// kullanıcıların başladığı varsayılan rol olmayanlar (bugün yalnızca Admin).
    /// </summary>
    internal static bool HasEditableDefaults(Role role) => !role.HasAllPermissions && !role.IsDefault;
}
