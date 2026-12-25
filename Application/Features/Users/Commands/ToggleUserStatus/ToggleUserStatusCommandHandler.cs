using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Users;
using DataAnalysis.Application.Features.Users.Abstractions;
using DataAnalysis.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging; 

namespace DataAnalysis.Application.Features.Users.Commands.ToggleUserStatus;

public class ToggleUserStatusCommandHandler : IRequestHandler<ToggleUserStatusCommand, Result<bool>>
{
    private readonly IUserRepository _userRepository;
    private readonly UserManagementAccess _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly ILogger<ToggleUserStatusCommandHandler> _logger;

    public ToggleUserStatusCommandHandler(
        IUserRepository userRepository,
        UserManagementAccess access,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        ILogger<ToggleUserStatusCommandHandler> logger)
    {
        _userRepository = userRepository;
        _access = access;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _logger = logger;
    }

    public async Task<Result<bool>> Handle(
        ToggleUserStatusCommand request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Toggling activation status for User {UserId}", request.Id);

        var user = await _userRepository.FindByIdAsync(request.Id, cancellationToken);

        if (user == null || !await _access.CanManageAsync(user, allowSelf: false, cancellationToken))
        {
            _logger.LogWarning("Status toggle failed: User {UserId} not found.", request.Id);
            return Result<bool>.Fail("User not found.", ErrorCodes.Users.UserNotFound);
        }

        if (user.IsActive)
        {
            // Kendi hesabını pasife alma ve son aktif Süper Admin'i pasife alma kapalı:
            // ikisi de panelin yönetilemez kalmasına yol açabilir.
            if (user.Id == _access.ActingUserId)
                return Result<bool>.Fail("Kendi hesabınızı pasife alamazsınız.", ErrorCodes.Users.CannotDeactivateSelf);

            if (user.Role.HasAllPermissions
                && await _userRepository.CountActiveAllPermissionUsersAsync(user.Id, cancellationToken) == 0)
                return Result<bool>.Fail($"Sistemdeki son aktif {user.Role.Name} pasife alınamaz.", ErrorCodes.Users.LastSuperAdmin);
        }

        try
        {
            user.IsActive = !user.IsActive;

            await _unitOfWork.SaveChangesAsync(); 

            var name = $"{user.FirstName} {user.LastName}";
            _audit.Describe($"{name} {(user.IsActive ? "aktif edildi" : "pasife alındı")}", name);
            _audit.Change("Durum", user.IsActive ? "Pasif" : "Aktif", user.IsActive ? "Aktif" : "Pasif");

            var statusMessage = user.IsActive ? "User activated successfully." : "User deactivated successfully.";
            _logger.LogInformation("User {UserId} status successfully updated to {IsActive}.", user.Id, user.IsActive);

            return Result<bool>.Ok(user.IsActive, statusMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while toggling status for User {UserId}.", request.Id);
            throw;
        }
    }
}
