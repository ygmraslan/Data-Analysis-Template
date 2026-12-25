using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Conversion.Queries.ExportConversionDetail;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdownComparison;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionComparison;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionSummary;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdown;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionTrend;
using DataAnalysis.Application.Features.Conversion.Queries.GetCustomerRecords;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DataAnalysis.Application.Common.Export;
using DataAnalysis.Application.Features.Conversion.Common;

namespace DataAnalysis.API.Controllers;

[Authorize]
[Route("api/[controller]")]
public class ConversionController : BaseController
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IMediator _mediator;
    private readonly IExcelExportService _excelExportService;

    public ConversionController(IMediator mediator, IExcelExportService excelExportService)
    {
        _mediator = mediator;
        _excelExportService = excelExportService;
    }

    /// <summary>
    /// Bir yılın kapanmış aylarının toplamları; senelik pivotun ve 2025/2026
    /// kıyasının kaynağı. Tarih aralığı istemciden gelmez, yıl verilir.
    /// </summary>
    [HttpGet("monthly")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetMonthly(
        [FromQuery] int yil,
        [FromQuery] bool mebdeDahil = false)
    {
        if (yil < 2000 || yil > DateTime.Today.Year)
            return BadRequest(new { message = "Geçersiz yıl." });

        var result = await _mediator.Send(new GetConversionMonthlyQuery
        {
            Yil          = yil,
            IptalKodlari = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    /// <summary>
    /// Verilen yıl ile bir önceki yılın ay ay kıyası. Her iki yıl da cari yılın
    /// kapanmış ay sayısına kısılır, böylece 9 aylık yıl 12 aylıkla kıyaslanmaz.
    /// </summary>
    [HttpGet("comparison")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetComparison(
        [FromQuery] int yil,
        [FromQuery] bool mebdeDahil = false)
    {
        if (yil < 2001 || yil > DateTime.Today.Year)
            return BadRequest(new { message = "Geçersiz yıl." });

        var result = await _mediator.Send(new GetConversionComparisonQuery
        {
            Yil          = yil,
            IptalKodlari = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    /// <summary>Boyut bazında iki yıl karşılaştırmalı kırılım.</summary>
    [HttpGet("breakdown-comparison")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetBreakdownComparison(
        [FromQuery] int yil,
        [FromQuery] bool mebdeDahil = false)
    {
        if (yil < 2001 || yil > DateTime.Today.Year)
            return BadRequest(new { message = "Geçersiz yıl." });

        var result = await _mediator.Send(new GetConversionBreakdownComparisonQuery
        {
            Yil          = yil,
            IptalKodlari = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    /// <summary>
    /// Senelik rapor dosyası: özet pivot, grafik verisi, kırılımlar ve ham tablo.
    /// Dönem her iki yıl için de cari yılın kapanmış aylarıyla sınırlıdır.
    /// </summary>
    [HttpGet("export/yearly")]
    [Authorize(Policy = "Conversion.Report.Export")]
    public async Task<IActionResult> ExportYearly(
        [FromQuery] int yil,
        [FromQuery] bool mebdeDahil = false)
    {
        if (yil < 2001 || yil > DateTime.Today.Year)
            return BadRequest(new { message = "Geçersiz yıl." });

        var kodlar = ConversionCatalog.DusulecekKodlar(mebdeDahil);

        var kiyas   = await _mediator.Send(new GetConversionComparisonQuery { Yil = yil, IptalKodlari = kodlar });
        if (kiyas.KapsananAy == 0)
            return BadRequest(new { message = kiyas.Uyari });

        var kirilim = await _mediator.Send(new GetConversionBreakdownComparisonQuery { Yil = yil, IptalKodlari = kodlar });

        Audit.Export($"Yıl: {yil}, önceki yıl: {kiyas.OncekiYil}{(mebdeDahil ? " · Mebde dahil" : "")}");
        var bytes = _excelExportService.BuildConversionYearlyExport(kiyas, kirilim);

        // Dosya adı raporun kapsadığı dönemi taşır: iki yılın da ilk N ayı.
        var donem = ConversionCalendar.KapananAralik(yil, DateTime.Today)!.Value;

        return File(bytes, ExcelContentType, ExportFileName.FromExclusiveEnd(
            $"Policelestirme_Senelik_{kiyas.OncekiYil}-{yil}", null, null,
            donem.Start, donem.EndExclusive, "xlsx",
            tags: mebdeDahil ? ["MebdeDahil"] : null));
    }

    [HttpGet("summary")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] bool mebdeDahil = false)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new { message = error });

        var result = await _mediator.Send(new GetConversionSummaryQuery
        {
            StartDate     = startDate,
            EndDate       = endDate,
            IptalKodlari  = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    [HttpGet("detail")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetDetail(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string? sortBy = null,
        [FromQuery] int page = 1,
        [FromQuery] bool mebdeDahil = false)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new { message = error });

        if (!TryResolveSort(ref sortBy, out var sortError))
            return BadRequest(new { message = sortError });

        if (page < 1)
            return BadRequest(new { message = "Sayfa numarası 1'den küçük olamaz." });

        var result = await _mediator.Send(new GetConversionDetailQuery
        {
            StartDate = startDate,
            EndDate   = endDate,
            SortBy       = sortBy!,
            Page         = page,
            PageSize     = ConversionCatalog.DetailPageSize,
            IptalKodlari = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    [HttpGet("trend")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetTrend(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] bool mebdeDahil = false)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new { message = error });

        var result = await _mediator.Send(new GetConversionTrendQuery
        {
            StartDate     = startDate,
            EndDate       = endDate,
            IptalKodlari  = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    [HttpGet("breakdown")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetBreakdown(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] ConversionDimension dimension = ConversionDimension.Urun,
        [FromQuery] bool mebdeDahil = false)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new { message = error });

        var result = await _mediator.Send(new GetConversionBreakdownQuery
        {
            StartDate    = startDate,
            EndDate      = endDate,
            Dimension    = dimension,
            IptalKodlari = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        return Ok(result);
    }

    /// <summary>Denetim kaydı için dönem; bitiş günü hariç gelir, ekrandaki gibi dahil yazılır.</summary>
    private static string PeriodText(DateTime start, DateTime endExclusive, bool mebdeDahil) =>
        $"{start:dd.MM.yyyy} - {endExclusive.AddDays(-1):dd.MM.yyyy}{(mebdeDahil ? " · Mebde dahil" : "")}";

    [HttpGet("customer/{tcKimlik}")]
    [Authorize(Policy = "Conversion.Breakdown.View")]
    public async Task<IActionResult> GetCustomerRecords(string tcKimlik)
    {
        if (string.IsNullOrWhiteSpace(tcKimlik))
            return BadRequest(new { message = "Kimlik numarası boş olamaz." });

        // Kimlik numarası kayda maskeli girer.
        var masked = $"TC {IdentityMask.Apply(tcKimlik.Trim())}";
        Audit.Describe($"Müşteri kaydına baktı ({masked})", masked);

        var result = await _mediator.Send(new GetCustomerRecordsQuery
        {
            TcKimlik = tcKimlik.Trim(),
        });

        return Ok(result);
    }

    [HttpGet("export/summary")]
    [Authorize(Policy = "Conversion.Report.Export")]
    public async Task<IActionResult> ExportSummary(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] bool mebdeDahil = false)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new { message = error });

        var rows = await _mediator.Send(new GetConversionSummaryQuery
        {
            StartDate     = startDate,
            EndDate       = endDate,
            IptalKodlari  = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        Audit.Export(PeriodText(startDate, endDate, mebdeDahil), rows.Count);
        var bytes = _excelExportService.BuildConversionSummaryExport(rows, startDate, endDate);

        return File(bytes, ExcelContentType, ExportFileName.FromExclusiveEnd(
            "Policelestirme_Ozet", null, null, startDate, endDate, "xlsx",
            tags: mebdeDahil ? ["MebdeDahil"] : null));
    }

    [HttpGet("export/detail")]
    [Authorize(Policy = "Conversion.Report.Export")]
    public async Task<IActionResult> ExportDetail(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool mebdeDahil = false)
    {
        if (!ValidateDateRange(startDate, endDate, out var error))
            return BadRequest(new { message = error });

        if (!TryResolveSort(ref sortBy, out var sortError))
            return BadRequest(new { message = sortError });

        var rows = await _mediator.Send(new ExportConversionDetailQuery
        {
            StartDate     = startDate,
            EndDate       = endDate,
            SortBy        = sortBy!,
            IptalKodlari  = ConversionCatalog.DusulecekKodlar(mebdeDahil),
        });

        if (rows.Count > ConversionCatalog.MaxExcelRows)
            return BadRequest(new
            {
                message = $"Seçilen aralıkta {rows.Count:N0} kayıt bulunuyor. " +
                          $"Excel en fazla {ConversionCatalog.MaxExcelRows:N0} satır alabilir. " +
                          "Lütfen tarih aralığını daraltın."
            });

        Audit.Export(PeriodText(startDate, endDate, mebdeDahil), rows.Count);
        var bytes = _excelExportService.BuildConversionDetailExport(rows, startDate, endDate);

        return File(bytes, ExcelContentType, ExportFileName.FromExclusiveEnd(
            "Policelestirme_Detay", null, null, startDate, endDate, "xlsx",
            tags: mebdeDahil ? ["MebdeDahil"] : null));
    }

    private static bool TryResolveSort(ref string? sortBy, out string error)
    {
        sortBy ??= ConversionCatalog.DefaultSortBy;

        if (!ConversionCatalog.IsValidSort(sortBy))
        {
            error = $"Geçersiz sıralama kolonu: {sortBy}";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static bool ValidateDateRange(DateTime startDate, DateTime endDate, out string error)
    {
        if (startDate == default || endDate == default)
        {
            error = "Başlangıç ve bitiş tarihi zorunludur.";
            return false;
        }

        if (endDate <= startDate)
        {
            error = "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";
            return false;
        }

        var days = (endDate.Date - startDate.Date).TotalDays;
        if (days > ConversionCatalog.MaxDateRangeDays)
        {
            error = $"Tarih aralığı en fazla {ConversionCatalog.MaxDateRangeDays} gün olabilir " +
                    $"({days:N0} gün seçildi).";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
