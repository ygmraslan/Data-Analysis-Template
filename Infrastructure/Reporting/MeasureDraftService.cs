using System.Globalization;
using System.Text;
using System.Text.Json;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Reporting.Abstractions;
using DataAnalysis.Application.Features.Reporting.Common;
using DataAnalysis.Application.Features.Reporting.Measures;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Application.Features.Reporting.Queries.RunReport;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// Ölçü editörünün yazma tarafı: taslak, doğrulama ve önizleme.
/// <para>
/// Yayınlanmış sürümler hiç değişmez (rakamın hangi formülle hesaplandığı her zaman
/// cevaplanabilsin diye). Taslak ise henüz hiçbir rakam üretmemiş çalışma kopyasıdır:
/// ölçü başına en fazla bir tane olur, düzenlendikçe yerinde güncellenir ve
/// atılabilir. Yayınlama 3. adımdadır.
/// </para>
/// </summary>
public class MeasureDraftService : IMeasureDraftService
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 1000;
    public const int MaxNoteLength = 500;
    public const int MaxFormulaLength = 2000;
    public const int MaxDecimals = 6;

    private const string YearColumn = "YEAR";
    private const string NewMeasureCode = "__YENI__";
    private const int NewMeasureId = -1;

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly StringComparer TurkishIgnoreCase = StringComparer.Create(Turkish, ignoreCase: true);

    private readonly AppDbContext _context;
    private readonly IReportQueryService _reports;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditTrail _audit;

    public MeasureDraftService(AppDbContext context, IReportQueryService reports, ICurrentUserService currentUser, IAuditTrail audit)
    {
        _context = context;
        _reports = reports;
        _currentUser = currentUser;
        _audit = audit;
    }

    // ---------------------------------------------------------------- denetim

    public async Task<Result<FormulaCheckResult>> CheckFormulaAsync(
        string reportCode, int? measureId, string formula, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<FormulaCheckResult>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var (expression, error) = scope.ParseFormula(formula, measureId);
        if (expression is null)
            return Result<FormulaCheckResult>.Ok(new FormulaCheckResult { Valid = false, Error = error });

        var ingredients = expression.References.Select(id => scope.Ingredient(id, depth: 0)).ToList();
        return Result<FormulaCheckResult>.Ok(new FormulaCheckResult
        {
            Valid = true,
            DisplayFormula = expression.ToDisplay(scope.NameOf),
            References = expression.References.Select(scope.NameOf).ToList(),
            Explanation = expression.Explain(scope.Explained),
            Ingredients = ingredients,
            BaseMeasures = BaseNames(ingredients).Distinct().ToList(),
        });
    }

    private static IEnumerable<string> BaseNames(IEnumerable<FormulaIngredient> nodes) =>
        nodes.SelectMany(n => n.Kind == nameof(MeasureKind.Temel) ? [n.Name] : BaseNames(n.Children));

    // ----------------------------------------------------------------- yazma

    public async Task<Result<MeasureDraftSaved>> CreateAsync(
        string reportCode, MeasureDraftInput input, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasureDraftSaved>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var check = scope.Validate(input, measureId: null, MeasureKind.Hesaplanan);
        if (check.Error is not null)
            return Result<MeasureDraftSaved>.Fail(check.Error, check.Code);

        var measure = new Measure
        {
            DataSourceId = scope.DataSourceId,
            Code = UniqueCode(check.Name, scope.Measures.Select(m => m.Code)),
            IsActive = true,
        };
        var version = NewVersion(1, input, check);
        version.Kind = MeasureKind.Hesaplanan;
        measure.Versions.Add(version);

        _context.Measures.Add(measure);
        await _context.SaveChangesAsync(cancellationToken);

        _audit.Describe($"\"{version.Name}\" ölçüsü için taslak oluşturuldu", version.Name);
        _audit.Change("Formül", null, FormulaText(scope, version));
        return Result<MeasureDraftSaved>.Ok(Saved(measure, version, check, scope), "Taslak oluşturuldu.");
    }

    public async Task<Result<MeasureDraftSaved>> SaveDraftAsync(
        string reportCode, int measureId, MeasureDraftInput input, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasureDraftSaved>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var measure = scope.Measures.FirstOrDefault(m => m.Id == measureId);
        if (measure is null)
            return Result<MeasureDraftSaved>.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);

        var basis = scope.Published(measureId) ?? scope.Latest(measureId)!;
        var check = scope.Validate(input, measureId, basis.Kind);
        if (check.Error is not null)
            return Result<MeasureDraftSaved>.Fail(check.Error, check.Code);

        // Taslak varsa yerinde güncellenir; yoksa yayındakinin üstüne yeni sürüm açılır.
        var publishedNo = scope.Published(measureId)?.VersionNo ?? 0;
        var draft = await _context.MeasureVersions.FirstOrDefaultAsync(
            v => v.MeasureId == measureId && v.Status == MeasureVersionStatus.Draft && v.VersionNo > publishedNo,
            cancellationToken);

        if (draft is null)
        {
            draft = NewVersion(scope.Latest(measureId)!.VersionNo + 1, input, check);
            draft.MeasureId = measureId;
            _context.MeasureVersions.Add(draft);
        }
        else
        {
            Apply(draft, input, check);
        }

        // Temel ölçünün toplama tanımı yayındakinden aynen taşınır.
        draft.Kind = basis.Kind;
        draft.Aggregation = basis.Aggregation;
        draft.FieldId = basis.FieldId;
        draft.ConditionJson = basis.ConditionJson;
        if (basis.Kind == MeasureKind.Temel)
            draft.Expression = null;

        await _context.SaveChangesAsync(cancellationToken);
        _audit.Describe($"\"{draft.Name}\" ölçüsünün taslağı kaydedildi (yayında değil)", draft.Name);
        RecordChanges(scope, scope.Published(measureId), draft);
        return Result<MeasureDraftSaved>.Ok(Saved(measure, draft, check, scope), "Taslak kaydedildi.");
    }

    public async Task<Result> DiscardDraftAsync(string reportCode, int measureId, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var publishedNo = scope.Published(measureId)?.VersionNo ?? 0;
        var draft = await _context.MeasureVersions.FirstOrDefaultAsync(
            v => v.MeasureId == measureId && v.Status == MeasureVersionStatus.Draft && v.VersionNo > publishedNo,
            cancellationToken);
        if (draft is null)
            return Result.Fail("Bu ölçünün taslağı yok.", ErrorCodes.Reporting.DraftNotFound);

        _context.MeasureVersions.Remove(draft);

        // Hiç yayınlanmamış yeni ölçü: taslağı gidince ölçünün kendisi de anlamsız.
        if (publishedNo == 0 && scope.Versions[measureId].Count() == 1)
        {
            var measure = await _context.Measures.FirstAsync(m => m.Id == measureId, cancellationToken);
            _context.Measures.Remove(measure);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _audit.Describe($"\"{draft.Name}\" ölçüsünün taslağı atıldı", draft.Name);
        return Result.Ok("Taslak atıldı.");
    }

    // ---------------------------------------------------------- yayın, geri al

    private const int MinNoteLength = 5;

    public async Task<Result<MeasurePublished>> PublishAsync(
        string reportCode, int measureId, PublishMeasureInput input, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasurePublished>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);
        if (scope.Measures.All(m => m.Id != measureId))
            return Result<MeasurePublished>.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);

        if (Note(input.ChangeNote) is not { } note)
            return Result<MeasurePublished>.Fail(NoteRequired, ErrorCodes.Reporting.MeasureInvalid);

        var published = scope.Published(measureId);
        var publishedNo = published?.VersionNo ?? 0;
        var draft = await _context.MeasureVersions.FirstOrDefaultAsync(
            v => v.MeasureId == measureId && v.Status == MeasureVersionStatus.Draft && v.VersionNo > publishedNo,
            cancellationToken);
        if (draft is null)
            return Result<MeasurePublished>.Fail("Yayınlanacak taslak yok.", ErrorCodes.Reporting.DraftNotFound);

        // Taslak yazıldıktan sonra başka ölçüler değişmiş olabilir: yayın anında
        // (ad tekilliği, formül, döngü) yeniden denetlenir.
        var check = scope.Validate(InputOf(draft), measureId, draft.Kind);
        if (check.Error is not null)
            return Result<MeasurePublished>.Fail(check.Error, check.Code);

        if (published is not null && SameContent(published, draft))
            return Result<MeasurePublished>.Fail(
                "Taslak yayındaki sürümle aynı; yayınlanacak bir değişiklik yok.", ErrorCodes.Reporting.MeasureInvalid);

        draft.Status = MeasureVersionStatus.Published;
        draft.PublishedDate = DateTime.UtcNow;
        draft.PublishedBy = _currentUser.UserId;
        draft.ChangeNote = note;

        if (input.AddToReport)
            await AddToReportAsync(scope.ReportId, measureId, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        _audit.Describe($"\"{draft.Name}\" ölçüsünün yeni formülü yayımlandı (v{draft.VersionNo})", draft.Name);
        RecordChanges(scope, published, draft);
        return Result<MeasurePublished>.Ok(Published(scope, draft), $"\"{draft.Name}\" v{draft.VersionNo} yayınlandı.");
    }

    public async Task<Result<MeasurePublished>> RevertAsync(
        string reportCode, int measureId, RevertMeasureInput input, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasurePublished>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);
        if (scope.Measures.All(m => m.Id != measureId))
            return Result<MeasurePublished>.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);

        if (Note(input.ChangeNote) is not { } note)
            return Result<MeasurePublished>.Fail(NoteRequired, ErrorCodes.Reporting.MeasureInvalid);

        var published = scope.Published(measureId);
        var target = scope.Versions[measureId].FirstOrDefault(v => v.VersionNo == input.VersionNo);
        if (target is null || target.Status != MeasureVersionStatus.Published)
            return Result<MeasurePublished>.Fail(
                "Yalnız daha önce yayınlanmış bir sürüme dönülebilir.", ErrorCodes.Reporting.MeasureInvalid);
        if (target.VersionNo == published?.VersionNo)
            return Result<MeasurePublished>.Fail("Bu sürüm zaten yayında.", ErrorCodes.Reporting.MeasureInvalid);

        // Bekleyen taslak sessizce geçersiz kalmasın: önce yayınlanmalı ya da atılmalı.
        var latest = scope.Latest(measureId)!;
        if (latest.Status == MeasureVersionStatus.Draft && latest.VersionNo > (published?.VersionNo ?? 0))
            return Result<MeasurePublished>.Fail(
                $"Bu ölçünün yayınlanmamış bir taslağı (v{latest.VersionNo}) var; geri almadan önce taslağı yayınlayın ya da atın.",
                ErrorCodes.Reporting.MeasureInvalid);

        var check = scope.Validate(InputOf(target), measureId, target.Kind);
        if (check.Error is not null)
            return Result<MeasurePublished>.Fail(
                $"v{target.VersionNo} bugünkü ölçülerle geçerli değil: {check.Error}", check.Code);

        var now = DateTime.UtcNow;
        var copy = new MeasureVersion
        {
            MeasureId = measureId,
            VersionNo = latest.VersionNo + 1,
            Name = target.Name,
            Description = target.Description,
            Kind = target.Kind,
            Aggregation = target.Aggregation,
            FieldId = target.FieldId,
            ConditionJson = target.ConditionJson,
            Expression = target.Expression,
            Format = target.Format,
            Decimals = target.Decimals,
            ColorRuleJson = target.ColorRuleJson,
            Status = MeasureVersionStatus.Published,
            ChangeNote = Truncate($"v{target.VersionNo} sürümüne geri alındı: {note}", MaxNoteLength),
            CreatedDate = now,
            CreatedBy = _currentUser.UserId,
            PublishedDate = now,
            PublishedBy = _currentUser.UserId,
        };
        _context.MeasureVersions.Add(copy);
        await _context.SaveChangesAsync(cancellationToken);

        _audit.Describe($"\"{copy.Name}\" ölçüsü v{target.VersionNo} sürümüne geri alındı", copy.Name);
        RecordChanges(scope, published, copy);
        return Result<MeasurePublished>.Ok(Published(scope, copy), $"\"{copy.Name}\" v{target.VersionNo} sürümüne geri alındı (yeni sürüm v{copy.VersionNo}).");
    }

    public async Task<Result> SetReportColumnsAsync(
        string reportCode, IReadOnlyList<ReportColumnInput> columns, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        if (columns.Count == 0 || columns.All(c => !c.IsVisibleByDefault))
            return Result.Fail("Raporda en az bir görünür sütun olmalı.", ErrorCodes.Reporting.MeasureInvalid);
        if (columns.Select(c => c.MeasureId).Distinct().Count() != columns.Count)
            return Result.Fail("Bir ölçü raporda bir kez yer alabilir.", ErrorCodes.Reporting.MeasureInvalid);

        foreach (var c in columns)
        {
            if (scope.Measures.All(m => m.Id != c.MeasureId))
                return Result.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);
            if (scope.Published(c.MeasureId) is null)
                return Result.Fail($"\"{scope.NameOf(c.MeasureId)}\" henüz yayınlanmadı; rapora eklenemez.", ErrorCodes.Reporting.MeasureInvalid);
        }

        var existing = await _context.ReportMeasures
            .Where(rm => rm.ReportDefinitionId == scope.ReportId)
            .ToListAsync(cancellationToken);

        string VisibleColumns(IEnumerable<(int Id, bool Visible)> items) =>
            string.Join(", ", items.Where(c => c.Visible).Select(c => scope.NameOf(c.Id)));
        var before = VisibleColumns(existing.OrderBy(rm => rm.SortOrder).Select(rm => (rm.MeasureId, rm.IsVisibleByDefault)));

        var keep = columns.Select(c => c.MeasureId).ToHashSet();
        var removed = existing.Where(rm => !keep.Contains(rm.MeasureId)).ToList();
        var locked = removed.Select(rm => scope.CodeOf(rm.MeasureId)).Where(ProfitabilityScreenMeasures.Codes.Contains).ToList();
        if (locked.Count > 0)
            return Result.Fail(
                $"{string.Join(", ", locked.Select(code => $"\"{scope.NameOf(scope.Measures.First(m => m.Code == code).Id)}\""))} " +
                "rapor ekranının kartlarında ve grafiğinde kullanılıyor; rapordan çıkarılamaz, yalnız gizlenebilir.",
                ErrorCodes.Reporting.MeasureInvalid);

        _context.ReportMeasures.RemoveRange(removed);

        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            var row = existing.FirstOrDefault(rm => rm.MeasureId == column.MeasureId);
            if (row is null)
            {
                row = new ReportMeasure { ReportDefinitionId = scope.ReportId, MeasureId = column.MeasureId };
                _context.ReportMeasures.Add(row);
            }
            row.SortOrder = i + 1;
            row.IsVisibleByDefault = column.IsVisibleByDefault;
        }

        await _context.SaveChangesAsync(cancellationToken);
        _audit.Describe("Karlılık Raporu sütunları değiştirildi", "Rapor sütunları");
        _audit.Change("Görünen sütunlar", before, VisibleColumns(columns.Select(c => (c.MeasureId, c.IsVisibleByDefault))));
        return Result.Ok("Rapor sütunları kaydedildi.");
    }

    private async Task AddToReportAsync(int reportId, int measureId, CancellationToken cancellationToken)
    {
        var rows = await _context.ReportMeasures.Where(rm => rm.ReportDefinitionId == reportId).ToListAsync(cancellationToken);
        if (rows.Any(rm => rm.MeasureId == measureId)) return;
        _context.ReportMeasures.Add(new ReportMeasure
        {
            ReportDefinitionId = reportId,
            MeasureId = measureId,
            SortOrder = (rows.Count == 0 ? 0 : rows.Max(rm => rm.SortOrder)) + 1,
            IsVisibleByDefault = true,
        });
    }

    /// <summary>Denetim kaydı: yayındaki sürümden bu sürüme ne değişti.</summary>
    private void RecordChanges(Scope scope, MeasureVersion? before, MeasureVersion after)
    {
        _audit.Change("Ad", before?.Name, after.Name);
        _audit.Change("Formül", FormulaText(scope, before), FormulaText(scope, after));
        _audit.Change("Açıklama", before?.Description, after.Description);
        _audit.Change("Biçim", before?.Format.ToString(), after.Format.ToString());
        _audit.Change("Ondalık", before?.Decimals.ToString(), after.Decimals.ToString());
        _audit.Change("Renk sınırı", DangerAboveOf(before?.ColorRuleJson)?.ToString(Turkish), DangerAboveOf(after.ColorRuleJson)?.ToString(Turkish));
        _audit.Change("Sürüm", before?.VersionNo.ToString(), after.VersionNo.ToString());
        _audit.Change("Not", null, after.ChangeNote);
    }

    private static string? FormulaText(Scope scope, MeasureVersion? v) =>
        string.IsNullOrWhiteSpace(v?.Expression) ? null : MeasureExpression.Parse(v.Expression).ToDisplay(scope.NameOf);

    private const string NoteRequired =
        "Değişiklik notu zorunlu: neyi neden değiştirdiğinizi kısaca yazın (en az 5 karakter).";

    private static string? Note(string? note)
    {
        var trimmed = note?.Trim();
        return trimmed is { Length: >= MinNoteLength } ? Truncate(trimmed, MaxNoteLength) : null;
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];

    /// <summary>Sürümün içeriği, doğrulama için editör girdisi biçiminde.</summary>
    private static MeasureDraftInput InputOf(MeasureVersion v) => new()
    {
        Name = v.Name,
        Description = v.Description,
        Formula = v.Kind == MeasureKind.Hesaplanan ? v.Expression : null,
        Format = v.Format.ToString(),
        Decimals = v.Decimals,
        DangerAbove = DangerAboveOf(v.ColorRuleJson),
    };

    private static decimal? DangerAboveOf(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("dangerAbove", out var p) && p.TryGetDecimal(out var d) ? d : null;
    }

    /// <summary>Formül, ad, biçim ve renk aynıysa sürüm aynıdır (formül saklanan biçimde karşılaştırılır).</summary>
    private static bool SameContent(MeasureVersion a, MeasureVersion b)
    {
        static string? Canon(string? e) => string.IsNullOrWhiteSpace(e) ? null : MeasureExpression.Parse(e).ToStorage();
        return a.Name == b.Name
            && (a.Description ?? "") == (b.Description ?? "")
            && Canon(a.Expression) == Canon(b.Expression)
            && a.Format == b.Format
            && a.Decimals == b.Decimals
            && DangerAboveOf(a.ColorRuleJson) == DangerAboveOf(b.ColorRuleJson);
    }

    private static MeasurePublished Published(Scope scope, MeasureVersion v) => new()
    {
        MeasureId = v.MeasureId,
        Code = scope.CodeOf(v.MeasureId),
        VersionNo = v.VersionNo,
        Name = v.Name,
    };

    // -------------------------------------------------------------- önizleme

    public async Task<Result<MeasurePreview>> PreviewAsync(
        string reportCode, MeasurePreviewRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasurePreview>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var measureId = request.MeasureId;
        if (measureId is { } id && scope.Measures.All(m => m.Id != id))
            return Result<MeasurePreview>.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);

        var kind = measureId is { } existing
            ? (scope.Published(existing) ?? scope.Latest(existing)!).Kind
            : MeasureKind.Hesaplanan;
        var check = scope.Validate(request.Draft, measureId, kind);
        if (check.Error is not null)
            return Result<MeasurePreview>.Fail(check.Error, check.Code);

        // Rakamlar ekrandaki raporla aynı yoldan gelir (çoğunlukla önbellekten);
        // taslak yalnız toplamlardan sonra, hesaplamada devreye girer.
        var run = await _reports.RunAsync(new ReportQueryRequest
        {
            ReportCode = reportCode,
            Filters = request.Filters,
            GroupBy = [YearColumn],
        }, cancellationToken);
        if (!run.Success)
            return Result<MeasurePreview>.Fail(run.Message, run.Code);

        var outcome = run.Value!;
        if (outcome.Result is null)
            return Result<MeasurePreview>.Fail(
                "Kaynak veri şu an yükleniyor; önizleme birkaç dakika sonra yapılabilir.", ErrorCodes.Reporting.MeasureInvalid);

        var current = outcome.Measures.ToList();
        var byId = current.ToDictionary(m => m.MeasureId);
        var editedId = measureId ?? NewMeasureId;
        var editedCode = measureId is { } mid ? scope.Measures.First(m => m.Id == mid).Code : NewMeasureCode;

        var edited = new ReportMeasureInfo
        {
            MeasureId = editedId,
            Code = editedCode,
            Name = check.Name,
            Kind = kind.ToString(),
            Expression = kind == MeasureKind.Hesaplanan ? check.Expression!.ToStorage() : null,
            Format = check.Format.ToString(),
            Decimals = request.Draft.Decimals,
        };

        // Formül rapor sorgusunda olmayan bir ölçüye başvuruyorsa: hesaplanansa
        // yayındaki formülüyle eklenir, temel ölçüyse toplamı sorguda yoktur.
        var draftList = current.Where(m => m.MeasureId != editedId).ToList();
        var missing = new Queue<int>(check.Expression?.References ?? Enumerable.Empty<int>());
        while (missing.TryDequeue(out var refId))
        {
            if (refId == editedId || draftList.Any(m => m.MeasureId == refId)) continue;
            var published = scope.Published(refId)!;
            if (published.Kind == MeasureKind.Temel)
                return Result<MeasurePreview>.Fail(
                    $"Önizleme yapılamıyor: \"{published.Name}\" rapor sorgusunda yok. Ölçü yayınlanıp rapora eklendikten sonra görünür.",
                    ErrorCodes.Reporting.MeasureInvalid);
            var expression = MeasureExpression.Parse(published.Expression!);
            draftList.Add(new ReportMeasureInfo
            {
                MeasureId = refId, Code = scope.CodeOf(refId), Name = published.Name, Kind = published.Kind.ToString(),
                Expression = published.Expression, Format = published.Format.ToString(), Decimals = published.Decimals,
            });
            foreach (var r in expression.References) missing.Enqueue(r);
        }
        draftList.Add(edited);

        // Değişen sütunlar: düzenlenen ölçü ve ona (dolaylı) başvuran hesaplanan ölçüler.
        var affected = Dependents(draftList, editedId);
        var columns = draftList
            .Where(m => affected.Contains(m.MeasureId))
            .OrderBy(m => m.MeasureId == editedId ? 0 : 1)
            .ThenBy(m => byId.TryGetValue(m.MeasureId, out var c) ? c.SortOrder : int.MaxValue)
            .Select(m => new MeasurePreviewColumn
            {
                Code = m.Code, Name = m.Name, Format = m.Format, Decimals = m.Decimals,
                IsEdited = m.MeasureId == editedId,
                IsNew = !byId.ContainsKey(m.MeasureId),
            })
            .ToList();

        // Formülde doğrudan geçen ölçüler: örnek hesabın girdileri. Düzenlenen ölçüye
        // başvuramadıkları için (döngü denetimi) değerleri taslakta da aynıdır.
        var inputs = (check.Expression?.References ?? Enumerable.Empty<int>())
            .Select(refId => draftList.First(m => m.MeasureId == refId))
            .Select(m => new MeasurePreviewColumn { Code = m.Code, Name = m.Name, Format = m.Format, Decimals = m.Decimals })
            .ToList();

        var currentView = RunReportHandler.BuildView(outcome);
        var draftView = RunReportHandler.BuildView(outcome with { Measures = draftList });
        var codes = columns.Select(c => c.Code).Concat(inputs.Select(i => i.Code)).Distinct().ToList();

        Dictionary<string, decimal?> Pick(ReportViewNode? node) =>
            codes.ToDictionary(c => c, c => node?.Values.GetValueOrDefault(c));

        var rows = draftView.Rows.Select((row, i) => new MeasurePreviewRow
        {
            Key = row.Key,
            Current = Pick(currentView.Rows.ElementAtOrDefault(i)),
            Draft = Pick(row),
        }).ToList();
        rows.Add(new MeasurePreviewRow { IsTotal = true, Current = Pick(currentView.Total), Draft = Pick(draftView.Total) });

        return Result<MeasurePreview>.Ok(new MeasurePreview
        {
            DataDate = outcome.DataDate, Measures = columns, Inputs = inputs, Rows = rows,
        });
    }

    // ------------------------------------------------------------ simülasyon

    public async Task<Result<MeasureSimulation>> SimulateAsync(
        string reportCode, MeasureSimulationRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await LoadAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasureSimulation>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var measure = scope.Measures.FirstOrDefault(m => m.Code == request.MeasureCode);
        var published = measure is null ? null : scope.Published(measure.Id);
        if (measure is null || published is null)
            return Result<MeasureSimulation>.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);
        if (published.Kind != MeasureKind.Hesaplanan || string.IsNullOrWhiteSpace(published.Expression))
            return Result<MeasureSimulation>.Fail(
                "Yalnız formülü olan (hesaplanan) ölçüler simüle edilebilir.", ErrorCodes.Reporting.MeasureInvalid);

        var (expression, error) = scope.ParseFormula(request.Formula ?? string.Empty, measure.Id);
        if (expression is null)
            return Result<MeasureSimulation>.Fail(error!, ErrorCodes.Reporting.MeasureInvalid);
        var currentExpression = MeasureExpression.Parse(published.Expression);

        // Rakamlar ekrandaki raporla aynı yoldan (aynı filtre ve kırılımla, çoğunlukla
        // önbellekten) gelir; formül yalnız toplamlardan sonra, hesaplamada değişir.
        var run = await _reports.RunAsync(new ReportQueryRequest
        {
            ReportCode = reportCode,
            Filters = request.Filters,
            GroupBy = request.GroupBy,
        }, cancellationToken);
        if (!run.Success)
            return Result<MeasureSimulation>.Fail(run.Message, run.Code);

        var outcome = run.Value!;
        if (outcome.Result is null)
            return Result<MeasureSimulation>.Fail(
                "Kaynak veri şu an yükleniyor; simülasyon birkaç dakika sonra yapılabilir.", ErrorCodes.Reporting.MeasureInvalid);

        var original = outcome.Measures.FirstOrDefault(m => m.MeasureId == measure.Id) ?? new ReportMeasureInfo
        {
            MeasureId = measure.Id, Code = measure.Code, Name = published.Name, Kind = published.Kind.ToString(),
            Format = published.Format.ToString(), Decimals = published.Decimals,
        };

        // Ölçü, verilen formülle; formülün başvurduğu ama rapor sorgusunda olmayan
        // hesaplanan ölçüler yayındaki formülleriyle eklenir.
        (List<ReportMeasureInfo>? List, string? Error) With(MeasureExpression formula)
        {
            var list = outcome.Measures.Where(m => m.MeasureId != measure.Id).ToList();
            var missing = AddReferenced(scope, list, formula.References, measure.Id);
            if (missing is not null) return (null, missing);
            list.Add(original with { Expression = formula.ToStorage() });
            return (list, null);
        }

        var current = With(currentExpression);
        var simulated = With(expression);
        if ((current.Error ?? simulated.Error) is { } refError)
            return Result<MeasureSimulation>.Fail(refError, ErrorCodes.Reporting.MeasureInvalid);

        var currentView = RunReportHandler.BuildView(outcome with { Measures = current.List! });
        var simulatedView = RunReportHandler.BuildView(outcome with { Measures = simulated.List! });
        var code = measure.Code;

        // İki görünüm aynı sonuçtan kurulduğu için ağaçlar aynı biçimdedir.
        MeasureSimulationNode Node(ReportViewNode cur, ReportViewNode sim) => new()
        {
            Key = cur.Key,
            Current = cur.Values.GetValueOrDefault(code),
            Simulated = sim.Values.GetValueOrDefault(code),
            Children = cur.Children?.Zip(sim.Children!, Node).ToList(),
        };

        var affected = Dependents(simulated.List!, measure.Id);
        affected.Remove(measure.Id);

        // Matris: bugünkü görünüme ölçünün yeni değeri ve farkı sütun olarak eklenir.
        var newCode = $"{code}__YENI";
        var diffCode = $"{code}__FARK";
        // Oranlarda fark puan olarak (0,0176 → 1,76) sayı biçiminde yazılır.
        var inPoints = original.Format == nameof(MeasureFormat.Percent);
        ReportViewNode Merge(ReportViewNode cur, ReportViewNode sim)
        {
            var before = cur.Values.GetValueOrDefault(code);
            var after = sim.Values.GetValueOrDefault(code);
            var values = new Dictionary<string, decimal?>(cur.Values)
            {
                [newCode] = after,
                [diffCode] = before is null || after is null ? null : (after - before) * (inPoints ? 100 : 1),
            };
            return cur with { Values = values, Children = cur.Children?.Zip(sim.Children!, Merge).ToList() };
        }

        var matrixMeasures = new List<ReportMeasureInfo>();
        var order = 0;
        foreach (var m in currentView.Measures.OrderBy(m => m.SortOrder))
        {
            if (m.MeasureId != measure.Id)
            {
                matrixMeasures.Add(m with { SortOrder = order += 10 });
                continue;
            }
            matrixMeasures.Add(m with { Name = $"{m.Name} (bugün)", InReport = true, SortOrder = order += 10 });
            matrixMeasures.Add(m with
            {
                Code = newCode, Name = $"{m.Name} (yeni)", InReport = true, IsVisibleByDefault = false,
                DisplayExpression = expression.ToDisplay(scope.NameOf), SortOrder = order += 1,
            });
            matrixMeasures.Add(m with
            {
                Code = diffCode, Name = inPoints ? "Fark (puan)" : "Fark",
                Format = inPoints ? nameof(MeasureFormat.Number) : m.Format, Decimals = inPoints ? 2 : m.Decimals,
                InReport = true, IsVisibleByDefault = false, ColorRule = null,
                DisplayExpression = $"{m.Name} (yeni) − {m.Name} (bugün)", SortOrder = order += 1,
            });
        }
        var matrix = currentView with
        {
            Measures = matrixMeasures,
            Rows = currentView.Rows.Zip(simulatedView.Rows, Merge).ToList(),
            Total = currentView.Total is { } ct && simulatedView.Total is { } st ? Merge(ct, st) : null,
        };

        return Result<MeasureSimulation>.Ok(new MeasureSimulation
        {
            DataDate = outcome.DataDate,
            Measure = new MeasurePreviewColumn
            {
                Code = code, Name = published.Name, Format = published.Format.ToString(),
                Decimals = published.Decimals, IsEdited = true,
            },
            CurrentFormula = currentExpression.ToDisplay(scope.NameOf),
            Formula = expression.ToDisplay(scope.NameOf),
            CurrentExplanation = currentExpression.Explain(scope.Explained),
            Explanation = expression.Explain(scope.Explained),
            Matrix = matrix,
            NewCode = newCode,
            DiffCode = diffCode,
            GroupFields = currentView.GroupFields,
            Rows = currentView.Rows.Zip(simulatedView.Rows, Node).ToList(),
            Total = currentView.Total is { } t && simulatedView.Total is { } s ? Node(t, s) : null,
            AlsoAffected = simulated.List!
                .Where(m => affected.Contains(m.MeasureId) && m.InReport)
                .OrderBy(m => m.SortOrder)
                .Select(m => m.Name)
                .ToList(),
        });
    }

    /// <summary>
    /// Formülün başvurduğu ama listede olmayan ölçüleri ekler: hesaplanansa yayındaki
    /// formülüyle (onun başvurularıyla birlikte); temel ölçünün toplamı rapor
    /// sorgusunda yoksa hesaplanamaz, hata metni döner.
    /// </summary>
    private static string? AddReferenced(Scope scope, List<ReportMeasureInfo> list, IEnumerable<int> references, int skipId)
    {
        var missing = new Queue<int>(references);
        while (missing.TryDequeue(out var refId))
        {
            if (refId == skipId || list.Any(m => m.MeasureId == refId)) continue;
            var published = scope.Published(refId)!;
            if (published.Kind == MeasureKind.Temel)
                return $"\"{published.Name}\" rapor sorgusunda yok; bu formül şimdilik hesaplanamıyor.";
            var expression = MeasureExpression.Parse(published.Expression!);
            list.Add(new ReportMeasureInfo
            {
                MeasureId = refId, Code = scope.CodeOf(refId), Name = published.Name, Kind = published.Kind.ToString(),
                Expression = published.Expression, Format = published.Format.ToString(), Decimals = published.Decimals,
            });
            foreach (var r in expression.References) missing.Enqueue(r);
        }
        return null;
    }

    /// <summary>Ölçünün kendisi ve formülünde ona dolaylı başvuran bütün ölçüler.</summary>
    private static HashSet<int> Dependents(IReadOnlyList<ReportMeasureInfo> measures, int root)
    {
        var refs = measures
            .Where(m => m.Expression is not null)
            .ToDictionary(m => m.MeasureId, m => MeasureExpression.Parse(m.Expression!).References);

        var result = new HashSet<int> { root };
        bool grew;
        do
        {
            grew = false;
            foreach (var (id, r) in refs)
                if (!result.Contains(id) && r.Overlaps(result))
                    grew = result.Add(id) | grew;
        } while (grew);
        return result;
    }

    // ------------------------------------------------------------ yardımcılar

    private MeasureVersion NewVersion(int versionNo, MeasureDraftInput input, DraftCheck check)
    {
        var version = new MeasureVersion
        {
            VersionNo = versionNo,
            Status = MeasureVersionStatus.Draft,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = _currentUser.UserId,
        };
        Apply(version, input, check);
        return version;
    }

    private static void Apply(MeasureVersion version, MeasureDraftInput input, DraftCheck check)
    {
        version.Name = check.Name;
        version.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        version.Expression = check.Expression?.ToStorage();
        version.Format = check.Format;
        version.Decimals = input.Decimals;
        version.ColorRuleJson = input.DangerAbove is { } limit
            ? JsonSerializer.Serialize(new { dangerAbove = limit })
            : null;
        version.ChangeNote = string.IsNullOrWhiteSpace(input.ChangeNote) ? null : input.ChangeNote.Trim();
    }

    private static MeasureDraftSaved Saved(Measure measure, MeasureVersion version, DraftCheck check, Scope scope) => new()
    {
        MeasureId = measure.Id,
        Code = measure.Code,
        VersionNo = version.VersionNo,
        DisplayFormula = check.Expression?.ToDisplay(scope.NameOf),
    };

    /// <summary>Addan teknik kod: büyük harf ASCII, boşluk/işaret yerine '_'; çakışırsa _2, _3…</summary>
    private static string UniqueCode(string name, IEnumerable<string> existing)
    {
        var sb = new StringBuilder();
        foreach (var ch in name.ToUpper(Turkish))
        {
            var c = ch switch { 'Ç' => 'C', 'Ğ' => 'G', 'İ' => 'I', 'I' => 'I', 'Ö' => 'O', 'Ş' => 'S', 'Ü' => 'U', _ => ch };
            if (char.IsAsciiLetterOrDigit(c)) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
        }
        var code = sb.ToString().Trim('_');
        if (code.Length == 0 || char.IsDigit(code[0])) code = "OLCU_" + code;
        code = code[..Math.Min(code.Length, 40)].TrimEnd('_');

        var taken = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var candidate = code;
        for (var i = 2; taken.Contains(candidate); i++) candidate = $"{code}_{i}";
        return candidate;
    }

    // ------------------------------------------------------------------ kapsam

    private sealed record DraftCheck(string Name, MeasureFormat Format, MeasureExpression? Expression, string? Error, string? Code)
    {
        public static DraftCheck Fail(string error, string code) => new(string.Empty, default, null, error, code);
    }

    /// <summary>Raporun veri kaynağındaki etkin ölçüler ve sürümleri; doğrulama burada.</summary>
    private sealed class Scope
    {
        public required int ReportId { get; init; }
        public required int DataSourceId { get; init; }
        public required List<Measure> Measures { get; init; }
        public required ILookup<int, MeasureVersion> Versions { get; init; }

        public MeasureVersion? Published(int id) =>
            Versions[id].Where(v => v.Status == MeasureVersionStatus.Published).MaxBy(v => v.VersionNo);

        public MeasureVersion? Latest(int id) => Versions[id].MaxBy(v => v.VersionNo);

        public required Dictionary<int, ReportField> Fields { get; init; }

        public string CodeOf(int id) => Measures.First(m => m.Id == id).Code;

        public ExplainedMeasure Explained(int id) =>
            new(NameOf(id), CodeOf(id), (Published(id) ?? Latest(id))?.Format ?? MeasureFormat.Number);

        private const int MaxIngredientDepth = 6;

        /// <summary>Yayındaki sürümüyle ölçü ve (hesaplanansa) formülündeki ölçüler, temel ölçülere kadar.</summary>
        public FormulaIngredient Ingredient(int id, int depth)
        {
            var v = (Published(id) ?? Latest(id))!;
            var node = new FormulaIngredient
            {
                MeasureId = id,
                Code = CodeOf(id),
                Name = v.Name,
                Kind = v.Kind.ToString(),
                Description = v.Description,
                Format = v.Format.ToString(),
            };

            if (v.Kind == MeasureKind.Temel)
                return node with
                {
                    Source = v.FieldId is { } f && Fields.TryGetValue(f, out var field)
                        ? $"Kaynak veride \"{field.DisplayName}\" sütununun toplamı"
                        : "Kaynak verideki bir sütunun toplamı",
                };

            if (string.IsNullOrWhiteSpace(v.Expression))
                return node;
            var expression = MeasureExpression.Parse(v.Expression);
            var explanation = expression.Explain(Explained);
            return node with
            {
                Sentence = explanation.Sentence,
                Plain = explanation.Plain,
                Children = depth >= MaxIngredientDepth
                    ? []
                    : expression.References.Select(r => Ingredient(r, depth + 1)).ToList(),
            };
        }

        /// <summary>Ölçünün bugünkü adı: yayındaki, yoksa son taslaktaki.</summary>
        public string NameOf(int id) => (Published(id) ?? Latest(id))?.Name ?? $"ölçü {id}";

        public DraftCheck Validate(MeasureDraftInput input, int? measureId, MeasureKind kind)
        {
            var name = (input.Name ?? string.Empty).Trim();
            if (name.Length == 0)
                return DraftCheck.Fail("Ölçü adı boş olamaz.", ErrorCodes.Reporting.MeasureInvalid);
            if (name.Length > MaxNameLength)
                return DraftCheck.Fail($"Ölçü adı en fazla {MaxNameLength} karakter olabilir.", ErrorCodes.Reporting.MeasureInvalid);
            if (name.IndexOfAny(['[', ']', '{', '}']) >= 0)
                return DraftCheck.Fail("Ölçü adında [ ] { } kullanılamaz; formüllerde başvuru işaretidir.", ErrorCodes.Reporting.MeasureInvalid);

            // Formüllerde adla başvurulduğu için ad tekil olmalı (Türkçe, büyük/küçük harfe duyarsız).
            var clash = Measures.FirstOrDefault(m => m.Id != measureId && TurkishIgnoreCase.Equals(NameOf(m.Id), name));
            if (clash is not null)
                return DraftCheck.Fail($"\"{NameOf(clash.Id)}\" adında bir ölçü zaten var.", ErrorCodes.Reporting.MeasureNameTaken);

            if ((input.Description?.Length ?? 0) > MaxDescriptionLength)
                return DraftCheck.Fail($"Açıklama en fazla {MaxDescriptionLength} karakter olabilir.", ErrorCodes.Reporting.MeasureInvalid);
            if ((input.ChangeNote?.Length ?? 0) > MaxNoteLength)
                return DraftCheck.Fail($"Değişiklik notu en fazla {MaxNoteLength} karakter olabilir.", ErrorCodes.Reporting.MeasureInvalid);

            if (!Enum.TryParse<MeasureFormat>(input.Format, ignoreCase: true, out var format) || !Enum.IsDefined(format))
                return DraftCheck.Fail("Biçim yüzde, sayı ya da tutar olmalı.", ErrorCodes.Reporting.MeasureInvalid);
            if (input.Decimals is < 0 or > MaxDecimals)
                return DraftCheck.Fail($"Ondalık basamak 0 ile {MaxDecimals} arasında olmalı.", ErrorCodes.Reporting.MeasureInvalid);

            if (kind == MeasureKind.Temel)
            {
                if (!string.IsNullOrWhiteSpace(input.Formula))
                    return DraftCheck.Fail("Temel ölçünün formülü olmaz; kaynak kolonun toplamıdır.", ErrorCodes.Reporting.MeasureInvalid);
                return new DraftCheck(name, format, null, null, null);
            }

            var (expression, error) = ParseFormula(input.Formula ?? string.Empty, measureId);
            return expression is null
                ? DraftCheck.Fail(error!, ErrorCodes.Reporting.MeasureInvalid)
                : new DraftCheck(name, format, expression, null, null);
        }

        /// <summary>
        /// Formülü adlarla çözer ve denetler: yazım, bilinmeyen ya da yayınlanmamış
        /// ölçü, kendine başvuru ve döngü (A → B → A).
        /// </summary>
        public (MeasureExpression? Expression, string? Error) ParseFormula(string formula, int? measureId)
        {
            formula = formula.Trim();
            if (formula.Length == 0)
                return (null, "Formül boş olamaz.");
            if (formula.Length > MaxFormulaLength)
                return (null, $"Formül en fazla {MaxFormulaLength} karakter olabilir.");

            MeasureExpression expression;
            try
            {
                expression = MeasureExpression.Parse(formula, Resolve);
            }
            catch (FormatException ex)
            {
                return (null, ex.Message);
            }

            foreach (var id in expression.References)
            {
                if (Measures.All(m => m.Id != id))
                    return (null, $"Formül bilinmeyen bir ölçüye ({id}) başvuruyor.");
                if (id == measureId)
                    return (null, "Ölçü kendi formülünde kullanılamaz.");
                if (Published(id) is null)
                    return (null, $"\"{NameOf(id)}\" henüz yayınlanmadı; formüllerde yalnız yayındaki ölçüler kullanılabilir.");
            }

            if (measureId is { } self && FindCycle(self, expression.References) is { } cycle)
                return (null, $"Döngüsel başvuru: {string.Join(" → ", cycle.Select(NameOf))}. Bir ölçü dolaylı yoldan kendine başvuramaz.");

            return (expression, null);
        }

        private int? Resolve(string text)
        {
            // Önce ad, sonra teknik kod (LOSS_RATIO) ve {ölçü:N} biçimindeki Id.
            var byName = Measures.FirstOrDefault(m => TurkishIgnoreCase.Equals(NameOf(m.Id), text));
            if (byName is not null) return byName.Id;
            return Measures.FirstOrDefault(m => string.Equals(m.Code, text, StringComparison.OrdinalIgnoreCase))?.Id;
        }

        /// <summary>Taslağın başvurularından yayındaki formüllerle yürüyerek ölçünün kendisine dönülüyor mu.</summary>
        private List<int>? FindCycle(int self, IReadOnlySet<int> draftReferences)
        {
            IEnumerable<int> Next(int id) => id == self
                ? draftReferences
                : Published(id) is { Kind: MeasureKind.Hesaplanan, Expression: { } e }
                    ? MeasureExpression.Parse(e).References
                    : Enumerable.Empty<int>();

            var path = new List<int> { self };
            var visited = new HashSet<int>();

            bool Walk(int id)
            {
                foreach (var next in Next(id))
                {
                    if (next == self) { path.Add(self); return true; }
                    if (!visited.Add(next)) continue;
                    path.Add(next);
                    if (Walk(next)) return true;
                    path.RemoveAt(path.Count - 1);
                }
                return false;
            }

            return Walk(self) ? path : null;
        }
    }

    private async Task<Scope?> LoadAsync(string reportCode, CancellationToken cancellationToken)
    {
        var report = await _context.ReportDefinitions
            .Where(r => r.Code == reportCode && r.IsActive)
            .Select(r => new { r.Id, r.DataSourceId })
            .FirstOrDefaultAsync(cancellationToken);
        if (report is null)
            return null;
        var dataSourceId = report.DataSourceId;

        var measures = await _context.Measures
            .AsNoTracking()
            .Where(m => m.DataSourceId == dataSourceId && m.IsActive)
            .ToListAsync(cancellationToken);
        var ids = measures.Select(m => m.Id).ToList();
        var versions = await _context.MeasureVersions
            .AsNoTracking()
            .Where(v => ids.Contains(v.MeasureId))
            .ToListAsync(cancellationToken);
        var fields = await _context.ReportFields
            .AsNoTracking()
            .Where(f => f.DataSourceId == dataSourceId)
            .ToDictionaryAsync(f => f.Id, cancellationToken);

        return new Scope
        {
            ReportId = report.Id,
            DataSourceId = dataSourceId,
            Measures = measures,
            Versions = versions.ToLookup(v => v.MeasureId),
            Fields = fields,
        };
    }
}
