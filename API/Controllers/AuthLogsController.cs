using DataAnalysis.API.Filters;
using DataAnalysis.Application.Common.Export;
using DataAnalysis.Application.Features.AuthLogs;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Infrastructure.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DataAnalysis.API.Controllers;

/// <summary>Denetim Kayıtları › Giriş Hareketleri.</summary>
[Authorize]
[Route("api/auth-logs")]
public class AuthLogsController : BaseController
{
    private readonly IAuthLogReader _reader;

    public AuthLogsController(IAuthLogReader reader) => _reader = reader;

    [HttpGet]
    [Authorize(Policy = "AuthLogs.View")]
    public async Task<IActionResult> GetPage([FromQuery] AuthLogFilter filter, CancellationToken cancellationToken) =>
        HandleResult(await _reader.GetPageAsync(filter, cancellationToken));

    [HttpGet("export")]
    [Authorize(Policy = "AuthLogs.View")]
    [Audit(AuditCategory.Download, "Giriş hareketlerini Excel olarak indirdi")]
    public async Task<IActionResult> Export([FromQuery] AuthLogFilter filter, CancellationToken cancellationToken)
    {
        var (rows, total) = await _reader.GetExportAsync(filter, cancellationToken);
        var filters = LogExcelExport.FilterText(filter,
            filter.Card switch
            {
                AuthLogCard.Session => "Tür: Giriş ve çıkış",
                AuthLogCard.Failed => "Tür: Başarısız deneme",
                AuthLogCard.Lockout => "Tür: Kilitlenen hesap",
                AuthLogCard.Password => "Tür: Şifre işlemleri",
                _ => null,
            },
            filter.Result is { } r ? $"Sonuç: {LogExcelExport.ResultLabel(r)}" : null);
        Audit.Export(filters, rows.Count);

        return File(LogExcelExport.Auth(rows, total, filters), LogExport.ContentType,
            ExportFileName.ForDataDate("GirisHareketleri", LogExport.Today, "xlsx"));
    }
}
