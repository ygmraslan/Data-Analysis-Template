using DataAnalysis.API.Filters;
using DataAnalysis.Application.Common.Export;
using DataAnalysis.Application.Features.AuditLogs;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Infrastructure.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DataAnalysis.API.Controllers;

/// <summary>Denetim Kayıtları › İşlem Kayıtları.</summary>
[Authorize]
[Route("api/audit-logs")]
public class AuditLogsController : BaseController
{
    private readonly IAuditLogReader _reader;

    public AuditLogsController(IAuditLogReader reader) => _reader = reader;

    [HttpGet]
    [Authorize(Policy = "AuditLogs.View")]
    public async Task<IActionResult> GetPage([FromQuery] AuditLogFilter filter, CancellationToken cancellationToken) =>
        HandleResult(await _reader.GetPageAsync(filter, cancellationToken));

    [HttpGet("export")]
    [Authorize(Policy = "AuditLogs.View")]
    [Audit(AuditCategory.Download, "İşlem kayıtlarını Excel olarak indirdi")]
    public async Task<IActionResult> Export([FromQuery] AuditLogFilter filter, CancellationToken cancellationToken)
    {
        var (rows, total) = await _reader.GetExportAsync(filter, cancellationToken);
        var filters = LogExcelExport.FilterText(filter,
            filter.Card switch
            {
                AuditLogCard.Admin => "Tür: Yönetim",
                AuditLogCard.Download => "Tür: İndirme",
                AuditLogCard.View => "Tür: Rapor görüntüleme",
                AuditLogCard.Problem => "Tür: Yetkisiz ve hata",
                _ => null,
            },
            string.IsNullOrWhiteSpace(filter.Module) ? null : $"Ekran: {filter.Module}",
            filter.Result is { } r ? $"Sonuç: {LogExcelExport.ResultLabel(r)}" : null);
        Audit.Export(filters, rows.Count);

        return File(LogExcelExport.Audit(rows, total, filters), LogExport.ContentType,
            ExportFileName.ForDataDate("IslemKayitlari", LogExport.Today, "xlsx"));
    }
}

internal static class LogExport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static DateTime Today =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));
}
