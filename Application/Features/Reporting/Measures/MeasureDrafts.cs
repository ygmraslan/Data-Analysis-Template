using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Common;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Application.Features.Reporting.Queries.RunReport;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.Measures;

/// <summary>
/// Editörden gelen taslak. Formül ölçü adlarıyla yazılır:
/// <c>BÖL([Ödenen hasar] + [Muallak hasar]; [Kazanılmış prim])</c>; sunucu adları
/// Id'ye çevirip <c>{ölçü:N}</c> biçiminde saklar, böylece ad değişikliği formülü bozmaz.
/// Temel ölçüde formül yoktur; yalnız ad, açıklama, biçim ve renk eşiği değişir
/// (kaynak kolon değişikliği katalog işidir, Faz 3).
/// </summary>
public sealed record MeasureDraftInput
{
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? Formula { get; init; }

    /// <summary>Percent, Number ya da Currency.</summary>
    public string? Format { get; init; }
    public int Decimals { get; init; }

    /// <summary>Bu değerin üstü kırmızı (ör. Hasar/Prim için 1 = %100); boşsa renk kuralı yok.</summary>
    public decimal? DangerAbove { get; init; }

    public string? ChangeNote { get; init; }
}

/// <summary>Editörün canlı formül denetimi; geçersiz formül hata değil, sonuçtur.</summary>
public sealed record FormulaCheckResult
{
    public bool Valid { get; init; }

    /// <summary>Konumlu Türkçe hata (ör. "Formül hatası (12. karakter): 'Hasar' adında bir ölçü yok.").</summary>
    public string? Error { get; init; }

    /// <summary>Formülün düzenlenmiş hâli (adlar kayıttaki yazımıyla).</summary>
    public string? DisplayFormula { get; init; }

    /// <summary>Formülün başvurduğu ölçülerin adları.</summary>
    public IReadOnlyList<string> References { get; init; } = Array.Empty<string>();

    /// <summary>Formülün Türkçe anlatımı, parçaları, birimi ve uyarıları.</summary>
    public FormulaExplanation? Explanation { get; init; }

    /// <summary>Formüldeki ölçüler ve onların neden oluştuğu (temel ölçülere kadar).</summary>
    public IReadOnlyList<FormulaIngredient> Ingredients { get; init; } = Array.Empty<FormulaIngredient>();

    /// <summary>Sonuçta kaynak verideki hangi toplamlardan hesaplandığı (temel ölçü adları).</summary>
    public IReadOnlyList<string> BaseMeasures { get; init; } = Array.Empty<string>();
}

/// <summary>"Bu ölçü neyden oluşuyor" ağacının bir düğümü.</summary>
public sealed record FormulaIngredient
{
    public int MeasureId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;

    /// <summary>Temel ya da Hesaplanan.</summary>
    public string Kind { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Format { get; init; } = string.Empty;

    /// <summary>Temel ölçüde kaynak kolon (ör. "Ödenen hasar sütununun toplamı").</summary>
    public string? Source { get; init; }

    /// <summary>Hesaplanan ölçüde formülün anlatımı ve simgeli yazımı.</summary>
    public string? Sentence { get; init; }
    public string? Plain { get; init; }

    public IReadOnlyList<FormulaIngredient> Children { get; init; } = Array.Empty<FormulaIngredient>();
}

public sealed record MeasureDraftSaved
{
    public int MeasureId { get; init; }
    public string Code { get; init; } = string.Empty;
    public int VersionNo { get; init; }
    public string? DisplayFormula { get; init; }
}

/// <summary>Taslağın, seçili filtrelerle yayındakine göre vereceği rakamlar.</summary>
public sealed record MeasurePreviewRequest
{
    /// <summary>Boşsa yeni ölçü.</summary>
    public int? MeasureId { get; init; }
    public MeasureDraftInput Draft { get; init; } = new();
    public IReadOnlyList<ReportFilterValue> Filters { get; init; } = Array.Empty<ReportFilterValue>();
}

public sealed record MeasurePreviewColumn
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Format { get; init; } = string.Empty;
    public int Decimals { get; init; }

    /// <summary>Düzenlenen ölçü; diğerleri ona başvurdukları için değişenlerdir.</summary>
    public bool IsEdited { get; init; }

    /// <summary>Yeni ölçünün yayında karşılığı yoktur.</summary>
    public bool IsNew { get; init; }
}

public sealed record MeasurePreviewRow
{
    /// <summary>Poliçe yılı; Toplam satırında null.</summary>
    public string? Key { get; init; }
    public bool IsTotal { get; init; }
    public IReadOnlyDictionary<string, decimal?> Current { get; init; } = new Dictionary<string, decimal?>();
    public IReadOnlyDictionary<string, decimal?> Draft { get; init; } = new Dictionary<string, decimal?>();
}

public sealed record MeasurePreview
{
    public DateTime? DataDate { get; init; }
    public IReadOnlyList<MeasurePreviewColumn> Measures { get; init; } = Array.Empty<MeasurePreviewColumn>();

    /// <summary>
    /// Formülde doğrudan geçen ölçüler; değerleri satırlarda (Draft) yer alır. Sihirbaz
    /// bunlarla örnek hesabı kurar: "(60 M + 20 M) ÷ 100 M = %80".
    /// </summary>
    public IReadOnlyList<MeasurePreviewColumn> Inputs { get; init; } = Array.Empty<MeasurePreviewColumn>();

    public IReadOnlyList<MeasurePreviewRow> Rows { get; init; } = Array.Empty<MeasurePreviewRow>();
}

/// <summary>
/// Simülasyon: yayındaki bir hesaplanan ölçünün formülü değiştirilmiş gibi, raporun
/// filtre ve satır alanlarıyla mevcut ve yeni değerler yan yana. Hiçbir şey kaydedilmez.
/// </summary>
public sealed record MeasureSimulationRequest
{
    /// <summary>Kıyaslanan ölçünün kodu (yayında, hesaplanan).</summary>
    public string? MeasureCode { get; init; }

    /// <summary>Yeni formül, ölçü adlarıyla: <c>BÖL([Ödenen hasar] + [Muallak hasar] * 0,8; [Kazanılmış prim])</c>.</summary>
    public string? Formula { get; init; }

    public IReadOnlyList<ReportFilterValue> Filters { get; init; } = Array.Empty<ReportFilterValue>();

    /// <summary>Satır alanları, raporla aynı (en fazla üç).</summary>
    public IReadOnlyList<string> GroupBy { get; init; } = Array.Empty<string>();
}

public sealed record MeasureSimulationNode
{
    public string? Key { get; init; }
    public decimal? Current { get; init; }
    public decimal? Simulated { get; init; }

    /// <summary>Alt satırlar; son seviyede null.</summary>
    public IReadOnlyList<MeasureSimulationNode>? Children { get; init; }
}

public sealed record MeasureSimulation
{
    public DateTime? DataDate { get; init; }
    public MeasurePreviewColumn Measure { get; init; } = new();

    /// <summary>Yayındaki formül ve simüle edilen formül (adlar kayıttaki yazımıyla).</summary>
    public string CurrentFormula { get; init; } = string.Empty;
    public string Formula { get; init; } = string.Empty;

    /// <summary>
    /// İki formülün anlatımı ve kalıbı: pencere yayındaki formülün kalıbıyla formül
    /// kurucuyu doldurur, yeni formülün cümlesini altında gösterir (rapor kullanıcısının
    /// ayrı formül denetimi yetkisi olmadığı için buradan gelir).
    /// </summary>
    public FormulaExplanation? CurrentExplanation { get; init; }
    public FormulaExplanation? Explanation { get; init; }

    /// <summary>
    /// Ekrandaki matris için rapor görünümü: bütün ölçüler bugünkü hâliyle, simüle
    /// edilen ölçünün yanında "(yeni)" ve "Fark" sütunlarıyla (kodları <see cref="NewCode"/>,
    /// <see cref="DiffCode"/>). Rapordaki matrisle aynı bileşenle gösterilir.
    /// </summary>
    public ReportView? Matrix { get; init; }
    public string NewCode { get; init; } = string.Empty;
    public string DiffCode { get; init; } = string.Empty;

    public IReadOnlyList<ReportFieldInfo> GroupFields { get; init; } = Array.Empty<ReportFieldInfo>();
    public IReadOnlyList<MeasureSimulationNode> Rows { get; init; } = Array.Empty<MeasureSimulationNode>();
    public MeasureSimulationNode? Total { get; init; }

    /// <summary>Bu ölçüye başvurduğu için onunla birlikte değişecek diğer ölçüler.</summary>
    public IReadOnlyList<string> AlsoAffected { get; init; } = Array.Empty<string>();
}

/// <summary>Simülasyon tablosunun Excel'i: sonuç, filtre adları için tanım ve uygulanan filtreler.</summary>
public sealed record MeasureSimulationExcelInput
{
    public required MeasureSimulation Simulation { get; init; }
    public required ReportDefinitionInfo Definition { get; init; }
    public IReadOnlyList<ReportFilterValue> Filters { get; init; } = Array.Empty<ReportFilterValue>();
}

/// <summary>Yayın: değişiklik notu zorunludur; yeni ölçü istenirse rapora sütun olarak eklenir.</summary>
public sealed record PublishMeasureInput
{
    public string? ChangeNote { get; init; }

    /// <summary>Raporda değilse sona, görünür sütun olarak ekle.</summary>
    public bool AddToReport { get; init; }
}

/// <summary>Geri alma: eski bir yayın sürümünün kopyası yeni numarayla yayınlanır.</summary>
public sealed record RevertMeasureInput
{
    public int VersionNo { get; init; }
    public string? ChangeNote { get; init; }
}

public sealed record MeasurePublished
{
    public int MeasureId { get; init; }
    public string Code { get; init; } = string.Empty;
    public int VersionNo { get; init; }
    public string Name { get; init; } = string.Empty;
}

/// <summary>Raporun sütunu: sıra listedeki sıradır.</summary>
public sealed record ReportColumnInput
{
    public int MeasureId { get; init; }
    public bool IsVisibleByDefault { get; init; }
}

public interface IMeasureDraftService
{
    /// <summary>Taslağı yayınlar; rapor hemen yeni formülle hesaplanır.</summary>
    Task<Result<MeasurePublished>> PublishAsync(string reportCode, int measureId, PublishMeasureInput input, CancellationToken cancellationToken = default);

    /// <summary>Eski bir yayın sürümüne döner (kopyası yeni sürüm olarak yayınlanır; geçmiş silinmez).</summary>
    Task<Result<MeasurePublished>> RevertAsync(string reportCode, int measureId, RevertMeasureInput input, CancellationToken cancellationToken = default);

    /// <summary>Raporun sütunlarını, sırasını ve varsayılan görünürlüğünü bütün olarak yazar.</summary>
    Task<Result> SetReportColumnsAsync(string reportCode, IReadOnlyList<ReportColumnInput> columns, CancellationToken cancellationToken = default);

    Task<Result<FormulaCheckResult>> CheckFormulaAsync(string reportCode, int? measureId, string formula, CancellationToken cancellationToken = default);

    /// <summary>Yeni hesaplanan ölçü: ölçü kaydı ve 1. sürüm taslak olarak.</summary>
    Task<Result<MeasureDraftSaved>> CreateAsync(string reportCode, MeasureDraftInput input, CancellationToken cancellationToken = default);

    /// <summary>Ölçünün taslağını yazar; taslak varsa onu günceller, yoksa yeni sürüm açar.</summary>
    Task<Result<MeasureDraftSaved>> SaveDraftAsync(string reportCode, int measureId, MeasureDraftInput input, CancellationToken cancellationToken = default);

    /// <summary>Yayınlanmamış taslağı atar; hiç yayınlanmamış yeni ölçü tümüyle silinir.</summary>
    Task<Result> DiscardDraftAsync(string reportCode, int measureId, CancellationToken cancellationToken = default);

    Task<Result<MeasurePreview>> PreviewAsync(string reportCode, MeasurePreviewRequest request, CancellationToken cancellationToken = default);

    /// <summary>Formül simülasyonu: raporun kırılımında mevcut ve yeni değerler; kaydetmez.</summary>
    Task<Result<MeasureSimulation>> SimulateAsync(string reportCode, MeasureSimulationRequest request, CancellationToken cancellationToken = default);
}

public sealed record CheckFormulaQuery(string ReportCode, int? MeasureId, string Formula) : IRequest<Result<FormulaCheckResult>>;
public sealed record CreateMeasureCommand(string ReportCode, MeasureDraftInput Input) : IRequest<Result<MeasureDraftSaved>>;
public sealed record SaveMeasureDraftCommand(string ReportCode, int MeasureId, MeasureDraftInput Input) : IRequest<Result<MeasureDraftSaved>>;
public sealed record DiscardMeasureDraftCommand(string ReportCode, int MeasureId) : IRequest<Result>;
public sealed record PreviewMeasureQuery(string ReportCode, MeasurePreviewRequest Request) : IRequest<Result<MeasurePreview>>;
public sealed record SimulateMeasureQuery(string ReportCode, MeasureSimulationRequest Request) : IRequest<Result<MeasureSimulation>>;
public sealed record PublishMeasureCommand(string ReportCode, int MeasureId, PublishMeasureInput Input) : IRequest<Result<MeasurePublished>>;
public sealed record RevertMeasureCommand(string ReportCode, int MeasureId, RevertMeasureInput Input) : IRequest<Result<MeasurePublished>>;
public sealed record SetReportColumnsCommand(string ReportCode, IReadOnlyList<ReportColumnInput> Columns) : IRequest<Result>;

public sealed class MeasureDraftHandlers(IMeasureDraftService service) :
    IRequestHandler<CheckFormulaQuery, Result<FormulaCheckResult>>,
    IRequestHandler<CreateMeasureCommand, Result<MeasureDraftSaved>>,
    IRequestHandler<SaveMeasureDraftCommand, Result<MeasureDraftSaved>>,
    IRequestHandler<DiscardMeasureDraftCommand, Result>,
    IRequestHandler<PreviewMeasureQuery, Result<MeasurePreview>>,
    IRequestHandler<SimulateMeasureQuery, Result<MeasureSimulation>>,
    IRequestHandler<PublishMeasureCommand, Result<MeasurePublished>>,
    IRequestHandler<RevertMeasureCommand, Result<MeasurePublished>>,
    IRequestHandler<SetReportColumnsCommand, Result>
{
    public Task<Result<MeasurePublished>> Handle(PublishMeasureCommand c, CancellationToken ct) =>
        service.PublishAsync(c.ReportCode, c.MeasureId, c.Input, ct);

    public Task<Result<MeasurePublished>> Handle(RevertMeasureCommand c, CancellationToken ct) =>
        service.RevertAsync(c.ReportCode, c.MeasureId, c.Input, ct);

    public Task<Result> Handle(SetReportColumnsCommand c, CancellationToken ct) =>
        service.SetReportColumnsAsync(c.ReportCode, c.Columns, ct);

    public Task<Result<FormulaCheckResult>> Handle(CheckFormulaQuery q, CancellationToken ct) =>
        service.CheckFormulaAsync(q.ReportCode, q.MeasureId, q.Formula, ct);

    public Task<Result<MeasureDraftSaved>> Handle(CreateMeasureCommand c, CancellationToken ct) =>
        service.CreateAsync(c.ReportCode, c.Input, ct);

    public Task<Result<MeasureDraftSaved>> Handle(SaveMeasureDraftCommand c, CancellationToken ct) =>
        service.SaveDraftAsync(c.ReportCode, c.MeasureId, c.Input, ct);

    public Task<Result> Handle(DiscardMeasureDraftCommand c, CancellationToken ct) =>
        service.DiscardDraftAsync(c.ReportCode, c.MeasureId, ct);

    public Task<Result<MeasurePreview>> Handle(PreviewMeasureQuery q, CancellationToken ct) =>
        service.PreviewAsync(q.ReportCode, q.Request, ct);

    public Task<Result<MeasureSimulation>> Handle(SimulateMeasureQuery q, CancellationToken ct) =>
        service.SimulateAsync(q.ReportCode, q.Request, ct);
}
