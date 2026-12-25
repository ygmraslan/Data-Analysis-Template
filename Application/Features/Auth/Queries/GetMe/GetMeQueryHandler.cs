using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Auth.Abstractions;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Application.Features.Permissions.Dtos;
using DataAnalysis.Application.Features.Users.Abstractions;
using MediatR;

namespace DataAnalysis.Application.Features.Auth.Queries.GetMe;

public class GetMeQueryHandler : IRequestHandler<GetMeQuery, Result<GetMeResponse>>
{
    private readonly IAuthRepository _authRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPermissionRepository _permissionRepository;

    public GetMeQueryHandler(
        IAuthRepository authRepository,
        IUserRepository userRepository,
        IPermissionRepository permissionRepository)
    {
        _authRepository = authRepository;
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
    }

    public async Task<Result<GetMeResponse>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var user = await _authRepository.FindByIdAsync(request.UserId, cancellationToken);

        if (user == null)
            return Result<GetMeResponse>.Fail("User not found.");

        var role = await _userRepository.GetActiveUserRoleAsync(user.Id, cancellationToken);

        var permissions = (await _permissionRepository.GetEffectivePermissionsAsync(request.UserId, cancellationToken))
            .Select(p => p.Name)
            .Distinct()
            .ToList();

        return Result<GetMeResponse>.Ok(new GetMeResponse
        {
            UserId = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = role is null ? new RoleDto() : RoleDto.From(role),
            Permissions = permissions
        });
    }
}
