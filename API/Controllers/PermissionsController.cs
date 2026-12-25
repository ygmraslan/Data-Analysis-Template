using DataAnalysis.Application.Features.Permissions.Commands.AssignPermissions;
using DataAnalysis.Application.Features.Permissions.Commands.SetUserRole;
using DataAnalysis.Application.Features.Permissions.Commands.UpdateRolePermissions;
using DataAnalysis.Application.Features.Permissions.Queries.GetPermissions;
using DataAnalysis.Application.Features.Permissions.Queries.GetRolePermissions;
using DataAnalysis.Application.Features.Permissions.Queries.GetRoles;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DataAnalysis.API.Controllers;

[Authorize]
[Route("api/permissions")]
public class PermissionsController : BaseController
{
    private readonly IMediator _mediator;

    public PermissionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{userId:int}")]
    [Authorize(Policy = "Permissions.View")]
    public async Task<IActionResult> GetPermissions(int userId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetPermissionsQuery { UserId = userId }, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("assign")]
    [Authorize(Policy = "Permissions.Assign")]
    public async Task<IActionResult> AssignPermissions(AssignPermissionsCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Kullanıcının rolünü değiştirir. Roles.Assign yalnızca Süper Admin'e açıktır.</summary>
    [HttpPost("role")]
    [Authorize(Policy = "Roles.Assign")]
    public async Task<IActionResult> SetUserRole(SetUserRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Roles tablosundaki roller (ekranlarda rol adı, seviye ve açıklama için).</summary>
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRolesQuery(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>Rolün varsayılan izinleri (varsayılanı düzenlenebilen roller, bugün Admin).</summary>
    [HttpGet("roles/{roleId:int}")]
    [Authorize(Policy = "Roles.ManageDefaults")]
    public async Task<IActionResult> GetRolePermissions(int roleId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRolePermissionsQuery { RoleId = roleId }, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("roles/{roleId:int}")]
    [Authorize(Policy = "Roles.ManageDefaults")]
    public async Task<IActionResult> UpdateRolePermissions(
        int roleId,
        [FromBody] UpdateRolePermissionsCommand command,
        CancellationToken cancellationToken)
    {
        command.RoleId = roleId;
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
