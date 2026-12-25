using ClosedXML.Excel;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionSummary;

namespace DataAnalysis.Infrastructure.Excel;

public class ConversionSummaryExcelExport
{
    private const int ColCount = 11;

    private static readonly XLColor Navy      = XLColor.FromArgb(15, 31, 60);
    private static readonly XLColor NavyLight = XLColor.FromArgb(30, 52, 88);
    private static readonly XLColor Zebra     = XLColor.FromArgb(248, 250, 252);
    private static readonly XLColor Border    = XLColor.FromArgb(226, 232, 240);
    private static readonly XLColor TextDark  = XLColor.FromArgb(30, 41, 59);
    private static readonly XLColor TextMuted = XLColor.FromArgb(148, 163, 184);

    private const string NumFmt = "#,##0";
    private const string PctFmt = "0.00\"%\"";

    public byte[] Build(List<ConversionSummaryResponse> rows, DateTime startDate, DateTime endDate)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet("Özet");

        WriteTitle(ws, startDate, endDate);
        WriteHeader(ws);
        WriteRows(ws, rows);
        Finalize(ws);

        return ExcelBuilder.ToBytes(workbook);
    }

    private void WriteTitle(IXLWorksheet ws, DateTime startDate, DateTime endDate)
    {
        var cell = ws.Cell(1, 1);
        cell.Value = $"Poliçeleştirme Analizi — Özet  ({startDate:dd.MM.yyyy} – {endDate.AddDays(-1):dd.MM.yyyy})";
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 13;
        cell.Style.Font.FontColor = XLColor.White;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        cell.Style.Alignment.Indent = 1;

        ws.Range(1, 1, 1, ColCount).Style.Fill.BackgroundColor = Navy;
        ws.Range(1, 1, 1, ColCount).Merge();
        ws.Row(1).Height = 28;

        var sub = ws.Cell(2, 1);
        sub.Value = $"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}";
        sub.Style.Font.FontSize = 9;
        sub.Style.Font.FontColor = TextMuted;
        sub.Style.Alignment.Indent = 1;
        ws.Range(2, 1, 2, ColCount).Merge();
        ws.Row(2).Height = 16;
    }

    private void WriteHeader(IXLWorksheet ws)
    {
        ws.Range(4, 1, 4, ColCount).Style.Fill.BackgroundColor = NavyLight;
        ws.Range(5, 1, 5, ColCount).Style.Fill.BackgroundColor = Navy;

        var groups = new (string Label, int From, int To)[]
        {
            ("",               1,  1),
            ("ADET",           2,  4),
            ("PRİM",           5,  9),
            ("SİGORTA BEDELİ", 10, 11),
        };

        foreach (var (label, from, to) in groups)
        {
            if (to > from) ws.Range(4, from, 4, to).Merge();

            var cell = ws.Cell(4, from);
            cell.Value = label;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontSize = 9;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        ws.Row(4).Height = 20;

        var columns = new[]
        {
            "Yöntem",
            "Teklif Adedi", "Poliçe Adedi", "Poliçeleşme %",
            "Poliçe Ort Prim", "Teklif Ort Prim", "Yazılan Prim", "Teklif Primi", "Poliçeleşme % (Prim)",
            "Poliçe Ort Bedel", "Teklif Ort Bedel",
        };

        for (int i = 0; i < columns.Length; i++)
        {
            var cell = ws.Cell(5, i + 1);
            cell.Value = columns[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontSize = 9;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = i == 0
                ? XLAlignmentHorizontalValues.Left
                : XLAlignmentHorizontalValues.Right;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            if (i == 0) cell.Style.Alignment.Indent = 1;
        }
        ws.Row(5).Height = 32;
    }

    private void WriteRows(IXLWorksheet ws, List<ConversionSummaryResponse> rows)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            int r = 6 + i;

            ws.Cell(r, 1).Value = row.Yontem;
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 1).Style.Alignment.Indent = 1;

            SetNumber(ws.Cell(r,  2), row.TeklifAdedi,          NumFmt);
            SetNumber(ws.Cell(r,  3), row.PoliceAdedi,          NumFmt);
            SetNumber(ws.Cell(r,  4), row.PolicelesmeOrani,     PctFmt);
            SetNumber(ws.Cell(r,  5), row.PoliceOrtPrim,        NumFmt);
            SetNumber(ws.Cell(r,  6), row.TeklifOrtPrim,        NumFmt);
            SetNumber(ws.Cell(r,  7), row.YazilanPrim,          NumFmt);
            SetNumber(ws.Cell(r,  8), row.TeklifPrimi,          NumFmt);
            SetNumber(ws.Cell(r,  9), row.PolicelesmeOraniPrim, PctFmt);
            SetNumber(ws.Cell(r, 10), row.PoliceOrtBedel,       NumFmt);
            SetNumber(ws.Cell(r, 11), row.TeklifOrtBedel,       NumFmt);

            ws.Cell(r, 4).Style.Font.Bold = true;
            ws.Cell(r, 9).Style.Font.Bold = true;

            var line = ws.Range(r, 1, r, ColCount).Style;
            line.Font.FontSize = 10;
            line.Font.FontColor = TextDark;
            line.Border.BottomBorder = XLBorderStyleValues.Thin;
            line.Border.BottomBorderColor = Border;

            if (i % 2 == 1)
                ws.Range(r, 1, r, ColCount).Style.Fill.BackgroundColor = Zebra;

            ws.Row(r).Height = 20;
        }
    }

    private void Finalize(IXLWorksheet ws)
    {
        ws.Column(1).Width = 18;
        for (int c = 2; c <= ColCount; c++)
            ws.Column(c).Width = 16;

        foreach (var col in new[] { 1, 4, 9 })
        {
            var range = ws.Range(4, col, 7, col).Style;
            range.Border.RightBorder = XLBorderStyleValues.Thin;
            range.Border.RightBorderColor = Border;
        }

        ws.ShowGridLines = false;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 1);
    }

    private static void SetNumber(IXLCell cell, decimal? value, string format)
    {
        if (value.HasValue)
        {
            cell.Value = (double)value.Value;
            cell.Style.NumberFormat.Format = format;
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
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }
}
