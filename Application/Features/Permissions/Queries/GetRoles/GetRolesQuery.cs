using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Permissions.Dtos;
using DataAnalysis.Application.Features.Permissions.Queries.GetRolePermissions;
using MediatR;

namespace DataAnalysis.Application.Features.Permissions.Queries.GetRoles;

/// <summary>Roles tablosundaki roller, seviyeye göre sıralı.</summary>
public class GetRolesQuery : IRequest<Result<List<GetRolesItem>>>
{
}

public class GetRolesItem : RoleDto
{
    /// <summary>Varsayılan yetkileri "Rol Varsayılanları" ekranında düzenlenebilir mi.</summary>
    public bool HasEditableDefaults { get; set; }
}

public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, Result<List<GetRolesItem>>>
{
    private readonly IPermissionRepository _permissionRepository;

    public GetRolesQueryHandler(IPermissionRepository permissionRepository)
    {
        _permissionRepository = permissionRepository;
    }

    public async Task<Result<List<GetRolesItem>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var roles = await _permissionRepository.GetRolesAsync(cancellationToken);

        return Result<List<GetRolesItem>>.Ok(roles
            .OrderBy(r => r.Level)
            .Select(r => new GetRolesItem
            {
                Id = r.Id,
                Code = r.Code,
                Name = r.Name,
                Level = r.Level,
                HasAllPermissions = r.HasAllPermissions,
                IsDefault = r.IsDefault,
                Description = r.Description,
                HasEditableDefaults = GetRolePermissionsQueryHandler.HasEditableDefaults(r),
            })
            .ToList());
    }
}
