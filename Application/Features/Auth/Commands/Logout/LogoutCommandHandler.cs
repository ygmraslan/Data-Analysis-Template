using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Auth.Abstractions;
using DataAnalysis.Application.Features.AuthLogs.Abstractions;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Application.Features.Auth.Commands.Logout;

public class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly IAuthRepository _authRepository;
    private readonly IAuthLogWriter _authLog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly ILogger<LogoutCommandHandler> _logger;

    public LogoutCommandHandler(
        IAuthRepository authRepository,
        IAuthLogWriter authLog,
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        ILogger<LogoutCommandHandler> logger)
    {
        _authRepository = authRepository;
        _authLog = authLog;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<Result> Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            return Result.Ok("Logged out successfully.");

        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var refreshToken = await _authRepository.FindValidRefreshTokenAsync(tokenHash, cancellationToken);

        if (refreshToken == null)
        {
            _logger.LogInformation("Logout: Token not found or already revoked.");
            return Result.Ok("Logged out successfully.");
        }

        try
        {
            await _authRepository.RevokeRefreshTokenAsync(refreshToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync();
            _logger.LogInformation("User {UserId} logged out successfully.", refreshToken.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred during logout for UserId: {UserId}", refreshToken.UserId);
            throw;
        }

        await _authLog.WriteAsync(new AuthLogEntry(AuthEvent.Logout, AuthResult.Success, "Çıkış yaptı", refreshToken.UserId));

        return Result.Ok("Logged out successfully.");
    }
}
