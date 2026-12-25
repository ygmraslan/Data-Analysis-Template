using System.Globalization;
using ClosedXML.Excel;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.AuditLogs;
using DataAnalysis.Application.Features.AuthLogs;
using DataAnalysis.Domain.Entities.Logging;

namespace DataAnalysis.Infrastructure.Excel;

/// <summary>Denetim Kayıtları'nın Excel'i: ekrandaki süzgece uyan kayıtlar, ayrıntı penceresindeki bilgiler sütun olarak.</summary>
public static class LogExcelExport
{
    private static readonly XLColor Navy = XLColor.FromArgb(15, 31, 60);
    private static readonly XLColor Slate = XLColor.FromArgb(100, 116, 139);
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private const string DateFmt = "dd.mm.yyyy hh:mm:ss";

    private sealed record Column<T>(string Name, double Width, Func<T, XLCellValue> Value, string? Format = null);

    private static readonly Column<AuditLogRow>[] AuditColumns =
    [
        new("Tarih", 19, r => Local(r.CreatedDate), DateFmt),
        new("Kullanıcı", 24, r => Text(r.FullName)),
        new("E-posta", 32, r => Text(r.Email)),
        new("Rol", 14, r => Text(r.RoleName)),
        new("Tür", 14, r => CategoryLabel(r.Category)),
        new("Ekran", 24, r => Text(r.Module)),
        new("İşlem", 60, r => Text(r.Sentence)),
        new("Sonuç", 12, r => ResultLabel(r.Result)),
        new("İşlem yapılan", 24, r => Text(r.Target)),
        new("Ne değişti", 60, r => Text(string.Join("; ", (r.Details?.Changes ?? []).Select(c => $"{c.Field}: {c.Before ?? "Yok"} → {c.After ?? "Yok"}")))),
        new("Filtreler", 45, r => Text(r.Details?.Filters)),
        new("İndirilen kayıt", 14, r => r.Details?.RowCount is { } n ? n : "", "#,##0"),
        new("Dosya", 40, r => Text(r.Details?.FileName)),
        new("Eksik yetki", 34, r => Text(r.Details?.MissingPermission)),
        new("Neden", 34, r => Text(r.Details?.Reason)),
        new("Veri yükleme", 13, r => r.Category == AuditCategory.View ? Math.Max(1, r.ViewCount) : "", "0"),
        new("Son görüntüleme", 19, r => r.LastSeenDate is { } d ? Local(d) : "", DateFmt),
        new("IP adresi", 16, r => Text(r.IpAddress)),
        new("Tarayıcı", 18, r => Text(string.Join(", ", new[] { r.Browser, r.System }.Where(x => !string.IsNullOrEmpty(x))))),
    ];

    private static readonly Column<AuthLogRow>[] AuthColumns =
    [
        new("Tarih", 19, r => Local(r.CreatedDate), DateFmt),
        new("Kullanıcı", 24, r => Text(r.FullName ?? "Bilinmiyor")),
        new("E-posta", 32, r => Text(r.Email)),
        new("Rol", 14, r => Text(r.RoleName)),
        new("Hareket", 56, r => Text(r.Sentence)),
        new("Sonuç", 14, r => ResultLabel(r.Result)),
        new("Adımlar", 70, r => Text(string.Join("; ", (r.Steps ?? []).Select(s => $"{Local(s.At):HH:mm:ss} {s.Text}")))),
        new("IP adresi", 16, r => Text(r.IpAddress)),
        new("Tarayıcı", 18, r => Text(string.Join(", ", new[] { r.Browser, r.System }.Where(x => !string.IsNullOrEmpty(x))))),
    ];

    public static byte[] Audit(IReadOnlyList<AuditLogRow> rows, int total, string filters) => Build("İşlem Kayıtları", AuditColumns, rows, total, filters);

    public static byte[] Auth(IReadOnlyList<AuthLogRow> rows, int total, string filters) => Build("Giriş Hareketleri", AuthColumns, rows, total, filters);

    /// <summary>Dosyanın başında ve bu indirmenin kendi denetim kaydında yazan süzgeç.</summary>
    public static string FilterText(LogFilter filter, params string?[] more)
    {
        var parts = new List<string?>
        {
            filter.Start is { } s && filter.End is { } e
                ? $"Tarih: {Local(s.UtcDateTime):dd.MM.yyyy} - {Local(e.UtcDateTime).AddSeconds(-1):dd.MM.yyyy}" : null,
            string.IsNullOrWhiteSpace(filter.Search) ? null : $"Kişi: {filter.Search.Trim()}",
            string.IsNullOrWhiteSpace(filter.Ip) ? null : $"IP: {filter.Ip.Trim()}",
        };
        parts.AddRange(more);
        return string.Join(" · ", parts.Where(p => !string.IsNullOrEmpty(p))) is { Length: > 0 } text ? text : "Yok (bütün kayıtlar)";
    }

    public static string CategoryLabel(AuditCategory c) => c switch
    {
        AuditCategory.Admin => "Yönetim",
        AuditCategory.Download => "İndirme",
        AuditCategory.View => "Görüntüleme",
        _ => "",
    };

    public static string ResultLabel(AuditResult r) => r switch
    {
        AuditResult.Success => "Başarılı",
        AuditResult.Forbidden => "Yetkisiz",
        AuditResult.Error => "Hata",
        _ => "",
    };

    public static string ResultLabel(AuthResult r) => r switch
    {
        AuthResult.Success => "Başarılı",
        AuthResult.Failed => "Başarısız",
        AuthResult.Incomplete => "Tamamlanmadı",
        _ => "",
    };

    private static byte[] Build<T>(string title, Column<T>[] columns, IReadOnlyList<T> rows, int total, string filters)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet(title);
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Font.FontColor = Navy;
        ws.Cell(2, 1).Value = "Filtre: " + filters;
        ws.Cell(3, 1).Value = rows.Count < total
            ? string.Create(Tr, $"Seçime uyan {total:N0} kayıttan en yeni {rows.Count:N0} tanesi yazıldı; tamamı için tarih aralığını daraltın.")
            : string.Create(Tr, $"{total:N0} kayıt");
        ws.Range(2, 1, 3, 1).Style.Font.FontColor = Slate;

        const int head = 5;
        for (var c = 0; c < columns.Length; c++)
        {
            ws.Cell(head, c + 1).Value = columns[c].Name;
            ws.Column(c + 1).Width = columns[c].Width;
            if (columns[c].Format is { } format && rows.Count > 0)
                ws.Range(head + 1, c + 1, head + rows.Count, c + 1).Style.NumberFormat.Format = format;
        }
        var header = ws.Range(head, 1, head, columns.Length);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = Navy;

        for (var r = 0; r < rows.Count; r++)
            for (var c = 0; c < columns.Length; c++)
                ws.Cell(head + 1 + r, c + 1).Value = columns[c].Value(rows[r]);
        ws.Range(head, 1, head + Math.Max(rows.Count, 1), columns.Length).SetAutoFilter();
        ws.SheetView.FreezeRows(head);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static DateTime Local(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Istanbul);

    // Hücre sınırı 32.767 karakterdir. Metin formül olarak değil metin olarak yazılır.
    private static XLCellValue Text(string? value) => value is null ? "" : value.Length <= 32_000 ? value : value[..32_000];
}
