using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.AuthLogs.Abstractions;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Infrastructure.Logging;

public sealed class AuthLogWriter : IAuthLogWriter
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ICurrentUserService _request;
    private readonly ILogger<AuthLogWriter> _logger;

    public AuthLogWriter(IServiceScopeFactory scopes, ICurrentUserService request, ILogger<AuthLogWriter> logger)
    {
        _scopes = scopes;
        _request = request;
        _logger = logger;
    }

    public async Task WriteAsync(AuthLogEntry entry)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            context.AuthLogs.Add(await NewLogAsync(context, entry));
            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Giriş hareketi yazılamadı. UserId={UserId}, Event={Event}", entry.UserId, entry.Event);
        }
    }

    public async Task UpdateAttemptAsync(int mfaSessionId, string step, AuthLogOutcome? outcome = null)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var log = await context.AuthLogs.FirstOrDefaultAsync(x => x.MfaSessionId == mfaSessionId);
            if (log is null)
            {
                // Şifre adımının kaydı yazılamamışsa sonuç yine de kaybolmaz.
                var session = await context.MfaSessionTokens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == mfaSessionId);
                if (session is null) return;
                log = await NewLogAsync(context, new AuthLogEntry(
                    AuthEvent.Failed, AuthResult.Incomplete, "Şifre doğru, doğrulama kodu girilmedi", session.UserId, MfaSessionId: mfaSessionId));
                context.AuthLogs.Add(log);
            }

            var steps = LogJson.Read<List<AuthLogStep>>(log.Steps) ?? [];
            steps.Add(new AuthLogStep(DateTime.UtcNow, step));
            log.Steps = LogJson.Write(steps);

            if (outcome is not null)
            {
                log.Event = outcome.Event;
                log.Result = outcome.Result;
                log.Success = outcome.Result == AuthResult.Success;
                log.Reason = outcome.Sentence;
            }

            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Giriş hareketi güncellenemedi. MfaSessionId={MfaSessionId}", mfaSessionId);
        }
    }

    private async Task<AuthLog> NewLogAsync(AppDbContext context, AuthLogEntry entry)
    {
        var now = DateTime.UtcNow;
        var email = entry.Email;
        if (string.IsNullOrEmpty(email) && entry.UserId is { } userId)
            email = await context.Users.IgnoreQueryFilters()
                .Where(x => x.Id == userId).Select(x => x.Email).FirstOrDefaultAsync();

        return new AuthLog
        {
            UserId = entry.UserId,
            Email = (email ?? string.Empty).Trim(),
            Event = entry.Event,
            Result = entry.Result,
            Success = entry.Result == AuthResult.Success,
            Reason = entry.Sentence,
            Steps = entry.Step is null ? null : LogJson.Write(new[] { new AuthLogStep(now, entry.Step) }),
            MfaSessionId = entry.MfaSessionId,
            IpAddress = _request.IpAddress,
            UserAgent = _request.UserAgent,
            Browser = BrowserParser.Parse(_request.UserAgent),
            CreatedDate = now,
        };
    }
}
