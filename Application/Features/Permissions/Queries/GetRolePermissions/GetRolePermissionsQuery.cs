using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Permissions.Dtos;
using MediatR;

namespace DataAnalysis.Application.Features.Permissions.Queries.GetRolePermissions;

public class GetRolePermissionsQuery : IRequest<Result<GetRolePermissionsQueryResponse>>
{
    public int RoleId { get; set; }
}

public class GetRolePermissionsQueryResponse
{
    public RoleDto Role { get; set; } = new();
    public List<ModuleDto> Modules { get; set; } = new();
}
