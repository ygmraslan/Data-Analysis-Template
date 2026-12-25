using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.AuthLogs.Abstractions;
using DataAnalysis.Domain.Entities.Logging;

namespace DataAnalysis.Application.Features.AuthLogs;

/// <summary>Denetim Kayıtları › Giriş Hareketleri.</summary>
public interface IAuthLogReader
{
    Task<Result<LogPage<AuthLogRow, AuthLogCards>>> GetPageAsync(AuthLogFilter filter, CancellationToken ct = default);
    Task<(IReadOnlyList<AuthLogRow> Rows, int TotalCount)> GetExportAsync(AuthLogFilter filter, CancellationToken ct = default);
}

public enum AuthLogCard
{
    All = 0,
    /// <summary>Giriş ve çıkış.</summary>
    Session = 1,
    Failed = 2,
    Lockout = 3,
    Password = 4,
}

public sealed class AuthLogFilter : LogFilter
{
    public AuthLogCard Card { get; set; }
    public AuthResult? Result { get; set; }
}

public sealed record AuthLogCards(
    int All, int People, int Sessions, int SessionPeople, int Failed, int FailedIps, int Lockouts, int LockoutPeople, int Passwords);

public sealed class AuthLogRow
{
    public required int Id { get; init; }
    public required DateTime CreatedDate { get; init; }

    /// <summary>Boşsa e-posta kayıtlı bir kullanıcıya ait değildir.</summary>
    public string? FullName { get; init; }
    public string? RoleName { get; init; }
    public required string Email { get; init; }
    public required AuthEvent Event { get; init; }
    public required AuthResult Result { get; init; }
    public required string Sentence { get; init; }
    public IReadOnlyList<AuthLogStep>? Steps { get; set; }
    public required string IpAddress { get; init; }
    public required string Browser { get; init; }
    public string? System { get; set; }
}
