using DataAnalysis.Application.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Permissions.Commands.SetUserRole;

/// <summary>
/// Kullanıcının rolünü değiştirir (yalnızca her yetkiye sahip rol, <c>Roles.Assign</c>).
/// Kişisel izin atamaları korunur; rol yeniden düşürülürse yine geçerli olur.
/// </summary>
public class SetUserRoleCommand : IRequest<Result>
{
    public int UserId { get; set; }

    /// <summary>Roles tablosundaki rolün Id'si.</summary>
    public int RoleId { get; set; }
}
