using ClosedXML.Excel;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;

namespace DataAnalysis.Infrastructure.Excel;

public class ConversionDetailExcelExport
{
    private const int ColCount = 24;

    private static readonly XLColor Navy      = XLColor.FromArgb(15, 31, 60);
    private static readonly XLColor Zebra     = XLColor.FromArgb(248, 250, 252);
    private static readonly XLColor Border    = XLColor.FromArgb(226, 232, 240);
    private static readonly XLColor TextDark  = XLColor.FromArgb(30, 41, 59);
    private static readonly XLColor TextMuted = XLColor.FromArgb(148, 163, 184);
    private static readonly XLColor Good      = XLColor.FromArgb(5, 150, 105);

    private const string NumFmt = "#,##0";
    private const string IntFmt = "0";

    public byte[] Build(List<ConversionDetailItem> rows, DateTime startDate, DateTime endDate)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet("Detay");

        WriteTitle(ws, startDate, endDate, rows.Count);
        WriteHeader(ws);
        WriteRows(ws, rows);
        Finalize(ws, rows.Count);

        return ExcelBuilder.ToBytes(workbook);
    }

    private void WriteTitle(IXLWorksheet ws, DateTime startDate, DateTime endDate, int rowCount)
    {
        var cell = ws.Cell(1, 1);
        cell.Value = $"Poliçeleştirme Analizi — Detay  ({startDate:dd.MM.yyyy} – {endDate.AddDays(-1):dd.MM.yyyy})";
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 13;
        cell.Style.Font.FontColor = XLColor.White;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        cell.Style.Alignment.Indent = 1;

        ws.Range(1, 1, 1, ColCount).Style.Fill.BackgroundColor = Navy;
        ws.Range(1, 1, 1, ColCount).Merge();
        ws.Row(1).Height = 28;

        var sub = ws.Cell(2, 1);
        sub.Value = $"{rowCount:N0} müşteri  ·  Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}";
        sub.Style.Font.FontSize = 9;
        sub.Style.Font.FontColor = TextMuted;
        sub.Style.Alignment.Indent = 1;
        ws.Range(2, 1, 2, ColCount).Merge();
        ws.Row(2).Height = 16;
    }

    private void WriteHeader(IXLWorksheet ws)
    {
        var columns = new[]
        {
            "TC Kimlik", "Sigortalı", "Sigortalı Yaşı", "Cinsiyet", "Sigortalı İl", "Sigortalı İlçe",
            "Araç Sayısı", "Şasi No", "Marka", "Model", "Araç Yaşı",
            "Hasarsızlık Basamağı", "Ekspertiz Teminatı",
            "IMM Kademe", "IMM Tutarı (₺)", "Yardım & İkame", "Yardım & İkame Açıklaması",
            "Teklif Sayısı", "Poliçe Adedi",
            "Teklif Edilen Ürünler", "Alınan Ürünler",
            "Teklif Ort Prim", "Yazılan Prim", "Sigorta Bedeli",
        };

        var rightAligned = new HashSet<int> { 2, 6, 10, 11, 13, 14, 15, 17, 18, 21, 22, 23 };

        ws.Range(4, 1, 4, ColCount).Style.Fill.BackgroundColor = Navy;

        for (int i = 0; i < columns.Length; i++)
        {
            var cell = ws.Cell(4, i + 1);
            cell.Value = columns[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontSize = 9;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = rightAligned.Contains(i)
                ? XLAlignmentHorizontalValues.Right
                : XLAlignmentHorizontalValues.Left;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            if (i == 0) cell.Style.Alignment.Indent = 1;
        }
        ws.Row(4).Height = 30;
    }

    private void WriteRows(IXLWorksheet ws, List<ConversionDetailItem> rows)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            int r = 5 + i;

            SetText(ws.Cell(r, 1), row.TcKimlik, indent: true);
            SetText(ws.Cell(r, 2), row.Sigortali);
            SetNumber(ws.Cell(r, 3), row.SigortaliYasi, IntFmt);
            SetText(ws.Cell(r, 4), row.Cinsiyet);
            SetText(ws.Cell(r, 5), row.SigortaliIl);
            SetText(ws.Cell(r, 6), row.SigortaliIlce);

            SetNumber(ws.Cell(r, 7), row.AracSayisi, NumFmt);
            SetText(ws.Cell(r, 8), row.SasiNo);
            SetText(ws.Cell(r, 9), row.Marka);
            SetText(ws.Cell(r, 10), row.Model);
            SetNumber(ws.Cell(r, 11), row.AracYasi, IntFmt);
            SetNumber(ws.Cell(r, 12), row.Basamak,  IntFmt);
            SetText(ws.Cell(r, 13), row.EkspertizTeminati);

            SetText(ws.Cell(r, 14), row.ImmKademe);
            SetNumber(ws.Cell(r, 15), row.ImmTutar, NumFmt);
            SetNumber(ws.Cell(r, 16), row.YardimIkameKodu, IntFmt);
            SetText(ws.Cell(r, 17), row.YardimIkameAciklama);

            SetNumber(ws.Cell(r, 18), row.TeklifSayisi, NumFmt);
            SetNumber(ws.Cell(r, 19), row.PoliceAdedi,  NumFmt);

            SetText(ws.Cell(r, 20), row.TeklifUrunleri);
            SetText(ws.Cell(r, 21), row.AlinanUrunler);

            SetNumber(ws.Cell(r, 22), row.TeklifOrtPrim, NumFmt);
            SetNumber(ws.Cell(r, 23), row.YazilanPrim,   NumFmt);
            SetNumber(ws.Cell(r, 24), row.SigortaBedeli, NumFmt);

            if (row.PoliceAdedi > 0)
            {
                ws.Cell(r, 19).Style.Font.Bold = true;
                ws.Cell(r, 19).Style.Font.FontColor = Good;
                ws.Cell(r, 21).Style.Font.Bold = true;
                ws.Cell(r, 21).Style.Font.FontColor = Good;
            }

            if (i % 2 == 1)
                ws.Range(r, 1, r, ColCount).Style.Fill.BackgroundColor = Zebra;
        }

        if (rows.Count > 0)
        {
            var body = ws.Range(5, 1, 4 + rows.Count, ColCount).Style;
            body.Font.FontSize = 10;
            body.Border.BottomBorder = XLBorderStyleValues.Thin;
            body.Border.BottomBorderColor = Border;
        }
    }

    private void Finalize(IXLWorksheet ws, int rowCount)
    {
        ws.SheetView.FreezeRows(4);

        var widths = new[] { 16, 28, 11, 10, 16, 18, 11, 22, 18, 22, 10, 14, 14, 12, 13, 13, 26, 12, 12, 22, 16, 15, 15, 15 };
        for (int c = 1; c <= ColCount; c++)
            ws.Column(c).Width = widths[c - 1];

        if (rowCount > 0)
            ws.Range(4, 1, 4 + rowCount, ColCount).SetAutoFilter();

        ws.ShowGridLines = false;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
    }

    private static void SetText(IXLCell cell, string? value, bool indent = false)
    {
        var empty = string.IsNullOrWhiteSpace(value);
        cell.Value = empty ? "—" : value;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        cell.Style.Font.FontColor = empty ? TextMuted : TextDark;
        if (indent) cell.Style.Alignment.Indent = 1;
    }

    private static void SetNumber(IXLCell cell, decimal? value, string format)
    {
        if (value.HasValue)
        {
            cell.Value = (double)value.Value;
            cell.Style.NumberFormat.Format = format;
            cell.Style.Font.FontColor = TextDark;
        }
        else
        {
            cell.Value = "—";
            cell.Style.Font.FontColor = TextMuted;
        }
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }

    private static void SetNumber(IXLCell cell, int? value, string format)
    {
        if (value.HasValue)
        {
            cell.Value = value.Value;
            cell.Style.NumberFormat.Format = format;
            cell.Style.Font.FontColor = TextDark;
        }
        else
        {
            cell.Value = "—";
            cell.Style.Font.FontColor = TextMuted;
        }
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }

    private static void SetNumber(IXLCell cell, int value, string format)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = format;
        cell.Style.Font.FontColor = TextDark;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }
}
