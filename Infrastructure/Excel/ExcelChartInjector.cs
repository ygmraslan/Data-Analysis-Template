using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using Xdr = DocumentFormat.OpenXml.Drawing.Spreadsheet;

namespace DataAnalysis.Infrastructure.Excel;

public enum ExcelChartKind
{
    /// <summary>Kümelenmiş dikey çubuk — kategoriler arası büyüklük kıyası.</summary>
    Bar,

    /// <summary>Çizgi — zaman içindeki seyir; oran gibi süreklilik taşıyan ölçüler.</summary>
    Line,
}

/// <summary>
/// Bir sayfadaki hazır veri aralığından üretilecek grafiğin tarifi.
/// Satır/sütun numaraları 1 tabanlıdır, Excel'deki gibi.
/// </summary>
public sealed record ExcelChartSpec(
    string SheetName,
    string Title,
    int HeaderRow,
    int FirstDataRow,
    int LastDataRow,
    int CategoryColumn,
    int FirstValueColumn,
    int ValueColumnCount,
    ExcelChartKind Kind,
    int AnchorColumn,
    int AnchorRow,
    int WidthColumns = 9,
    int HeightRows = 16,
    IReadOnlyList<ExcelSeriesStyle>? Series = null,
    bool Stacked = false);

/// <summary>
/// Tek bir serinin çizimi; karma grafik (sütun + çizgi) için. <paramref name="SecondaryAxis"/>
/// seriyi sağ eksene alır (ör. tutarların yanında oran).
/// </summary>
public sealed record ExcelSeriesStyle(bool Line, bool SecondaryAxis);

/// <summary>
/// ClosedXML gömülü grafik üretemez; kütüphanenin böyle bir özelliği yok.
/// Bu sınıf, ClosedXML'in kaydettiği dosyayı açıp altındaki OpenXML SDK ile
/// gerçek grafik parçalarını ekler.
/// <para>
/// Grafikler sayfadaki veri aralığına <b>referansla</b> bağlanır, değerler
/// kopyalanmaz: kullanıcı hücreyi değiştirdiğinde grafik de değişir.
/// </para>
/// </summary>
public static class ExcelChartInjector
{
    /// <summary>Seri renkleri; görme engeli olanlar için de ayrışan mavi–turuncu çifti.</summary>
    private static readonly string[] SeriRenkleri = ["2A78D6", "EB6834", "6B7280", "10B981", "8B5CF6", "D97706", "0891B2"];

    private const uint AnaKategori = 111111, AnaDeger = 222222, IkinciKategori = 333333, IkinciDeger = 444444;

    public static byte[] Add(byte[] workbook, IReadOnlyList<ExcelChartSpec> specs)
    {
        if (specs.Count == 0) return workbook;

        using var stream = new MemoryStream();
        stream.Write(workbook, 0, workbook.Length);
        stream.Position = 0;

        using (var doc = SpreadsheetDocument.Open(stream, isEditable: true))
        {
            foreach (var grup in specs.GroupBy(s => s.SheetName))
            {
                var worksheetPart = Bul(doc, grup.Key);
                if (worksheetPart is null) continue;

                var drawingsPart = DrawingHazirla(worksheetPart);
                var çizim = drawingsPart.WorksheetDrawing;

                foreach (var spec in grup)
                    çizim.Append(Cerceve(drawingsPart, spec, çizim.Elements<Xdr.TwoCellAnchor>().Count() + 1));

                çizim.Save();
            }
        }

        return stream.ToArray();
    }

    private static WorksheetPart? Bul(SpreadsheetDocument doc, string sheetName)
    {
        var sheet = doc.WorkbookPart?.Workbook.Sheets?
            .Elements<DocumentFormat.OpenXml.Spreadsheet.Sheet>()
            .FirstOrDefault(s => s.Name?.Value == sheetName);

        return sheet?.Id?.Value is { } id
            ? (WorksheetPart)doc.WorkbookPart!.GetPartById(id)
            : null;
    }

    private static DrawingsPart DrawingHazirla(WorksheetPart worksheetPart)
    {
        if (worksheetPart.DrawingsPart is { } mevcut)
        {
            mevcut.WorksheetDrawing ??= new Xdr.WorksheetDrawing();
            return mevcut;
        }

        var part = worksheetPart.AddNewPart<DrawingsPart>();
        part.WorksheetDrawing = new Xdr.WorksheetDrawing();

        // Sayfanın kendisi çizim parçasına işaret etmezse Excel grafikleri göstermez.
        var drawing = new DocumentFormat.OpenXml.Spreadsheet.Drawing
        {
            Id = worksheetPart.GetIdOfPart(part),
        };

        // Şema sırası: drawing, ClosedXML'in her sayfaya yazdığı tableParts'tan ve
        // aşağıdakilerden önce gelmeli; sona eklenirse dosya şemaya uymaz.
        var sonraki = worksheetPart.Worksheet.Elements().FirstOrDefault(e => e is
            DocumentFormat.OpenXml.Spreadsheet.LegacyDrawing or
            DocumentFormat.OpenXml.Spreadsheet.LegacyDrawingHeaderFooter or
            DocumentFormat.OpenXml.Spreadsheet.Picture or
            DocumentFormat.OpenXml.Spreadsheet.OleObjects or
            DocumentFormat.OpenXml.Spreadsheet.Controls or
            DocumentFormat.OpenXml.Spreadsheet.WebPublishItems or
            DocumentFormat.OpenXml.Spreadsheet.TableParts or
            DocumentFormat.OpenXml.Spreadsheet.WorksheetExtensionList);

        if (sonraki is null)
            worksheetPart.Worksheet.Append(drawing);
        else
            worksheetPart.Worksheet.InsertBefore(drawing, sonraki);
        worksheetPart.Worksheet.Save();

        return part;
    }

    private static Xdr.TwoCellAnchor Cerceve(DrawingsPart drawingsPart, ExcelChartSpec spec, int sira)
    {
        var chartPart = drawingsPart.AddNewPart<ChartPart>();
        chartPart.ChartSpace = ChartSpace(spec);
        chartPart.ChartSpace.Save();

        return new Xdr.TwoCellAnchor(
            new Xdr.FromMarker(
                new Xdr.ColumnId((spec.AnchorColumn - 1).ToString()),
                new Xdr.ColumnOffset("0"),
                new Xdr.RowId((spec.AnchorRow - 1).ToString()),
                new Xdr.RowOffset("0")),
            new Xdr.ToMarker(
                new Xdr.ColumnId((spec.AnchorColumn - 1 + spec.WidthColumns).ToString()),
                new Xdr.ColumnOffset("0"),
                new Xdr.RowId((spec.AnchorRow - 1 + spec.HeightRows).ToString()),
                new Xdr.RowOffset("0")),
            new Xdr.GraphicFrame(
                new Xdr.NonVisualGraphicFrameProperties(
                    new Xdr.NonVisualDrawingProperties { Id = (uint)(sira + 1), Name = spec.Title },
                    new Xdr.NonVisualGraphicFrameDrawingProperties()),
                new Xdr.Transform(
                    new A.Offset { X = 0, Y = 0 },
                    new A.Extents { Cx = 0, Cy = 0 }),
                new A.Graphic(
                    new A.GraphicData(
                        new C.ChartReference { Id = drawingsPart.GetIdOfPart(chartPart) })
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart" })),
            new Xdr.ClientData());
    }

    private static C.ChartSpace ChartSpace(ExcelChartSpec spec)
    {
        var plotArea = new C.PlotArea(new C.Layout());

        var styles = spec.Series
            ?? Enumerable.Range(0, spec.ValueColumnCount)
                .Select(_ => new ExcelSeriesStyle(spec.Kind == ExcelChartKind.Line, false))
                .ToList();

        // Sağ eksen yalnız solda da seri varsa anlamlıdır; çubuklar hep soldadır.
        var hasPrimary = styles.Any(s => !s.Line || !s.SecondaryAxis);
        bool Secondary(int i) => hasPrimary && styles[i].Line && styles[i].SecondaryAxis;

        var bars = Enumerable.Range(0, styles.Count).Where(i => !styles[i].Line).ToList();
        var lines = Enumerable.Range(0, styles.Count).Where(i => styles[i].Line && !Secondary(i)).ToList();
        var rightLines = Enumerable.Range(0, styles.Count).Where(Secondary).ToList();

        if (bars.Count > 0)
        {
            var bar = new C.BarChart(
                new C.BarDirection { Val = C.BarDirectionValues.Column },
                new C.BarGrouping { Val = spec.Stacked ? C.BarGroupingValues.Stacked : C.BarGroupingValues.Clustered },
                new C.VaryColors { Val = false });

            foreach (var i in bars)
                bar.Append(BarSeri(spec, i));

            bar.Append(new C.GapWidth { Val = 60 });
            bar.Append(new C.Overlap { Val = (sbyte)(spec.Stacked ? 100 : -10) });
            bar.Append(new C.AxisId { Val = AnaKategori });
            bar.Append(new C.AxisId { Val = AnaDeger });
            plotArea.Append(bar);
        }

        if (lines.Count > 0)
            plotArea.Append(LineGrubu(spec, lines, AnaKategori, AnaDeger));
        if (rightLines.Count > 0)
            plotArea.Append(LineGrubu(spec, rightLines, IkinciKategori, IkinciDeger));

        plotArea.Append(KategoriEkseni(AnaKategori, AnaDeger, delete: false));
        plotArea.Append(DegerEkseni(AnaDeger, AnaKategori, right: false));
        if (rightLines.Count > 0)
        {
            plotArea.Append(KategoriEkseni(IkinciKategori, IkinciDeger, delete: true));
            plotArea.Append(DegerEkseni(IkinciDeger, IkinciKategori, right: true));
        }

        return new C.ChartSpace(
            new C.EditingLanguage { Val = "tr-TR" },
            new C.Chart(
                Baslik(spec.Title),
                new C.AutoTitleDeleted { Val = false },
                plotArea,
                // İki seri var; hangisinin hangi yıl olduğu göstergesiz anlaşılmaz.
                new C.Legend(
                    new C.LegendPosition { Val = C.LegendPositionValues.Bottom },
                    new C.Overlay { Val = false }),
                new C.PlotVisibleOnly { Val = true },
                // Boş hücre sıfır olarak çizilirse veri yokluğu "düşüş" gibi okunur.
                new C.DisplayBlanksAs { Val = C.DisplayBlanksAsValues.Gap }));
    }

    private static C.Title Baslik(string metin) =>
        new(
            new C.ChartText(
                new C.RichText(
                    new A.BodyProperties(),
                    new A.ListStyle(),
                    new A.Paragraph(
                        new A.ParagraphProperties(
                            new A.DefaultRunProperties { FontSize = 1200, Bold = true }),
                        new A.Run(
                            new A.RunProperties { Language = "tr-TR", FontSize = 1200, Bold = true },
                            new A.Text(metin))))),
            new C.Overlay { Val = false });

    private static C.BarChartSeries BarSeri(ExcelChartSpec spec, int sira) =>
        new(
            new C.Index { Val = (uint)sira },
            new C.Order { Val = (uint)sira },
            SeriAdi(spec, sira),
            Renk(sira),
            Kategoriler(spec),
            Degerler(spec, sira));

    private static C.LineChartSeries LineSeri(ExcelChartSpec spec, int sira) =>
        new(
            new C.Index { Val = (uint)sira },
            new C.Order { Val = (uint)sira },
            SeriAdi(spec, sira),
            CizgiRenk(sira),
            new C.Marker(new C.Symbol { Val = C.MarkerStyleValues.Circle }, new C.Size { Val = 6 }),
            Kategoriler(spec),
            Degerler(spec, sira),
            new C.Smooth { Val = false });

    private static C.ChartShapeProperties Renk(int sira) =>
        new(new A.SolidFill(new A.RgbColorModelHex { Val = SeriRenkleri[sira % SeriRenkleri.Length] }));

    private static C.ChartShapeProperties CizgiRenk(int sira) =>
        new(new A.Outline(
            new A.SolidFill(new A.RgbColorModelHex { Val = SeriRenkleri[sira % SeriRenkleri.Length] }))
        { Width = 22225 });

    private static C.SeriesText SeriAdi(ExcelChartSpec spec, int sira) =>
        new(new C.StringReference
        {
            Formula = new C.Formula(
                Hucre(spec.SheetName, spec.HeaderRow, spec.FirstValueColumn + sira)),
        });

    private static C.CategoryAxisData Kategoriler(ExcelChartSpec spec) =>
        new(new C.StringReference
        {
            Formula = new C.Formula(
                Aralik(spec.SheetName, spec.FirstDataRow, spec.LastDataRow, spec.CategoryColumn)),
        });

    private static C.Values Degerler(ExcelChartSpec spec, int sira) =>
        new(new C.NumberReference
        {
            Formula = new C.Formula(
                Aralik(spec.SheetName, spec.FirstDataRow, spec.LastDataRow, spec.FirstValueColumn + sira)),
        });

    private static C.LineChart LineGrubu(ExcelChartSpec spec, IEnumerable<int> series, uint categoryAxis, uint valueAxis)
    {
        var line = new C.LineChart(
            new C.Grouping { Val = C.GroupingValues.Standard },
            new C.VaryColors { Val = false });

        foreach (var i in series)
            line.Append(LineSeri(spec, i));

        line.Append(new C.ShowMarker { Val = true });
        line.Append(new C.AxisId { Val = categoryAxis });
        line.Append(new C.AxisId { Val = valueAxis });
        return line;
    }

    private static C.CategoryAxis KategoriEkseni(uint id, uint crossing, bool delete) =>
        new(
            new C.AxisId { Val = id },
            new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
            new C.Delete { Val = delete },
            new C.AxisPosition { Val = C.AxisPositionValues.Bottom },
            new C.CrossingAxis { Val = crossing });

    private static C.ValueAxis DegerEkseni(uint id, uint crossing, bool right)
    {
        var axis = new C.ValueAxis(
            new C.AxisId { Val = id },
            new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
            new C.Delete { Val = false },
            new C.AxisPosition { Val = right ? C.AxisPositionValues.Right : C.AxisPositionValues.Left });

        // Sağ eksen ızgara çizmez; çizgiler sol eksenin ızgarasıyla karışmasın.
        if (!right)
            axis.Append(new C.MajorGridlines());

        axis.Append(new C.NumberingFormat { FormatCode = "General", SourceLinked = true });
        axis.Append(new C.CrossingAxis { Val = crossing });
        if (right)
            axis.Append(new C.Crosses { Val = C.CrossesValues.Maximum });
        return axis;
    }

    private static string Hucre(string sheet, int row, int col) =>
        $"'{sheet.Replace("'", "''")}'!${Sutun(col)}${row}";

    private static string Aralik(string sheet, int firstRow, int lastRow, int col) =>
        $"'{sheet.Replace("'", "''")}'!${Sutun(col)}${firstRow}:${Sutun(col)}${lastRow}";

    private static string Sutun(int index)
    {
        var ad = string.Empty;
        while (index > 0)
        {
            var kalan = (index - 1) % 26;
            ad = (char)('A' + kalan) + ad;
            index = (index - 1) / 26;
        }
        return ad;
    }
}
