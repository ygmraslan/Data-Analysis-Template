using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Common.Settings;
using DataAnalysis.Application.Features.Auth.Abstractions;
using DataAnalysis.Application.Features.AuthLogs.Abstractions;
using DataAnalysis.Domain.Entities.Identity;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
namespace DataAnalysis.Application.Features.Auth.Commands.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginCommandResponse>>
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    private readonly IAuthRepository _authRepository;
    private readonly IAuthLogWriter _authLog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordService _passwordService;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<LoginCommandHandler> _logger;

    public LoginCommandHandler(
        IAuthRepository authRepository,
        IAuthLogWriter authLog,
        IUnitOfWork unitOfWork,
        IPasswordService passwordService,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<LoginCommandHandler> logger)
    {
        _authRepository = authRepository;
        _authLog = authLog;
        _unitOfWork = unitOfWork;
        _passwordService = passwordService;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<Result<LoginCommandResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _authRepository.FindByEmailAsync(request.Email, cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("Login failed. User not found: {Email}", request.Email);
            await WriteAuthLogAsync(null, request, AuthEvent.Failed, AuthResult.Failed, "Kayıtlı olmayan ya da pasif bir hesapla denendi");
            return Result<LoginCommandResponse>.Fail("Invalid email or password.", ErrorCodes.Auth.InvalidCredentials);
        }

        if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.UtcNow)
        {
            _logger.LogWarning("Login failed. Account locked. UserId: {UserId}", user.Id);
            await WriteAuthLogAsync(user, request, AuthEvent.Failed, AuthResult.Failed,
                $"Hesap kilitliyken denendi (kilit {TimeZoneInfo.ConvertTimeFromUtc(user.LockoutEnd.Value, Istanbul):HH:mm} saatinde açılır)");
            return Result<LoginCommandResponse>.Fail(
                $"Account is locked. Please try again after {user.LockoutEnd.Value.ToLocalTime():HH:mm}.",
                ErrorCodes.Auth.AccountLocked);
        }

        if (!_passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;

            if (user.FailedLoginAttempts >= 3)
            {
                user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                user.FailedLoginAttempts = 0;
                _logger.LogWarning("Account locked due to too many failed attempts. UserId: {UserId}", user.Id);
                await WriteAuthLogAsync(user, request, AuthEvent.Lockout, AuthResult.Failed, "Şifre 3 kez yanlış girildi, hesap 15 dakika kilitlendi");
            }
            else
            {
                _logger.LogWarning("Login failed. Invalid password. UserId: {UserId}, Attempt: {Attempt}", user.Id, user.FailedLoginAttempts);
                await WriteAuthLogAsync(user, request, AuthEvent.Failed, AuthResult.Failed, $"Şifre yanlış ({user.FailedLoginAttempts}. deneme)");
            }

            await _unitOfWork.SaveChangesAsync();
            return Result<LoginCommandResponse>.Fail("Invalid email or password.", ErrorCodes.Auth.InvalidCredentials);
        }

        if (user.FailedLoginAttempts > 0 || user.LockoutEnd.HasValue)
            await _authRepository.ResetFailedLoginAttemptsAsync(user.Id, cancellationToken);

        if (user.IsPasswordChangeRequired)
        {
            await _authRepository.UpdateLastLoginDateAsync(user.Id, cancellationToken);
            _logger.LogInformation("Login successful. Password change required. UserId: {UserId}", user.Id);
            await WriteAuthLogAsync(user, request, AuthEvent.Failed, AuthResult.Incomplete, "Şifre doğru, yeni şifre belirlemesi istendi");

            var passwordChangeToken = _tokenService.GeneratePasswordChangeToken(user.Id);
            return Result<LoginCommandResponse>.Ok(new LoginCommandResponse
            {
                RequiresPasswordChange = true,
                PasswordChangeToken = passwordChangeToken
            });
        }

        var pendingMfa = await _authRepository.FindPendingMfaByUserIdAsync(user.Id, cancellationToken);

        if (pendingMfa == null)
            pendingMfa = await _authRepository.FindResetMfaByUserIdAsync(user.Id, cancellationToken);

        if (pendingMfa != null)
        {
            await _authRepository.UpdateLastLoginDateAsync(user.Id, cancellationToken);
            _logger.LogInformation("Login successful. MFA setup required. UserId: {UserId}", user.Id);

            var (mfaToken, sessionId) = await IssueMfaSessionTokenAsync(user.Id, request.IpAddress, cancellationToken);
            await WriteAuthLogAsync(user, request, AuthEvent.Failed, AuthResult.Incomplete,
                "Şifre doğru, doğrulama kodu kurulumu bitmedi", sessionId, "Şifre doğru, doğrulama kodu kurulumu istendi");
            return Result<LoginCommandResponse>.Ok(new LoginCommandResponse
            {
                RequiresMfaSetup = true,
                MfaToken = mfaToken
            });
        }

        var activeMfa = await _authRepository.FindActiveMfaByUserIdAsync(user.Id, cancellationToken);

        if (activeMfa != null)
        {
            await _authRepository.UpdateLastLoginDateAsync(user.Id, cancellationToken);
            _logger.LogInformation("Login successful. MFA required. UserId: {UserId}", user.Id);

            // Kod girilince aynı satır "Giriş yaptı" olur; girilmezse tamamlanmamış deneme olarak kalır.
            var (mfaToken, sessionId) = await IssueMfaSessionTokenAsync(user.Id, request.IpAddress, cancellationToken);
            await WriteAuthLogAsync(user, request, AuthEvent.Failed, AuthResult.Incomplete,
                "Şifre doğru, doğrulama kodu girilmedi", sessionId, "Şifre doğru, doğrulama kodu istendi");
            return Result<LoginCommandResponse>.Ok(new LoginCommandResponse
            {
                RequiresMfa = true,
                MfaToken = mfaToken
            });
        }

        var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Email);
        var refreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenHash = _tokenService.HashToken(refreshToken);

        try
        {
            await _unitOfWork.BeginTransactionAsync();

            await _authRepository.AddRefreshTokenAsync(new RefreshToken
            {
                UserId = user.Id,
                Token = refreshTokenHash,
                ExpiresDate = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpireDays),
                IpAddress = request.IpAddress
            }, cancellationToken);

            await _authRepository.UpdateLastLoginDateAsync(user.Id, cancellationToken);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login transaction failed. UserId: {UserId}", user.Id);
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        _logger.LogInformation("Login successful. UserId: {UserId}, IpAddress: {IpAddress}", user.Id, request.IpAddress);
        await WriteAuthLogAsync(user, request, AuthEvent.Login, AuthResult.Success, "Giriş yaptı");

        return Result<LoginCommandResponse>.Ok(new LoginCommandResponse
        {
            RequiresMfa = false,
            AccessToken = accessToken,
            RefreshToken = refreshToken
        });
    }

    private async Task<(string Token, int SessionId)> IssueMfaSessionTokenAsync(int userId, string ipAddress, CancellationToken ct)
    {
        var mfaToken = _tokenService.GenerateMfaToken();
        var mfaTokenHash = _tokenService.HashToken(mfaToken);

        var session = new MfaSessionToken
        {
            UserId = userId,
            Token = mfaTokenHash,
            ExpiresDate = DateTime.UtcNow.AddMinutes(_jwtSettings.MfaTokenExpireMinutes),
            IpAddress = ipAddress
        };
        await _authRepository.AddMfaSessionTokenAsync(session, ct);

        await _unitOfWork.SaveChangesAsync();

        return (mfaToken, session.Id);
    }

    private Task WriteAuthLogAsync(
        User? user, LoginCommand request, AuthEvent kind, AuthResult result, string sentence, int? mfaSessionId = null, string? step = null) =>
        _authLog.WriteAsync(new AuthLogEntry(kind, result, sentence, user?.Id, user?.Email ?? request.Email, mfaSessionId, step));
}
