using DataAnalysis.Application.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Permissions.Commands.AssignPermissions;

/// <summary>
/// Kullanıcının kişisel izinlerini verilen listeyle eşitler. Rolden gelen
/// izinler buraya yazılmaz; liste yalnızca kişisel atamaları taşır.
/// </summary>
public class AssignPermissionsCommand : IRequest<Result>
{
    public int UserId { get; set; }
    public List<int> PermissionIds { get; set; } = new();
}
