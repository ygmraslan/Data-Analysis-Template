using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Reflection;

namespace DataAnalysis.Infrastructure.Pdf;

public abstract class BasePdfReport : IDocument
{
    protected readonly string ProductGroup;
    protected readonly string DateRange;
    protected readonly string ReportTitle;
    protected readonly string FilterSummary;

    private static readonly (float R, float G, float B) HeatLow  = (248, 105, 107);
    private static readonly (float R, float G, float B) HeatMid  = (255, 235, 132);
    private static readonly (float R, float G, float B) HeatHigh = (99,  190, 123);

    // TEMPLATE: put your own logo at Infrastructure/Pdf/Assets/logo.png; without it a text title is shown.
    private static readonly byte[] LogoBytes = LoadLogoFromEmbeddedResource();

    private static byte[] LoadLogoFromEmbeddedResource()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "DataAnalysis.Infrastructure.Pdf.Assets.logo.png";
        
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            // Logo bulunamazsa boş byte array döndür
            return Array.Empty<byte>();
        }
        
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    protected BasePdfReport(string reportTitle, string productGroup, string dateRange, string filterSummary = "")
    {
        ReportTitle  = reportTitle;
        ProductGroup = productGroup;
        DateRange    = dateRange;
        FilterSummary = filterSummary;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title   = $"{ReportTitle} — {ProductGroup}",
        Author  = "Data Analysis",
        Creator = "DataAnalysis Analytics",
    };

    public DocumentSettings GetSettings() => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.MarginHorizontal(20, Unit.Millimetre);
            page.MarginVertical(15, Unit.Millimetre);
            page.DefaultTextStyle(t => t.FontFamily("Arial").FontSize(9).FontColor("#1e293b"));

            page.Header().Element(ComposeHeader);
            page.Content().PaddingTop(16).Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    protected abstract void ComposeContent(IContainer container);

    protected void ComposeHeader(IContainer container)
    {
        container
            .PaddingBottom(10)
            .BorderBottom(1.5f).BorderColor("#0f3460")
            .Row(row =>
            {
                // Sol: Logo (embedded resource'dan)
                if (LogoBytes.Length > 0)
                {
                    row.AutoItem().AlignMiddle().Height(28).Image(LogoBytes).FitHeight();
                }
                else
                {
                    // Logo yoksa text fallback
                    row.AutoItem().Column(col =>
                    {
                        col.Item().Text("Data Analysis").FontSize(15).Bold().FontColor("#0f3460");
                    });
                }

                row.RelativeItem();

                // Sağ: Rapor başlığı ve tarih
                row.AutoItem().AlignRight().Column(col =>
                    {
                        col.Item().Text(ReportTitle).FontSize(13).Bold().FontColor("#1e293b");
                        col.Item().PaddingTop(2).Text($"{ProductGroup} · {DateRange}").FontSize(8).FontColor("#64748b");
                        if (!string.IsNullOrWhiteSpace(FilterSummary))
                            col.Item().PaddingTop(1).Text($"({FilterSummary})").FontSize(7.5f).Italic().FontColor("#94a3b8");
                    });
            });
    }

    protected void ComposeFooter(IContainer container)
    {
        container
            .PaddingTop(10)
            .BorderTop(0.5f).BorderColor("#e2e8f0")
            .PaddingTop(6)
            .Row(row =>
            {
                // Sol: Küçük logo
                if (LogoBytes.Length > 0)
                {
                    row.RelativeItem().AlignMiddle().Height(12).Image(LogoBytes).FitHeight();
                }
                else
                {
                    row.RelativeItem().AlignMiddle()
                        .Text("Data Analysis")
                        .FontSize(7).FontColor("#94a3b8");
                }

                // Orta: Sayfa numarası
                row.RelativeItem().AlignMiddle().AlignCenter().Text(x =>
                {
                    x.Span("Sayfa ").FontSize(7).FontColor("#94a3b8");
                    x.CurrentPageNumber().FontSize(7).FontColor("#94a3b8");
                    x.Span(" / ").FontSize(7).FontColor("#94a3b8");
                    x.TotalPages().FontSize(7).FontColor("#94a3b8");
                });

                // Sağ: Oluşturulma tarihi
                row.RelativeItem().AlignMiddle().AlignRight()
                    .Text($"Oluşturulma: {DateTime.Today:dd.MM.yyyy}")
                    .FontSize(7).FontColor("#94a3b8");
            });
    }

    protected static void SectionLabel(IContainer container, string text)
    {
        container
            .PaddingBottom(8)
            .Text(text)
            .FontSize(7).Bold().FontColor("#64748b").LetterSpacing(0.1f);
    }

    protected static void KpiCard(IContainer container,
        string label, string accentColor,
        string value, string subValue, string weekRange,
        string prevLabel, string prevValue, string prevRange)
    {
        container
            .Border(0.5f).BorderColor("#e2e8f0")
            .BorderTop(2f).BorderColor(accentColor)
            .Padding(11)
            .Column(col =>
            {
                col.Item().Text(label).FontSize(7).Bold().FontColor("#64748b").LetterSpacing(0.05f);
                col.Item().PaddingTop(7).Text(value).FontSize(13).Bold().FontColor("#0f172a");
                col.Item().PaddingTop(1).Text(subValue).FontSize(10).Bold().FontColor("#0f172a");
                col.Item().PaddingTop(3).Text(weekRange).FontSize(7).FontColor("#94a3b8");
                col.Item().PaddingTop(8).BorderTop(0.5f).BorderColor("#f1f5f9").PaddingTop(7).Column(prev =>
                {
                    prev.Item().Text(prevRange).FontSize(7).FontColor("#94a3b8");
                    prev.Item().PaddingTop(2).Text($"{prevLabel} — {prevValue}").FontSize(8).Bold().FontColor("#475569");
                });
            });
    }

    protected static void ChangeKpiCard(IContainer container,
        string label, string accentColor,
        string value, string? subValue, string? subColor, string weekRange,
        string prevLabel, string prevWoW, string prevRange)
    {
        container
            .Border(0.5f).BorderColor("#e2e8f0")
            .BorderTop(2f).BorderColor(accentColor)
            .Padding(11)
            .Column(col =>
            {
                col.Item().Text(label).FontSize(7).Bold().FontColor("#64748b").LetterSpacing(0.05f);
                col.Item().PaddingTop(7).Text(value).FontSize(13).Bold().FontColor("#0f172a");

                if (subValue != null && subColor != null)
                    col.Item().PaddingTop(1).Text(subValue).FontSize(10).Bold().FontColor(subColor);

                col.Item().PaddingTop(3).Text(weekRange).FontSize(7).FontColor("#94a3b8");
                col.Item().PaddingTop(8).BorderTop(0.5f).BorderColor("#f1f5f9").PaddingTop(7).Column(prev =>
                {
                    prev.Item().Text(prevRange).FontSize(7).FontColor("#94a3b8");
                    prev.Item().PaddingTop(2).Text($"{prevLabel} — {prevWoW}").FontSize(8).Bold().FontColor("#475569");
                });
            });
    }

    protected static void HeatmapTable(IContainer container,
        List<string> rows, List<string> weeks,
        Func<string, string, decimal> getValue,
        string rowHeader)
    {
        var lastWeek = weeks.LastOrDefault() ?? "";

        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(2f);
                foreach (var _ in weeks) cols.RelativeColumn();
            });

            table.Header(header =>
            {
                header.Cell().Background("#0f3460").PaddingVertical(5).PaddingHorizontal(6)
                    .Text(rowHeader).FontSize(7).Bold().FontColor("#ffffff");

                foreach (var week in weeks)
                    header.Cell().Background("#0f3460").PaddingVertical(5).PaddingHorizontal(4).AlignCenter()
                        .Text(week).FontSize(7).Bold().FontColor(week == lastWeek ? "#fcd34d" : "#ffffff");
            });

            foreach (var (row, ri) in rows.Select((r, i) => (r, i)))
            {
                var rowVals = weeks.Select(w => getValue(row, w)).Where(v => v > 0).ToList();
                var rowMin  = rowVals.Count > 0 ? rowVals.Min() : 0;
                var rowMax  = rowVals.Count > 0 ? rowVals.Max() : 0;
                var rowBg   = ri % 2 == 0 ? "#ffffff" : "#f8fafc";

                table.Cell().Background(rowBg).BorderBottom(0.5f).BorderColor("#f1f5f9")
                    .PaddingVertical(5).PaddingHorizontal(6)
                    .Text(row).FontSize(8).Bold().FontColor("#1e293b");

                foreach (var week in weeks)
                {
                    var val = getValue(row, week);
                    if (val > 0)
                    {
                        var ratio  = rowMax == rowMin ? 0.5f : (float)((val - rowMin) / (rowMax - rowMin));
                        var bg     = GetHeatColor(ratio);
                        var numStr = ((long)val).ToString("N0", new System.Globalization.CultureInfo("tr-TR"));

                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#f1f5f9")
                            .PaddingVertical(5).PaddingHorizontal(4).AlignCenter()
                            .Text(numStr).FontSize(week == lastWeek ? 8 : 7.5f).FontColor("#1a1a1a");
                    }
                    else
                    {
                        table.Cell().Background(rowBg).BorderBottom(0.5f).BorderColor("#f1f5f9")
                            .PaddingVertical(5).PaddingHorizontal(4).AlignCenter()
                            .Text("—").FontSize(7).FontColor("#94a3b8");
                    }
                }
            }
        });
    }

    protected static string DrawLineChart(
        List<string> regions,
        List<string> weeks,
        Func<string, string, decimal> getValue,
        List<string> colors,
        int width = 750,
        int height = 160)
    {
        const int paddingLeft   = 52;
        const int paddingRight  = 8;
        const int paddingTop    = 10;
        const int paddingBottom = 24;

        var chartW = width  - paddingLeft - paddingRight;
        var chartH = height - paddingTop  - paddingBottom;

        var allVals = regions
            .SelectMany(r => weeks.Select(w => getValue(r, w)))
            .Where(v => v > 0).ToList();

        if (!allVals.Any())
            return $"<svg width='{width}' height='{height}' xmlns='http://www.w3.org/2000/svg'></svg>";

        var minVal = allVals.Min();
        var maxVal = allVals.Max();
        var range  = maxVal - minVal;
        if (range == 0) range = 1;

        double X(int wi) => paddingLeft + wi * (chartW / (double)(weeks.Count - 1));
        double Y(decimal v) => paddingTop + chartH - (double)((v - minVal) / range) * chartH;

        var sb = new System.Text.StringBuilder();
        sb.Append($"<svg width='{width}' height='{height}' xmlns='http://www.w3.org/2000/svg'>");

        for (int i = 0; i <= 3; i++)
        {
            var y   = paddingTop + i * (chartH / 3.0);
            var val = maxVal - (range / 3) * i;
            var label = val >= 1_000_000 ? $"₺{(val / 1_000_000m):F1}M" : $"₺{(val / 1_000m):F0}K";
            sb.Append($"<line x1='{paddingLeft}' y1='{y:F1}' x2='{width - paddingRight}' y2='{y:F1}' stroke='#f1f5f9' stroke-width='0.5'/>");
            sb.Append($"<text x='{paddingLeft - 4}' y='{y + 3:F1}' text-anchor='end' font-size='7' font-family='Arial' fill='#94a3b8'>{label}</text>");
        }

        for (int wi = 0; wi < weeks.Count; wi++)
        {
            var x = X(wi);
            sb.Append($"<text x='{x:F1}' y='{height - 4}' text-anchor='middle' font-size='6.5' font-family='Arial' fill='#94a3b8'>{weeks[wi]}</text>");
        }

        for (int ri = 0; ri < regions.Count; ri++)
        {
            var color  = colors[ri % colors.Count];
            var region = regions[ri];
            var points = new List<string>();
            var dots   = new List<(double x, double y)>();

            for (int wi = 0; wi < weeks.Count; wi++)
            {
                var val = getValue(region, weeks[wi]);
                if (val > 0)
                {
                    var px = X(wi);
                    var py = Y(val);
                    points.Add($"{px:F1},{py:F1}");
                    dots.Add((px, py));
                }
            }

            if (points.Any())
            {
                sb.Append($"<polyline points='{string.Join(" ", points)}' fill='none' stroke='{color}' stroke-width='1.5' stroke-linejoin='round' stroke-linecap='round'/>");
                foreach (var (dx, dy) in dots)
                    sb.Append($"<circle cx='{dx:F1}' cy='{dy:F1}' r='2.5' fill='{color}' stroke='white' stroke-width='1'/>");
            }
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    protected static string GetHeatColor(float ratio)
    {
        float r, g, b;
        if (ratio <= 0.5f)
        {
            var t = ratio * 2;
            r = HeatLow.R + (HeatMid.R - HeatLow.R) * t;
            g = HeatLow.G + (HeatMid.G - HeatLow.G) * t;
            b = HeatLow.B + (HeatMid.B - HeatLow.B) * t;
        }
        else
        {
            var t = (ratio - 0.5f) * 2;
            r = HeatMid.R + (HeatHigh.R - HeatMid.R) * t;
            g = HeatMid.G + (HeatHigh.G - HeatMid.G) * t;
            b = HeatMid.B + (HeatHigh.B - HeatMid.B) * t;
        }
        return $"#{(int)r:X2}{(int)g:X2}{(int)b:X2}";
    }

    protected static string FmtPrm(decimal n)
        => "₺" + n.ToString("N0", new System.Globalization.CultureInfo("tr-TR"));

    protected static string FmtWoW(decimal n)
        => (n > 0 ? "+" : "") + n.ToString("0.##") + "%";

    protected static void HeatmapTableRatio(IContainer container,
        List<string> rows, List<string> weeks,
        Func<string, string, decimal> getValue,
        string rowHeader)
    {
        var lastWeek = weeks.LastOrDefault() ?? "";

        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(2f);
                foreach (var _ in weeks) cols.RelativeColumn();
            });

            table.Header(header =>
            {
                header.Cell().Background("#0f3460").PaddingVertical(5).PaddingHorizontal(6)
                    .Text(rowHeader).FontSize(7).Bold().FontColor("#ffffff");

                foreach (var week in weeks)
                    header.Cell().Background("#0f3460").PaddingVertical(5).PaddingHorizontal(4).AlignCenter()
                        .Text(week).FontSize(7).Bold().FontColor(week == lastWeek ? "#fcd34d" : "#ffffff");
            });

            foreach (var (row, ri) in rows.Select((r, i) => (r, i)))
            {
                var rowVals = weeks.Select(w => getValue(row, w)).Where(v => v > 0).ToList();
                var rowMin  = rowVals.Count > 0 ? rowVals.Min() : 0;
                var rowMax  = rowVals.Count > 0 ? rowVals.Max() : 0;
                var rowBg   = ri % 2 == 0 ? "#ffffff" : "#f8fafc";

                table.Cell().Background(rowBg).BorderBottom(0.5f).BorderColor("#f1f5f9")
                    .PaddingVertical(5).PaddingHorizontal(6)
                    .Text(row).FontSize(8).Bold().FontColor("#1e293b");

                foreach (var week in weeks)
                {
                    var val = getValue(row, week);
                    if (val > 0)
                    {
                        var ratio  = rowMax == rowMin ? 0.5f : (float)((val - rowMin) / (rowMax - rowMin));
                        var bg     = GetHeatColor(ratio);
                        var numStr = $"%{val:F1}";

                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#f1f5f9")
                            .PaddingVertical(5).PaddingHorizontal(4).AlignCenter()
                            .Text(numStr).FontSize(week == lastWeek ? 8 : 7.5f).FontColor("#1a1a1a");
                    }
                    else
                    {
                        table.Cell().Background(rowBg).BorderBottom(0.5f).BorderColor("#f1f5f9")
                            .PaddingVertical(5).PaddingHorizontal(4).AlignCenter()
                            .Text("—").FontSize(7).FontColor("#94a3b8");
                    }
                }
            }
        });
    }

    protected static string GetLastWeekRange()
    {
        var today        = DateTime.Today;
        var daysToMonday = (int)today.DayOfWeek == 0 ? 6 : (int)today.DayOfWeek - 1;
        var lastMon      = today.AddDays(-daysToMonday - 7);
        var lastSun      = lastMon.AddDays(6);
        return $"{lastMon:dd.MM} — {lastSun:dd.MM.yyyy}";
    }

    protected static string GetPrevWeekRange()
    {
        var today        = DateTime.Today;
        var daysToMonday = (int)today.DayOfWeek == 0 ? 6 : (int)today.DayOfWeek - 1;
        var prevMon      = today.AddDays(-daysToMonday - 14);
        var prevSun      = prevMon.AddDays(6);
        return $"{prevMon:dd.MM} — {prevSun:dd.MM.yyyy}";
    }
}
