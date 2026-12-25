using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.API.Filters;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Export;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Application.Features.Reporting.Queries.GetReportDefinition;
using DataAnalysis.Application.Features.Reporting.Queries.GetReportFieldValues;
using DataAnalysis.Application.Features.Reporting.Queries.RunReport;
using DataAnalysis.Application.Features.Reporting.SavedViews;
using DataAnalysis.Application.Features.Reporting.Measures;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DataAnalysis.API.Controllers;

/// <summary>
/// Karlılık Raporu. Rapor tanımı (alanlar, filtreler, ölçüler) veritabanındaki
/// katalogdan gelir; bu uçlar yalnızca PROFITABILITY raporuna açılır, izin de ona göredir.
/// </summary>
[Authorize]
[Route("api/[controller]")]
public class ProfitabilityController : BaseController
{
    private const string ReportCode = "PROFITABILITY";
    private const string RequiredFilterColumn = "PRODUCT_GROUP";
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IMediator _mediator;
    private readonly IExcelExportService _excelExportService;

    public ProfitabilityController(IMediator mediator, IExcelExportService excelExportService)
    {
        _mediator = mediator;
        _excelExportService = excelExportService;
    }

    /// <summary>Ekranı kurmak için: filtreler, kırılım alanları, ölçüler ve formülleri.</summary>
    [HttpGet("definition")]
    [Authorize(Policy = "Profitability.Report.View")]
    public async Task<IActionResult> GetDefinition(CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new GetReportDefinitionQuery(ReportCode), cancellationToken));

    /// <summary>
    /// Raporu çalıştırır. Aynı istek aynı veri tarihiyle daha önce hesaplandıysa
    /// önbellekten döner; <c>forceRefresh</c> ile yeniden hesaplanır.
    /// </summary>
    [HttpPost("query")]
    [Authorize(Policy = "Profitability.Report.View")]
    public async Task<IActionResult> Query([FromBody] ReportQueryBody body, CancellationToken cancellationToken)
    {
        var request = new ReportQueryRequest
        {
            ReportCode = ReportCode,
            Filters = body.Filters ?? [],
            GroupBy = body.GroupBy ?? [],
            ForceRefresh = body.ForceRefresh,
        };

        return HandleResult(await _mediator.Send(new RunReportQuery(request), cancellationToken));
    }

    /// <summary>Bir filtrenin seçilebilir değerleri (dilimleyici listesi).</summary>
    [HttpPost("values")]
    [Authorize(Policy = "Profitability.Report.View")]
    public async Task<IActionResult> Values([FromBody] FieldValuesBody body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(
            new GetReportFieldValuesQuery(ReportCode, body.Column ?? string.Empty, body.Filters ?? []),
            cancellationToken));

    /// <summary>
    /// Ekrandaki raporun Excel'i: aynı filtre ve kırılımla çalışır, ekran az önce
    /// hesapladığı için sonuç genellikle önbellekten gelir. <c>selectedYear</c>
    /// kartlarda seçili yıldır; özet bloğu o yıl için yazılır.
    /// </summary>
    [HttpPost("export")]
    [Authorize(Policy = "Profitability.Report.Export")]
    public async Task<IActionResult> Export([FromBody] ReportExportBody body, CancellationToken cancellationToken)
    {
        var definition = await _mediator.Send(new GetReportDefinitionQuery(ReportCode), cancellationToken);
        if (!definition.Success)
            return HandleResult(definition);

        var filters = body.Filters ?? [];
        var request = new ReportQueryRequest
        {
            ReportCode = ReportCode,
            Filters = filters,
            GroupBy = body.GroupBy ?? [],
        };

        var run = await _mediator.Send(new RunReportQuery(request), cancellationToken);
        if (!run.Success)
            return HandleResult(run);

        var view = run.Value!;
        if (view.Total is null || view.DataDate is null)
            return BadRequest(Result.Fail("Kaynak veri şu an yükleniyor ve bu seçim için önceki bir sonuç yok. Birkaç dakika sonra tekrar deneyin."));
        if (view.Rows.Count == 0)
            return BadRequest(Result.Fail("Bu seçim için veri yok."));

        var bytes = _excelExportService.BuildProfitabilityExport(new ReportExcelInput
        {
            View = view,
            Definition = definition.Value!,
            Filters = filters,
            SelectedYear = body.SelectedYear,
            Chart = body.Chart,
        });

        Audit.Export(FilterText(definition.Value!, filters), view.Rows.Count);

        // Ad: ürün grubu, varsa diğer filtre sayısı ve yıl dışındaki satır alanları;
        // tarih verinin tarihidir.
        var tags = new List<string>();
        var group = filters.FirstOrDefault(f => f.Column == RequiredFilterColumn && !f.Exclude);
        if (group is not null)
            tags.AddRange(group.Values.Where(v => v is not null).Take(2)!);
        var others = filters.Count(f => f.Column != RequiredFilterColumn && f.Values.Count > 0);
        if (others > 0)
            tags.Add($"{others}Filtre");
        tags.AddRange(view.GroupFields
            .Where(f => f.Column != view.SeriesField?.Column)
            .Select(f => f.DisplayName));

        return File(bytes, ExcelContentType,
            ExportFileName.ForDataDate("KarlilikRaporu", view.DataDate.Value, "xlsx", tags.ToArray()));
    }

    /// <summary>Denetim kaydı için filtreler, ekrandaki adlarıyla.</summary>
    private static string FilterText(ReportDefinitionInfo definition, IReadOnlyList<ReportFilterValue>? filters)
    {
        var names = definition.GroupableFields.ToDictionary(f => f.Column, f => f.DisplayName);
        foreach (var f in definition.Filters) names[f.Column] = f.DisplayName;

        var parts = (filters ?? []).Where(f => f.Values.Count > 0).Select(f =>
            $"{names.GetValueOrDefault(f.Column, f.Column)}{(f.Exclude ? " (hariç)" : "")}: " +
            string.Join(", ", f.Values.Take(10).Select(v => v ?? "(Boş)")) +
            (f.Values.Count > 10 ? $" (+{f.Values.Count - 10})" : ""));
        return string.Join(" · ", parts) is { Length: > 0 } text ? text : "Yok (bütün veri)";
    }

    // ------------------------------------------------------------ Simülasyon

    /// <summary>
    /// Formül simülasyonu: yayındaki bir hesaplanan ölçünün formülü değişse raporun
    /// kırılımında ne olurdu. Hiçbir şey kaydedilmez; raporu görebilen herkes kullanabilir.
    /// </summary>
    [HttpPost("simulate")]
    [Authorize(Policy = "Profitability.Report.View")]
    public async Task<IActionResult> Simulate([FromBody] MeasureSimulationRequest body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new SimulateMeasureQuery(ReportCode, body ?? new()), cancellationToken));

    /// <summary>Simülasyon tablosunun Excel'i (mevcut, yeni ve fark).</summary>
    [HttpPost("simulate/export")]
    [Authorize(Policy = "Profitability.Report.Export")]
    public async Task<IActionResult> ExportSimulation([FromBody] MeasureSimulationRequest body, CancellationToken cancellationToken)
    {
        var definition = await _mediator.Send(new GetReportDefinitionQuery(ReportCode), cancellationToken);
        if (!definition.Success)
            return HandleResult(definition);

        body ??= new();
        var sim = await _mediator.Send(new SimulateMeasureQuery(ReportCode, body), cancellationToken);
        if (!sim.Success)
            return HandleResult(sim);

        var simulation = sim.Value!;
        var bytes = _excelExportService.BuildMeasureSimulationExport(new MeasureSimulationExcelInput
        {
            Simulation = simulation,
            Definition = definition.Value!,
            Filters = body.Filters,
        });

        Audit.Export($"Simülasyon: {simulation.Measure.Name} · {FilterText(definition.Value!, body.Filters)}");
        var tags = new List<string> { simulation.Measure.Name };
        tags.AddRange(simulation.GroupFields.Select(f => f.DisplayName));
        return File(bytes, ExcelContentType,
            ExportFileName.ForDataDate("KarlilikSimulasyon", simulation.DataDate ?? DateTime.UtcNow, "xlsx", tags.ToArray()));
    }

    // ---------------------------------------------------------- Ölçü editörü

    /// <summary>Raporun veri kaynağındaki ölçüler, yayındaki sürümleri ve kullanımlarıyla.</summary>
    [HttpGet("measures")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> GetMeasures(CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new GetMeasuresQuery(ReportCode), cancellationToken));

    /// <summary>Bir ölçünün bütün sürümleri, yeniden eskiye (kim, ne zaman, neden).</summary>
    [HttpGet("measures/{id:int}/versions")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> GetMeasureHistory(int id, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new GetMeasureHistoryQuery(ReportCode, id), cancellationToken));

    /// <summary>Editörün canlı formül denetimi (yazarken); geçersizlik hata değil sonuçtur.</summary>
    [HttpPost("measures/check-formula")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    [NoAudit]
    public async Task<IActionResult> CheckFormula([FromBody] FormulaCheckBody body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(
            new CheckFormulaQuery(ReportCode, body.MeasureId, body.Formula ?? string.Empty), cancellationToken));

    /// <summary>Yeni hesaplanan ölçü (1. sürüm taslak olarak).</summary>
    [HttpPost("measures")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> CreateMeasure([FromBody] MeasureDraftInput body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new CreateMeasureCommand(ReportCode, body), cancellationToken));

    /// <summary>Ölçünün taslağını yazar (varsa günceller).</summary>
    [HttpPut("measures/{id:int}/draft")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> SaveMeasureDraft(int id, [FromBody] MeasureDraftInput body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new SaveMeasureDraftCommand(ReportCode, id, body), cancellationToken));

    /// <summary>Yayınlanmamış taslağı atar.</summary>
    [HttpDelete("measures/{id:int}/draft")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> DiscardMeasureDraft(int id, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new DiscardMeasureDraftCommand(ReportCode, id), cancellationToken));

    /// <summary>Taslağın seçili filtrelerle vereceği rakamlar, yayındakiyle yan yana.</summary>
    [HttpPost("measures/preview")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    [Audit(AuditCategory.View)]
    public async Task<IActionResult> PreviewMeasure([FromBody] MeasurePreviewRequest body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new PreviewMeasureQuery(ReportCode, body), cancellationToken));

    /// <summary>Taslağı yayınlar (değişiklik notu zorunlu); rapor hemen yeni formülle hesaplanır.</summary>
    [HttpPost("measures/{id:int}/publish")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> PublishMeasure(int id, [FromBody] PublishMeasureInput body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new PublishMeasureCommand(ReportCode, id, body), cancellationToken));

    /// <summary>Eski bir yayın sürümüne döner; kopyası yeni sürüm olarak yayınlanır.</summary>
    [HttpPost("measures/{id:int}/revert")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> RevertMeasure(int id, [FromBody] RevertMeasureInput body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new RevertMeasureCommand(ReportCode, id, body), cancellationToken));

    /// <summary>Rapor sütunları: sıra listedeki sıradır, görünürlük varsayılandır.</summary>
    [HttpPut("measures/report-columns")]
    [Authorize(Policy = "Profitability.Measure.Edit")]
    public async Task<IActionResult> SetReportColumns([FromBody] IReadOnlyList<ReportColumnInput> body, CancellationToken cancellationToken) =>
        HandleResult(await _mediator.Send(new SetReportColumnsCommand(ReportCode, body ?? []), cancellationToken));

    public sealed record FormulaCheckBody(int? MeasureId, string? Formula);

    // ------------------------------------------------------------ Görünümlerim

    /// <summary>Kullanıcının bu rapor için kaydettiği görünümler (yalnız kendisininkiler).</summary>
    [HttpGet("views")]
    [Authorize(Policy = "Profitability.Report.View")]
    public async Task<IActionResult> GetViews(CancellationToken cancellationToken) =>
        GetUserId() is { } userId
            ? HandleResult(await _mediator.Send(new GetSavedViewsQuery(ReportCode, userId), cancellationToken))
            : Unauthorized();

    [HttpPost("views")]
    [Authorize(Policy = "Profitability.Report.View")]
    [Audit(AuditCategory.Admin, "Karlılık Raporu'nda kendi görünümünü kaydetti")]
    public async Task<IActionResult> CreateView([FromBody] SavedViewBody body, CancellationToken cancellationToken)
    {
        if (GetUserId() is not { } userId) return Unauthorized();
        if (body.State is not { } state)
            return BadRequest(Result.Fail("Görünüm içeriği eksik.", ErrorCodes.Reporting.ViewInvalid));

        return HandleResult(await _mediator.Send(
            new CreateSavedViewCommand(ReportCode, userId, body.Name ?? string.Empty, state), cancellationToken));
    }

    /// <summary>Adını değiştirir ya da üzerine kaydeder (gönderilmeyen alan aynı kalır).</summary>
    [HttpPut("views/{id:int}")]
    [Authorize(Policy = "Profitability.Report.View")]
    [Audit(AuditCategory.Admin, "Karlılık Raporu'nda kendi görünümünü güncelledi")]
    public async Task<IActionResult> UpdateView(int id, [FromBody] SavedViewBody body, CancellationToken cancellationToken) =>
        GetUserId() is { } userId
            ? HandleResult(await _mediator.Send(
                new UpdateSavedViewCommand(ReportCode, userId, id, body.Name, body.State), cancellationToken))
            : Unauthorized();

    [HttpDelete("views/{id:int}")]
    [Authorize(Policy = "Profitability.Report.View")]
    [Audit(AuditCategory.Admin, "Karlılık Raporu'nda kendi görünümünü sildi")]
    public async Task<IActionResult> DeleteView(int id, CancellationToken cancellationToken) =>
        GetUserId() is { } userId
            ? HandleResult(await _mediator.Send(new DeleteSavedViewCommand(ReportCode, userId, id), cancellationToken))
            : Unauthorized();

    public sealed record SavedViewBody(string? Name, System.Text.Json.JsonElement? State);

    public sealed record ReportExportBody(
        IReadOnlyList<ReportFilterValue>? Filters,
        IReadOnlyList<string>? GroupBy,
        string? SelectedYear,
        ReportChartOptions? Chart = null);

    public sealed record ReportQueryBody(
        IReadOnlyList<ReportFilterValue>? Filters,
        IReadOnlyList<string>? GroupBy,
        bool ForceRefresh = false);

    public sealed record FieldValuesBody(string? Column, IReadOnlyList<ReportFilterValue>? Filters);
}
