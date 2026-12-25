using System.Text.Json;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.Measures;

/// <summary>
/// Ölçü editörünün listesi: raporun veri kaynağındaki bütün ölçüler, yayındaki
/// sürümleriyle. Yayında sürümü olmayan (yalnız taslağı olan yeni) ölçü de listelenir.
/// </summary>
public sealed record MeasureListItem
{
    public int MeasureId { get; init; }
    public string Code { get; init; } = string.Empty;

    /// <summary>Temel ya da Hesaplanan.</summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>Yayındaki sürümün adı; yayında sürüm yoksa son taslağınki.</summary>
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }

    /// <summary>Formül ölçü adlarıyla; temel ölçüde "TOPLA(kolon)".</summary>
    public string? DisplayExpression { get; init; }

    /// <summary>Hesaplanan ölçünün Türkçe anlatımı (temel ölçüde null).</summary>
    public FormulaExplanation? Explanation { get; init; }

    /// <summary>Temel ölçüde kaynak kolonun görünen adı.</summary>
    public string? SourceField { get; init; }
    public string Format { get; init; } = string.Empty;
    public int Decimals { get; init; }

    public int? PublishedVersionNo { get; init; }
    public DateTime? PublishedDate { get; init; }

    /// <summary>Yayındakinden yeni, henüz yayınlanmamış taslak.</summary>
    public int? DraftVersionNo { get; init; }

    public int VersionCount { get; init; }

    /// <summary>Raporda sütun mu; değilse yalnız formüllerde kullanılır ya da hiç kullanılmaz.</summary>
    public bool InReport { get; init; }
    public int? SortOrder { get; init; }
    public bool IsVisibleByDefault { get; init; }

    /// <summary>Yayındaki formülünde bu ölçüye başvuran ölçüler (adlarıyla).</summary>
    public IReadOnlyList<string> UsedBy { get; init; } = Array.Empty<string>();

    /// <summary>Rapor ekranı (kartlar, grafik) bu ölçüye bağlı: rapordan çıkarılamaz, gizlenebilir.</summary>
    public bool IsLocked { get; init; }
}

/// <summary>
/// Karlılık ekranının kartları, ayrıştırması ve grafiği bu ölçülere koduyla bağlıdır.
/// Formülleri ve adları değişebilir ama rapordan çıkarılamazlar.
/// </summary>
public static class ProfitabilityScreenMeasures
{
    public static readonly IReadOnlySet<string> Codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "LOSS_RATIO", "FREQUENCY", "SEVERITY", "RISK_PREMIUM", "AVG_EARNED_PREMIUM",
        "EARNED_PREMIUM", "PAID_LOSS", "OUTSTANDING_LOSS",
    };
}

/// <summary>Bir ölçünün bir sürümü, geçmiş ekranı için.</summary>
public sealed record MeasureVersionInfo
{
    public int VersionNo { get; init; }

    /// <summary>
    /// Current: yayındaki sürüm. Draft: yayındakinden yeni taslak. Previous: daha önce
    /// yayınlanmış, yerini yenisine bırakmış. Discarded: yayınlanmadan geçilmiş taslak.
    /// </summary>
    public string State { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Kind { get; init; } = string.Empty;
    public string? SourceField { get; init; }
    public string? Expression { get; init; }
    public string? DisplayExpression { get; init; }
    public FormulaExplanation? Explanation { get; init; }
    public string Format { get; init; } = string.Empty;
    public int Decimals { get; init; }
    public JsonElement? ColorRule { get; init; }
    public string? ChangeNote { get; init; }

    public DateTime CreatedDate { get; init; }
    public string? CreatedByName { get; init; }
    public DateTime? PublishedDate { get; init; }
    public string? PublishedByName { get; init; }
}

public sealed record MeasureHistory
{
    public int MeasureId { get; init; }
    public string Code { get; init; } = string.Empty;

    /// <summary>Yeniden eskiye.</summary>
    public IReadOnlyList<MeasureVersionInfo> Versions { get; init; } = Array.Empty<MeasureVersionInfo>();
}

public interface IMeasureAdminService
{
    Task<Result<IReadOnlyList<MeasureListItem>>> ListAsync(string reportCode, CancellationToken cancellationToken = default);
    Task<Result<MeasureHistory>> HistoryAsync(string reportCode, int measureId, CancellationToken cancellationToken = default);
}

public sealed record GetMeasuresQuery(string ReportCode) : IRequest<Result<IReadOnlyList<MeasureListItem>>>;
public sealed record GetMeasureHistoryQuery(string ReportCode, int MeasureId) : IRequest<Result<MeasureHistory>>;

public sealed class MeasureAdminHandlers(IMeasureAdminService service) :
    IRequestHandler<GetMeasuresQuery, Result<IReadOnlyList<MeasureListItem>>>,
    IRequestHandler<GetMeasureHistoryQuery, Result<MeasureHistory>>
{
    public Task<Result<IReadOnlyList<MeasureListItem>>> Handle(GetMeasuresQuery q, CancellationToken ct) =>
        service.ListAsync(q.ReportCode, ct);

    public Task<Result<MeasureHistory>> Handle(GetMeasureHistoryQuery q, CancellationToken ct) =>
        service.HistoryAsync(q.ReportCode, q.MeasureId, ct);
}
