using ClosedXML.Excel;
using DataAnalysis.Application.Features.Reporting.Measures;

namespace DataAnalysis.Infrastructure.Excel;

/// <summary>
/// Karlılık formül simülasyonunun tablosu: üstte ölçü, yayındaki ve simüle edilen
/// formül ile filtreler; altta raporun kırılımında Mevcut / Simülasyon / Fark.
/// Fark Excel formülüdür (oranlarda puan, diğerlerinde yüzde değişim); gruplar
/// ekrandaki gibi iç içe açılıp kapanır.
/// </summary>
public static class MeasureSimulationExcelExport
{
    private static readonly XLColor Navy      = XLColor.FromArgb(15, 31, 60);
    private static readonly XLColor TextMuted = XLColor.FromArgb(148, 163, 184);
    private static readonly XLColor GroupFill = XLColor.FromArgb(236, 253, 245);
    private static readonly XLColor Zebra     = XLColor.FromArgb(248, 250, 252);
    private static readonly XLColor Good      = XLColor.FromArgb(22, 163, 74);
    private static readonly XLColor Bad       = XLColor.FromArgb(220, 38, 38);

    private const string Sheet    = "Simülasyon";
    private const string PuanFmt  = "+0.00\" puan\";-0.00\" puan\";0.00\" puan\"";
    private const string ChangeFmt = "+0.0%;-0.0%;0.0%";
    private const string Blank    = "(Boş)";
    private const int MaxFilterValuesShown = 50;

    public static byte[] Build(MeasureSimulationExcelInput input)
    {
        var sim = input.Simulation;
        var measure = sim.Measure;
        var isPercent = measure.Format == "Percent";
        var decimals = measure.Decimals > 0 ? "." + new string('0', measure.Decimals) : string.Empty;
        var valueFmt = isPercent ? $"0{decimals}%" : $"#,##0{decimals}";
        const int lastCol = 4;

        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet(Sheet);

        var title = ws.Cell(1, 1);
        title.Value = $"Formül simülasyonu — {measure.Name}";
        title.Style.Font.Bold = true;
        title.Style.Font.FontSize = 13;
        title.Style.Font.FontColor = XLColor.White;
        title.Style.Alignment.Indent = 1;
        ws.Range(1, 1, 1, lastCol).Merge().Style.Fill.BackgroundColor = Navy;
        ws.Row(1).Height = 28;

        var sub = ws.Cell(2, 1);
        sub.Value = $"Veri tarihi: {Format(sim.DataDate)}   ·   Oluşturulma: {Format(DateTime.UtcNow)}   ·   Simülasyon kaydedilmez; rapordaki ölçü değişmedi.";
        sub.Style.Font.FontSize = 9;
        sub.Style.Font.FontColor = TextMuted;
        ws.Range(2, 1, 2, lastCol).Merge();

        var row = 4;
        row = Labeled(ws, row, "Yayındaki formül", sim.CurrentFormula, lastCol);
        row = Labeled(ws, row, "Simüle edilen formül", sim.Formula, lastCol);
        if (sim.AlsoAffected.Count > 0)
            row = Labeled(ws, row, "Birlikte değişecek", string.Join(", ", sim.AlsoAffected), lastCol);

        var names = input.Definition.GroupableFields.ToDictionary(f => f.Column, f => f.DisplayName);
        foreach (var f in input.Definition.Filters) names[f.Column] = f.DisplayName;
        foreach (var f in input.Filters.Where(f => f.Values.Count > 0))
        {
            var name = names.GetValueOrDefault(f.Column, f.Column);
            var text = string.Join(", ", f.Values.Take(MaxFilterValuesShown).Select(v => v ?? Blank));
            if (f.Values.Count > MaxFilterValuesShown) text += $" … (+{f.Values.Count - MaxFilterValuesShown:N0} değer daha)";
            row = Labeled(ws, row, f.Exclude ? $"{name} (hariç)" : name, text, lastCol);
        }
        row++;

        var levels = sim.GroupFields;
        var header = row;
        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 1), string.Join(" / ", levels.Select(l => l.DisplayName)));
        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 2), $"Mevcut ({measure.Name})");
        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 3), "Simülasyon");
        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 4), isPercent ? "Fark (puan)" : "Fark (%)");
        row++;
        var first = row;

        void Values(int r, MeasureSimulationNode node)
        {
            if (node.Current is { } c) ws.Cell(r, 2).Value = c;
            if (node.Simulated is { } s) ws.Cell(r, 3).Value = s;
            ws.Cell(r, 2).Style.NumberFormat.Format = valueFmt;
            ws.Cell(r, 3).Style.NumberFormat.Format = valueFmt;
            var diff = ws.Cell(r, 4);
            diff.FormulaA1 = isPercent
                ? $"IF(OR(B{r}=\"\",C{r}=\"\"),\"\",(C{r}-B{r})*100)"
                : $"IFERROR(C{r}/B{r}-1,\"\")";
            diff.Style.NumberFormat.Format = isPercent ? PuanFmt : ChangeFmt;
        }

        void Write(IReadOnlyList<MeasureSimulationNode> nodes, int level)
        {
            foreach (var node in nodes)
            {
                var nodeRow = row++;
                var label = ws.Cell(nodeRow, 1);
                label.Value = node.Key ?? Blank;
                label.Style.Alignment.Indent = level * 2;
                if (node.Key is null) label.Style.Font.Italic = true;
                Values(nodeRow, node);

                if (node.Children is not { Count: > 0 } children)
                {
                    if ((nodeRow - first) % 2 == 1) ws.Range(nodeRow, 1, nodeRow, lastCol).Style.Fill.BackgroundColor = Zebra;
                    continue;
                }

                var group = ws.Range(nodeRow, 1, nodeRow, lastCol);
                group.Style.Font.Bold = true;
                group.Style.Fill.BackgroundColor = level == 0 ? GroupFill : Zebra;
                Write(children, level + 1);
                ws.Rows(nodeRow + 1, row - 1).Group();
            }
        }

        Write(sim.Rows, 0);

        if (sim.Total is { } total)
        {
            ws.Cell(row, 1).Value = "Toplam";
            Values(row, total);
            var range = ws.Range(row, 1, row, lastCol);
            range.Style.Font.Bold = true;
            range.Style.Border.TopBorder = XLBorderStyleValues.Medium;
            range.Style.Border.TopBorderColor = Navy;
            row++;
        }

        // Ölçü artarken kötüleşiyorsa (H/P gibi oranlar) artış kırmızı; tutarlarda yön belirsiz, renk yok.
        if (isPercent && row > first)
        {
            var diffs = ws.Range(first, 4, row - 1, 4);
            diffs.AddConditionalFormat().WhenGreaterThan(0).Font.SetFontColor(Bad);
            diffs.AddConditionalFormat().WhenLessThan(0).Font.SetFontColor(Good);
        }

        ws.Outline.SummaryVLocation = XLOutlineSummaryVLocation.Top;
        ws.Column(1).Width = 26 + 4 * levels.Count;
        for (var c = 2; c <= lastCol; c++) ws.Column(c).Width = 20;
        ws.SheetView.Freeze(header, 1);

        workbook.RecalculateAllFormulas();
        var cached = ExcelFormulaCache.Collect(workbook);
        return ExcelFormulaCache.Write(ExcelBuilder.ToBytes(workbook), cached);
    }

    private static int Labeled(IXLWorksheet ws, int row, string label, string text, int lastCol)
    {
        var l = ws.Cell(row, 1);
        l.Value = label;
        l.Style.Font.Bold = true;
        l.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ws.Cell(row, 2).Value = text;
        var range = ws.Range(row, 2, row, lastCol).Merge();
        range.Style.Alignment.WrapText = true;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ws.Row(row).Height = Math.Min(15 * Math.Ceiling(text.Length / 70.0), 300);
        return row + 1;
    }

    private static string Format(DateTime? utc)
    {
        if (utc is not { } d) return "—";
        var value = DateTime.SpecifyKind(d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : d, DateTimeKind.Utc);
        try
        {
            return $"{TimeZoneInfo.ConvertTimeFromUtc(value, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")):dd.MM.yyyy HH:mm}";
        }
        catch (TimeZoneNotFoundException)
        {
            return $"{value.AddHours(3):dd.MM.yyyy HH:mm}";
        }
    }
}
