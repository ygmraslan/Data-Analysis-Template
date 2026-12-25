using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Domain.Entities.Logging;

public class AuthLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public AuthEvent Event { get; set; }
    public AuthResult Result { get; set; }
    public bool Success { get; set; }

    /// <summary>Ekranda okunan cümle, ör. "Şifre yanlış (1. deneme)".</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Girişin adımları (JSON); şifre ve doğrulama kodu aynı satırda toplanır.</summary>
    public string? Steps { get; set; }

    /// <summary>Şifre adımını doğrulama kodu adımına bağlar (MfaSessionToken.Id).</summary>
    public int? MfaSessionId { get; set; }

    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string Browser { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
