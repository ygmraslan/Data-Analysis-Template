using DataAnalysis.Domain.Entities.Logging;

namespace DataAnalysis.Application.Features.AuthLogs.Abstractions;

/// <summary>
/// Giriş hareketlerini yazar. Kendi bağlantısını kullanır ve hata fırlatmaz:
/// kayıt yazılamazsa giriş ya da şifre işlemi etkilenmez.
/// </summary>
public interface IAuthLogWriter
{
    Task WriteAsync(AuthLogEntry entry);

    /// <summary>Doğrulama kodu adımını, şifre adımının açtığı satıra ekler.</summary>
    Task UpdateAttemptAsync(int mfaSessionId, string step, AuthLogOutcome? outcome = null);
}

public sealed record AuthLogEntry(
    AuthEvent Event,
    AuthResult Result,
    string Sentence,
    int? UserId = null,
    string? Email = null,
    int? MfaSessionId = null,
    string? Step = null);

public sealed record AuthLogOutcome(AuthEvent Event, AuthResult Result, string Sentence);

/// <summary>AuthLog.Steps sütunundaki JSON'un bir satırı.</summary>
public sealed record AuthLogStep(DateTime At, string Text);
