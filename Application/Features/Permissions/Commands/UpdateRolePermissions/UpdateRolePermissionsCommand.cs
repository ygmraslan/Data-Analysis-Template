using DataAnalysis.Application.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Permissions.Commands.UpdateRolePermissions;

/// <summary>Rolün varsayılan izinlerini verilen listeyle eşitler (bugün yalnızca Admin).</summary>
public class UpdateRolePermissionsCommand : IRequest<Result>
{
    public int RoleId { get; set; }
    public List<int> PermissionIds { get; set; } = new();
}
