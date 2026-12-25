using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Domain.Entities.Logging;

namespace DataAnalysis.Application.Features.AuditLogs;

/// <summary>Denetim Kayıtları › İşlem Kayıtları.</summary>
public interface IAuditLogReader
{
    Task<Result<AuditLogPage>> GetPageAsync(AuditLogFilter filter, CancellationToken ct = default);
    Task<(IReadOnlyList<AuditLogRow> Rows, int TotalCount)> GetExportAsync(AuditLogFilter filter, CancellationToken ct = default);
}

/// <summary>Ekrandaki kartlar.</summary>
public enum AuditLogCard
{
    All = 0,
    Admin = 1,
    Download = 2,
    View = 3,
    /// <summary>Yetkisiz denemeler ve hatalar; bunlar diğer kartlarda sayılmaz.</summary>
    Problem = 4,
}

public sealed class AuditLogFilter : LogFilter
{
    public AuditLogCard Card { get; set; }
    public AuditResult? Result { get; set; }
    public string? Module { get; set; }
}

public sealed class AuditLogPage
{
    public required LogPage<AuditLogRow, AuditLogCards> Page { get; init; }

    /// <summary>Ekran süzgecinin seçenekleri: seçili tarihlerde kaydı olan ekranlar.</summary>
    public required IReadOnlyList<string> Modules { get; init; }
}

public sealed record AuditLogCards(
    int All, int People, int Admin, int Downloads, int DownloadPeople, int Views, int ViewModules, int Forbidden, int Errors);

public sealed class AuditLogRow
{
    public required int Id { get; init; }
    public required DateTime CreatedDate { get; init; }
    public required string FullName { get; init; }
    public required string RoleName { get; init; }
    public required string Email { get; init; }
    public required AuditCategory Category { get; init; }
    public required AuditResult Result { get; init; }
    public required string Module { get; init; }
    public required string Sentence { get; init; }
    public string? Target { get; init; }
    public AuditDetails? Details { get; set; }
    public required string IpAddress { get; init; }
    public required string Browser { get; init; }
    public string? System { get; set; }
    public required int StatusCode { get; init; }
    public required int ViewCount { get; init; }
    public DateTime? LastSeenDate { get; init; }
}
