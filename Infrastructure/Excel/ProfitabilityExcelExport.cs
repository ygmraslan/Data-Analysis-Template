using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using DataAnalysis.Application.Features.Reporting.Common;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Application.Features.Reporting.Queries.RunReport;

namespace DataAnalysis.Infrastructure.Excel;

/// <summary>
/// Karlılık Raporu Excel'i. Sayfalar:
/// <list type="number">
/// <item><b>Rapor</b>: başlık, veri tarihi, filtreler, seçili yılın özeti ve yıl matrisi.</item>
/// <item><b>Grafik</b>: ekrandaki grafik ayarıyla (sütun ve çizgi ölçüleri, diziliş, yatay eksen) tek grafik.</item>
/// <item><b>Kırılım</b>: ekranda seçilen satır alanları (ör. marka › yıl), ara toplamlı ve
/// iç içe açılıp kapanan gruplar hâlinde.</item>
/// <item><b>Veri</b>: temel toplamlar (tam TL), kullanıcının kendi pivotu için düz tablo.</item>
/// <item><b>Tanımlar</b>: her ölçünün formülü, açıklaması ve sürümü.</item>
/// </list>
/// <para>
/// Sayılar yalnızca Veri sayfasında değer olarak yazılır. Rapor ve Kırılım'daki
/// temel ölçüler Veri'ye bağlı toplam formülleridir; hesaplanan ölçüler de aynı
/// satırdaki hücrelere bağlı gerçek Excel formülleridir. Böylece ara toplam ve
/// Toplam satırları ekrandaki gibi "toplamların oranı" olur ve aktüer her hücrenin
/// nereden geldiğini izleyebilir.
/// </para>
/// </summary>
public class ProfitabilityExcelExport
{
    private static readonly XLColor Navy      = XLColor.FromArgb(15, 31, 60);
    private static readonly XLColor NavyLight = XLColor.FromArgb(30, 52, 88);
    private static readonly XLColor Slate     = XLColor.FromArgb(100, 116, 139);
    private static readonly XLColor Zebra     = XLColor.FromArgb(248, 250, 252);
    private static readonly XLColor YearFill  = XLColor.FromArgb(236, 253, 245);
    private static readonly XLColor TextMuted = XLColor.FromArgb(148, 163, 184);
    private static readonly XLColor Warning   = XLColor.FromArgb(180, 83, 9);
    private static readonly XLColor Good      = XLColor.FromArgb(22, 163, 74);
    private static readonly XLColor Bad       = XLColor.FromArgb(220, 38, 38);

    private const string PuanFmt   = "+0.00\" puan\";-0.00\" puan\";0.00\" puan\"";
    private const string ChangeFmt = "+0.0%;-0.0%;0.0%";
    private const string TlFmt     = "#,##0";
    private const string Blank     = "(Boş)";

    private const string RaporSheet    = "Rapor";
    private const string GrafikSheet   = "Grafik";
    private const string KirilimSheet  = "Kırılım";
    private const string VeriSheet     = "Veri";
    private const string TanimlarSheet = "Tanımlar";

    /// <summary>Özet bloğu: ekrandaki "Nasıl hesaplandı" ayrıştırmasıyla aynı sıra.</summary>
    private static readonly (string Code, string Op, bool UpIsBad)[] Summary =
    [
        ("FREQUENCY", "", true),
        ("SEVERITY", "×", true),
        ("RISK_PREMIUM", "=", true),
        ("AVG_EARNED_PREMIUM", "÷", false),
        ("LOSS_RATIO", "=", true),
    ];

    private const int MaxFilterValuesShown = 50;

    private readonly DateTime _now = ToTurkey(DateTime.UtcNow);

    private ReportView _view = null!;
    private List<ReportMeasureInfo> _measures = null!;
    private List<ReportMeasureInfo> _baseMeasures = null!;
    private Dictionary<int, ReportMeasureInfo> _byId = null!;
    private Dictionary<string, MeasureExpression> _expressions = null!;

    /// <summary>Rapor ve Kırılım'da ölçünün sütunu (1. sütun satır etiketi).</summary>
    private Dictionary<string, int> _column = null!;

    /// <summary>Veri sayfasında temel ölçünün sütunu.</summary>
    private Dictionary<string, int> _veriColumn = null!;

    /// <summary>Satır alanları (ekrandaki sırayla) ve zaman serisi alanı (yıl matrisi).</summary>
    private IReadOnlyList<ReportFieldInfo> _levels = null!;
    private ReportFieldInfo? _series;

    /// <summary>Veri sayfasının anahtar kolonları: satır alanları, gerekirse sonunda yıl.</summary>
    private List<ReportFieldInfo> _keyFields = null!;
    private int _seriesKeyColumn;

    // Ağaçtaki her düğümün Veri sayfasındaki satır aralığı. Veri ağacın sırasıyla
    // yazıldığından her düğümün satırları art arda gelir.
    private readonly Dictionary<ReportViewNode, (int First, int Last)> _range = new(ReferenceEqualityComparer.Instance);
    private int _veriLastRow;

    /// <summary>Kırılım sayfasında ilk seviye düğümlerin satırı (grafiğin yatay ekseni bir satır alanıysa).</summary>
    private readonly Dictionary<ReportViewNode, int> _kirilimRow = new(ReferenceEqualityComparer.Instance);

    public byte[] Build(ReportExcelInput input)
    {
        Prepare(input.View);

        List<ExcelChartSpec> charts = [];

        using (var workbook = new XLWorkbook())
        {
            var rapor    = workbook.AddWorksheet(RaporSheet);
            var grafik   = workbook.AddWorksheet(GrafikSheet);
            var kirilim  = workbook.AddWorksheet(KirilimSheet);
            var veri     = workbook.AddWorksheet(VeriSheet);
            var tanimlar = workbook.AddWorksheet(TanimlarSheet);

            // Veri önce yazılır: diğer sayfalar onun satırlarına bağlanır. Grafik
            // Rapor'daki yıl satırlarına ya da Kırılım'daki ilk seviye satırlarına bağlanır.
            VeriSayfasi(veri);
            var yearRows = RaporSayfasi(rapor, input);
            KirilimSayfasi(kirilim);
            charts = GrafikSayfasi(grafik, yearRows, input.Chart ?? ReportChartOptions.Default);
            TanimlarSayfasi(tanimlar);

            rapor.SetTabActive();

            // Formüllerin değerleri dosyaya da yazılır; Korumalı Görünüm ve
            // önizlemeler formülü hesaplamadan gösterir (bkz. ExcelFormulaCache).
            workbook.RecalculateAllFormulas();
            var values = ExcelFormulaCache.Collect(workbook);

            var bytes = ExcelChartInjector.Add(ExcelBuilder.ToBytes(workbook), charts);
            return ExcelFormulaCache.Write(bytes, values);
        }
    }

    private void Prepare(ReportView view)
    {
        _view = view;
        _levels = view.GroupFields;
        _series = view.SeriesField;

        _keyFields = [.. _levels];
        if (_series is not null && _levels.All(f => f.Column != _series.Column))
            _keyFields.Add(_series);
        _seriesKeyColumn = _series is null ? 0 : 1 + _keyFields.FindIndex(f => f.Column == _series.Column);

        // Rapordaki ölçüler sütun sırasıyla; ardından yalnız formüllerde geçenler.
        _measures = view.Measures.Where(m => m.InReport).OrderBy(m => m.SortOrder)
            .Concat(view.Measures.Where(m => !m.InReport)
                .OrderBy(m => IsBase(m) ? 0 : 1).ThenBy(m => m.SortOrder).ThenBy(m => m.MeasureId))
            .ToList();

        _baseMeasures = _measures.Where(IsBase).ToList();
        _byId = _measures.ToDictionary(m => m.MeasureId);
        _expressions = _measures.Where(m => !IsBase(m))
            .ToDictionary(m => m.Code, m => MeasureExpression.Parse(m.Expression!));

        _column = _measures.Select((m, i) => (m.Code, Col: 2 + i)).ToDictionary(x => x.Code, x => x.Col);

        _veriColumn = _baseMeasures.Select((m, i) => (m.Code, Col: _keyFields.Count + 1 + i))
            .ToDictionary(x => x.Code, x => x.Col);
    }

    // ----------------------------------------------------------------- Rapor

    /// <summary>Rapor sayfasını yazar; matristeki yıl satırlarını döner (grafik onlara bağlanır).</summary>
    private List<int> RaporSayfasi(IXLWorksheet ws, ReportExcelInput input)
    {
        var lastCol = 1 + _measures.Count;

        var subtitle = $"Veri tarihi: {Format(_view.DataDate)}   ·   Oluşturulma: {_now:dd.MM.yyyy HH:mm}";
        if (_view.Source == ReportResultSource.StaleWhileLoading)
            subtitle += "   ·   Kaynak veri yükleniyordu; bu tarihli önceki sonuç kullanıldı.";
        Title(ws, "Karlılık Raporu — Teknik sonuç", subtitle, lastCol);

        var row = 4;
        row = FilterBlock(ws, row, input, lastCol) + 1;

        if (_series is null)
        {
            Muted(ws.Cell(row, 1), "Bu raporda zaman alanı yok; satır kırılımı Kırılım sayfasındadır.");
            ws.Column(1).Width = 30;
            return [];
        }

        // Özet bloğu matristen önce gelir ama matrise bağlanır; yeri önceden ayrılır.
        var rows = _view.Series;
        var selected = PickYear(rows, input.SelectedYear);
        var previous = selected is { } s && int.TryParse(rows[s].Key, out var y)
            ? IndexOf(rows, (y - 1).ToString(CultureInfo.InvariantCulture))
            : null;
        var summaryCodes = Summary.Where(x => _column.ContainsKey(x.Code)).ToList();
        var summaryStart = row;
        var summaryHeight = selected is null || summaryCodes.Count == 0
            ? 0
            : 2 + summaryCodes.Count + 1 + (IsImmature(rows[selected.Value].Key) ? 1 : 0);
        row += summaryHeight + (summaryHeight > 0 ? 1 : 0);

        // Matris
        SectionTitle(ws, row++, $"{_series.DisplayName} bazında", lastCol);
        var inReport = _measures.Count(m => m.InReport);
        if (inReport < _measures.Count)
        {
            Band(ws, row, 2, 1 + inReport, "RAPOR ÖLÇÜLERİ", Navy);
            Band(ws, row, 2 + inReport, lastCol, "FORMÜLLERDE KULLANILAN", Slate);
            row++;
        }
        MeasureHeader(ws, row++, _series.DisplayName);

        // Yıl satırları Veri'deki yıl kolonuna göre toplanır (SUMIF): satır alanları
        // yıl değilse bir yılın satırları Veri'de art arda gelmez.
        var yearRows = new List<int>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var criteria = SumIfCriteria(rows[i].Key, _series);
            ws.Cell(row, 1).Value = YearLabel(rows[i].Key);
            if (IsImmature(rows[i].Key))
                ws.Cell(row, 1).Style.Font.FontColor = Warning;

            MeasureCells(ws, row, m => _veriLastRow < 2
                ? "0"
                : $"SUMIF({VeriKeyRange(_seriesKeyColumn)},{criteria},{VeriRange(m, 2, _veriLastRow)})");

            if (i % 2 == 1)
                ws.Range(row, 1, row, lastCol).Style.Fill.BackgroundColor = Zebra;
            yearRows.Add(row++);
        }

        var totalRow = row;
        ws.Cell(totalRow, 1).Value = "Toplam";
        MeasureCells(ws, totalRow, m =>
            yearRows.Count == 0 ? "0" : $"SUM({Col(_column[m.Code])}{yearRows[0]}:{Col(_column[m.Code])}{yearRows[^1]})");
        TotalStyle(ws.Range(totalRow, 1, totalRow, lastCol));

        if (yearRows.Count > 0)
            DangerRules(ws, yearRows[0], totalRow);

        if (summaryHeight > 0)
            SummaryBlock(ws, summaryStart, rows, selected!.Value, previous, yearRows, summaryCodes);

        ws.Column(1).Width = 30;
        for (var c = 2; c <= Math.Max(lastCol, 5); c++) ws.Column(c).Width = 17;
        ws.SheetView.FreezeColumns(1);

        return yearRows;
    }

    private int FilterBlock(IXLWorksheet ws, int row, ReportExcelInput input, int lastCol)
    {
        SectionTitle(ws, row++, "Filtreler", lastCol);

        // Yıl seçimi gibi rapor filtresi olmayan ama filtrelenebilen alanlar da adıyla yazılır.
        var names = input.Definition.GroupableFields.ToDictionary(f => f.Column, f => f.DisplayName);
        foreach (var f in input.Definition.Filters)
            names[f.Column] = f.DisplayName;
        var filters = input.Filters.Where(f => f.Values.Count > 0).ToList();

        if (filters.Count == 0)
        {
            Muted(ws.Cell(row, 1), "Filtre yok");
            return row + 1;
        }

        foreach (var f in filters)
        {
            var name = names.GetValueOrDefault(f.Column, f.Column);
            var label = ws.Cell(row, 1);
            label.Value = f.Exclude ? $"{name} (hariç)" : name;
            label.Style.Font.Bold = true;
            if (f.Exclude) label.Style.Font.FontColor = Bad;

            var shown = f.Values.Take(MaxFilterValuesShown).Select(v => v ?? Blank);
            var text = string.Join(", ", shown);
            if (f.Values.Count > MaxFilterValuesShown)
                text += $" … (+{f.Values.Count - MaxFilterValuesShown:N0} değer daha)";

            var value = ws.Cell(row, 2);
            value.Value = text;
            var range = ws.Range(row, 2, row, Math.Max(lastCol, 5));
            range.Merge();
            range.Style.Alignment.WrapText = true;
            range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            label.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            // Birleşik hücrede metin satır yüksekliğini kendiliğinden büyütmez.
            ws.Row(row).Height = Math.Min(15 * Math.Ceiling(text.Length / 110.0), 400);
            row++;
        }

        return row;
    }

    private void SummaryBlock(
        IXLWorksheet ws, int row, IReadOnlyList<ReportViewNode> rows, int selected, int? previous,
        List<int> yearRows, List<(string Code, string Op, bool UpIsBad)> codes)
    {
        var year = rows[selected].Key!;
        var compare = previous is not null;
        var prevYear = compare ? rows[previous!.Value].Key! : null;

        SectionTitle(ws, row++, compare ? $"{year} özeti ({prevYear} ile kıyas)" : $"{year} özeti", 5);

        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 1), "Gösterge");
        if (compare)
        {
            ExcelBuilder.WriteColumnHeader(ws.Cell(row, 2), prevYear!);
            ExcelBuilder.WriteColumnHeader(ws.Cell(row, 3), year);
            ExcelBuilder.WriteColumnHeader(ws.Cell(row, 4), "Değişim");
        }
        else
        {
            ExcelBuilder.WriteColumnHeader(ws.Cell(row, 2), year);
        }
        row++;

        foreach (var (code, op, upIsBad) in codes)
        {
            var m = _measures.First(x => x.Code == code);
            var col = Col(_column[code]);
            var cur = $"{col}{yearRows[selected]}";

            var name = ws.Cell(row, 1);
            name.Value = string.IsNullOrEmpty(op) ? $"   {m.Name}" : $"{op} {m.Name}";
            if (op == "=")
            {
                ws.Range(row, 1, row, compare ? 4 : 2).Style.Font.Bold = true;
                ws.Range(row, 1, row, compare ? 4 : 2).Style.Border.TopBorder = XLBorderStyleValues.Thin;
                ws.Range(row, 1, row, compare ? 4 : 2).Style.Border.TopBorderColor = TextMuted;
            }

            if (compare)
            {
                var prev = $"{col}{yearRows[previous!.Value]}";
                Linked(ws.Cell(row, 2), prev, Number(m));
                Linked(ws.Cell(row, 3), cur, Number(m));

                var change = ws.Cell(row, 4);
                var isPercent = m.Format == "Percent";
                change.FormulaA1 = isPercent
                    ? $"IFERROR(({cur}-{prev})*100,\"\")"
                    : $"IFERROR({cur}/{prev}-1,\"\")";
                change.Style.NumberFormat.Format = isPercent ? PuanFmt : ChangeFmt;
                change.Style.Font.Bold = true;
                change.AddConditionalFormat().WhenGreaterThan(0).Font.SetFontColor(upIsBad ? Bad : Good);
                change.AddConditionalFormat().WhenLessThan(0).Font.SetFontColor(upIsBad ? Good : Bad);
            }
            else
            {
                Linked(ws.Cell(row, 2), cur, Number(m));
            }
            row++;
        }

        Note(ws, row++, "Hasar/Prim = Risk primi ÷ Ortalama kazanılmış prim;  Risk primi = Frekans × Ortalama hasar.", 5);

        if (IsImmature(year))
        {
            var text = $"{year} henüz tamamlanmadı: yılın kalan aylarının primi ve gelişecek hasarlar yansımadığı için değerler kesinleşmemiştir.";
            if (compare) text += $" {prevYear} ile kıyas, tam bir yılla kısmi bir yılı karşılaştırır.";
            var cell = Note(ws, row, text, 8);
            cell.Style.Font.FontColor = Warning;
        }
    }

    // ---------------------------------------------------------------- Grafik

    /// <summary>Grafikteki bir seri: adı, biçimi ve bir kategori satırından değerinin formülü.</summary>
    private sealed record ChartSeries(string Name, string Format, bool Percent, Func<Func<string, string>, string> Formula);

    /// <summary>Grafiğin bir kategorisi (yıl ya da marka): etiket formülü ve ölçü hücresinin adresi.</summary>
    private sealed record ChartCategory(string Label, Func<string, string> Cell);

    private static readonly Dictionary<string, string> ChartTypeNames = new()
    {
        [ReportChartOptions.Combo]   = "Sütun + çizgi",
        [ReportChartOptions.Bar]     = "Sütun",
        [ReportChartOptions.Stacked] = "Üst üste sütun",
        [ReportChartOptions.Line]    = "Çizgi",
    };

    /// <summary>
    /// Ekrandaki ayarla tek grafik: seçilen ölçüler sütun ve çizgi olarak, oranlar sağ
    /// eksende. Yatay eksen poliçe yılıysa Rapor'daki yıl matrisine, bir satır alanıysa
    /// Kırılım'daki ilk seviye satırlarına (kazanılmış prime göre en büyük 10) bağlanır.
    /// </summary>
    private List<ExcelChartSpec> GrafikSayfasi(IXLWorksheet ws, List<int> yearRows, ReportChartOptions options)
    {
        Title(ws, "Grafik", $"Veri tarihi: {Format(_view.DataDate)}", 16);

        var charts = new List<ExcelChartSpec>();
        var row = 4;

        var type = ChartTypeNames.ContainsKey(options.Type) ? options.Type : ReportChartOptions.Combo;
        var bars = options.Bars.Select(ResolveSeries).OfType<ChartSeries>().ToList();
        var lines = options.Lines.Select(ResolveSeries).OfType<ChartSeries>().ToList();
        // Üst üste sütunlarla çizgi birlikte olabilir; "Sütun" türünde çizgi yoktur.
        if (type == ReportChartOptions.Bar) lines = [];

        // Yatay eksen: ilk satır alanı (zaman alanı değilse), yoksa poliçe yılı.
        var field = _levels.Count > 0 && options.XColumn == _levels[0].Column && _levels[0].Column != _series?.Column
            ? _levels[0]
            : null;
        var axisName = field?.DisplayName ?? _series?.DisplayName ?? "";

        List<ChartCategory> categories;
        if (field is not null)
        {
            string Kirilim(string code, int r) => $"'{KirilimSheet}'!{Col(_column[code])}{r}";
            categories = TopNodes(_view.Rows)
                .Select(n => _kirilimRow[n])
                .Select(r => new ChartCategory($"'{KirilimSheet}'!A{r}", code => Kirilim(code, r)))
                .ToList();
        }
        else
        {
            string Rapor(string code, int r) => $"'{RaporSheet}'!{Col(_column[code])}{r}";
            categories = yearRows
                .Select(r => new ChartCategory($"'{RaporSheet}'!A{r}", code => Rapor(code, r)))
                .ToList();
        }

        // Ayarın okunur özeti: dosyaya bakan, grafiğin neyi kıyasladığını görür.
        var setting = $"{ChartTypeNames[type]}  ·  Yatay eksen: {axisName}"
            + (field is not null ? $" (kazanılmış prime göre ilk {ReportChartOptions.TopCount})" : "")
            + (type == ReportChartOptions.Line
                ? (bars.Count + lines.Count > 0 ? $"  ·  Çizgiler: {string.Join(", ", bars.Concat(lines).Select(s => s.Name))}" : "")
                : (bars.Count > 0 ? $"  ·  Sütunlar: {string.Join(", ", bars.Select(s => s.Name))}" : "")
                  + (lines.Count > 0 ? $"  ·  Çizgi: {string.Join(", ", lines.Select(s => s.Name))}" : ""));
        Note(ws, row++, setting, 16).Style.Font.FontColor = Slate;
        row++;

        if (categories.Count == 0)
        {
            Muted(ws.Cell(row, 1), "Grafik için veri yok.");
            return charts;
        }
        if (bars.Count + lines.Count == 0)
        {
            Muted(ws.Cell(row, 1), "Grafikte gösterilecek ölçü seçilmemiş.");
            return charts;
        }

        var series = bars.Concat(lines).ToList();
        // Ekrandaki gibi: sütunlar (tutar, adet) üstte, çizgiler (oranlar) altında ayrı
        // grafikte. "Çizgi" türünde hepsi tek çizgi grafiğindedir.
        List<ChartPanel> panels = type == ReportChartOptions.Line
            ? [new ChartPanel(0, series.Count, series.Select(s => new ExcelSeriesStyle(true, false)).ToList(), false)]
            : [
                .. bars.Count > 0
                    ? [new ChartPanel(0, bars.Count, bars.Select(_ => new ExcelSeriesStyle(false, false)).ToList(),
                        type == ReportChartOptions.Stacked)]
                    : Array.Empty<ChartPanel>(),
                .. lines.Count > 0
                    ? [new ChartPanel(bars.Count, lines.Count, lines.Select(_ => new ExcelSeriesStyle(true, false)).ToList(), false)]
                    : Array.Empty<ChartPanel>(),
            ];

        ChartBlock(ws, charts, row, axisName, categories, series, panels);

        ws.Column(1).Width = 24;
        for (var c = 2; c <= 1 + series.Count; c++) ws.Column(c).Width = 18;
        return charts;
    }

    /// <summary>Ölçü kodundan grafik serisi; bilinmeyen kod null (yok sayılır).</summary>
    private ChartSeries? ResolveSeries(string code)
    {
        if (code == ReportChartOptions.ClaimsTotal)
        {
            return _column.ContainsKey("PAID_LOSS") && _column.ContainsKey("OUTSTANDING_LOSS")
                ? new ChartSeries("Hasar (ödenen + muallak)", TlFmt, false,
                    cell => $"{cell("PAID_LOSS")}+{cell("OUTSTANDING_LOSS")}")
                : null;
        }

        var m = _measures.FirstOrDefault(x => x.Code == code);
        return m is null ? null : new ChartSeries(m.Name, Number(m), m.Format == "Percent", cell => cell(code));
    }

    /// <summary>İlk seviye düğümlerden kazanılmış primi en büyük olanlar, büyükten küçüğe.</summary>
    private static List<ReportViewNode> TopNodes(IReadOnlyList<ReportViewNode> nodes) =>
        nodes.OrderByDescending(n => n.Values.GetValueOrDefault("EARNED_PREMIUM") ?? decimal.MinValue)
            .Take(ReportChartOptions.TopCount)
            .ToList();

    /// <summary>
    /// Grafiğin verisini soldaki sütunlara kaynak sayfaya bağlı formüllerle yazar,
    /// grafiği sağına yerleştirir. Kaynaktaki değer değişirse grafik de değişir.
    /// </summary>
    private static void ChartBlock(
        IXLWorksheet ws, List<ExcelChartSpec> charts, int row, string axisName,
        List<ChartCategory> categories, List<ChartSeries> series, List<ChartPanel> panels)
    {
        var header = row;
        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 1), axisName);
        for (var i = 0; i < series.Count; i++)
            ExcelBuilder.WriteColumnHeader(ws.Cell(row, 2 + i), series[i].Name);
        row++;

        var first = row;
        foreach (var category in categories)
        {
            ws.Cell(row, 1).FormulaA1 = category.Label;
            for (var i = 0; i < series.Count; i++)
            {
                ws.Cell(row, 2 + i).FormulaA1 = series[i].Formula(category.Cell);
                ws.Cell(row, 2 + i).Style.NumberFormat.Format = series[i].Format;
            }
            row++;
        }

        // Paneller alt alta: üstte sütunlar, altında çizgiler (aynı yatay eksen).
        var anchorRow = header;
        foreach (var panel in panels)
        {
            var height = panel.Styles.All(x => x.Line) && panels.Count > 1 ? 14 : Math.Max(18, categories.Count + 4);
            charts.Add(new ExcelChartSpec(
                SheetName: GrafikSheet,
                Title: string.Join(", ", series.Skip(panel.Start).Take(panel.Count).Select(s => s.Name)),
                HeaderRow: header,
                FirstDataRow: first,
                LastDataRow: row - 1,
                CategoryColumn: 1,
                FirstValueColumn: 2 + panel.Start,
                ValueColumnCount: panel.Count,
                Kind: ExcelChartKind.Bar,
                AnchorColumn: 3 + series.Count,
                AnchorRow: anchorRow,
                WidthColumns: 12,
                HeightRows: height,
                Series: panel.Styles,
                Stacked: panel.Stacked));
            anchorRow += height + 1;
        }
    }

    /// <summary>Grafik sayfasındaki bir grafik: veri sütunlarından hangileri, nasıl çizilir.</summary>
    private sealed record ChartPanel(int Start, int Count, List<ExcelSeriesStyle> Styles, bool Stacked);

    // --------------------------------------------------------------- Kırılım

    private void KirilimSayfasi(IXLWorksheet ws)
    {
        var lastCol = 1 + _measures.Count;
        var names = _levels.Select(f => f.DisplayName).ToList();

        if (_levels.Count == 0 || (_levels.Count == 1 && _levels[0].Column == _series?.Column))
        {
            Title(ws, "Kırılım", $"Veri tarihi: {Format(_view.DataDate)}", 8);
            Muted(ws.Cell(4, 1),
                $"Satır alanı olarak yalnız {_series?.DisplayName ?? "zaman alanı"} seçili; bu kırılım Rapor sayfasındaki matristir. "
                + "Ekrandaki matristen satır alanı ekleyip yeniden indirin.");
            ws.Range(4, 1, 4, 8).Merge();
            return;
        }

        Title(ws, string.Join(" › ", names),
            $"Veri tarihi: {Format(_view.DataDate)}   ·   Grup satırlarının solundaki −/+ ile alt satırlar kapanıp açılır.",
            lastCol);

        var row = 4;
        MeasureHeader(ws, row++, string.Join(" / ", names));
        var firstDataRow = row;

        void Write(IReadOnlyList<ReportViewNode> nodes, int level)
        {
            var field = _levels[level];
            var isSeries = field.Column == _series?.Column;

            foreach (var node in nodes)
            {
                var (first, last) = _range[node];
                var nodeRow = row++;
                if (level == 0) _kirilimRow[node] = nodeRow;

                var label = ws.Cell(nodeRow, 1);
                label.Value = isSeries ? YearLabel(node.Key) : node.Key ?? Blank;
                label.Style.Alignment.Indent = level * 2;
                if (node.Key is null) label.Style.Font.Italic = true;
                if (isSeries && IsImmature(node.Key)) label.Style.Font.FontColor = Warning;

                MeasureCells(ws, nodeRow, m => first == last ? VeriCell(m, first) : $"SUM({VeriRange(m, first, last)})");

                if (node.Children is not { Count: > 0 } children)
                    continue;

                var groupRange = ws.Range(nodeRow, 1, nodeRow, lastCol);
                groupRange.Style.Font.Bold = true;
                groupRange.Style.Fill.BackgroundColor = level == 0 ? YearFill : Zebra;

                Write(children, level + 1);
                // İç gruplar önce kurulur; dıştaki grup onları da kapsar (Excel'de iç içe −/+).
                ws.Rows(nodeRow + 1, row - 1).Group();
            }
        }

        Write(_view.Rows, 0);

        var totalRow = row;
        ws.Cell(totalRow, 1).Value = "Toplam";
        MeasureCells(ws, totalRow, m => _veriLastRow < 2 ? "0" : $"SUM({VeriRange(m, 2, _veriLastRow)})");
        TotalStyle(ws.Range(totalRow, 1, totalRow, lastCol));

        if (totalRow > firstDataRow)
            DangerRules(ws, firstDataRow, totalRow);

        ws.Outline.SummaryVLocation = XLOutlineSummaryVLocation.Top;
        ws.Column(1).Width = 24 + 4 * _levels.Count;
        for (var c = 2; c <= lastCol; c++) ws.Column(c).Width = 17;
        ws.SheetView.Freeze(4, 1);
    }

    // ------------------------------------------------------------------ Veri

    /// <summary>
    /// Düz tablo: her satır satır alanlarının bir birleşimi (yıl satır alanlarında
    /// yoksa yıl kolonu da eklenir), temel toplamlar tam TL. Tek başlık satırı ve
    /// boşluksuz blok; kullanıcı kendi pivotunu kurabilir. Satırlar ekrandaki ağacın
    /// sırasıyla yazılır, böylece her düğümün satırları art arda gelir. Diğer
    /// sayfalardaki bütün sayılar buraya bağlıdır.
    /// </summary>
    private void VeriSayfasi(IXLWorksheet ws)
    {
        var col = 1;
        foreach (var field in _keyFields)
            ExcelBuilder.WriteColumnHeader(ws.Cell(1, col++), field.DisplayName);
        foreach (var m in _baseMeasures)
            ExcelBuilder.WriteColumnHeader(ws.Cell(1, col++), m.Name);
        var lastCol = col - 1;

        var data = _view.Base;
        var valueIndex = _baseMeasures.ToDictionary(
            m => m.Code,
            m => data is null ? -1 : IndexOf(data.MeasureCodes, m.Code));

        var row = 2;

        void Leaf(ReportBaseRow source)
        {
            for (var k = 0; k < _keyFields.Count; k++)
                Key(ws.Cell(row, 1 + k), source.Keys[k], _keyFields[k]);

            foreach (var m in _baseMeasures)
            {
                var cell = ws.Cell(row, _veriColumn[m.Code]);
                cell.Value = valueIndex[m.Code] is var i and >= 0 ? source.Values[i] : 0m;
                cell.Style.NumberFormat.Format = TlFmt;
            }
            row++;
        }

        // Ağacı ekrandaki sırayla dolaşır; her düğüm kendi satırlarını yazar ve aralığını kaydeder.
        void Walk(IReadOnlyList<ReportViewNode> nodes, IEnumerable<ReportBaseRow> rows, int level)
        {
            var byKey = rows.ToLookup(r => r.Keys[level]);
            foreach (var node in nodes)
            {
                var first = row;
                var mine = byKey[node.Key];

                if (node.Children is { Count: > 0 } children)
                    Walk(children, mine, level + 1);
                else if (_series is not null && _keyFields.Count > _levels.Count)
                    foreach (var g in RunReportHandler.GroupOrdered(mine, _keyFields.Count - 1, _series))
                        foreach (var r in g) Leaf(r);
                else
                    foreach (var r in mine) Leaf(r);

                _range[node] = (first, row - 1);
            }
        }

        if (data is not null && _levels.Count > 0)
            Walk(_view.Rows, data.Rows, 0);

        _veriLastRow = row - 1;

        if (_veriLastRow >= 2)
            ws.Range(1, 1, _veriLastRow, lastCol).CreateTable("KarlilikVeri");

        ws.Columns(1, lastCol).AdjustToContents(1, Math.Min(_veriLastRow, 500));
        for (var c = 1; c <= lastCol; c++)
            ws.Column(c).Width = Math.Clamp(ws.Column(c).Width + 2, 12, 40);
        ws.SheetView.FreezeRows(1);
    }

    // -------------------------------------------------------------- Tanımlar

    private void TanimlarSayfasi(IXLWorksheet ws)
    {
        string[] headers = ["Kod", "Ölçü", "Tür", "Formül", "Açıklama", "Biçim", "Sürüm", "Yayın tarihi", "Raporda"];
        Title(ws, "Ölçü tanımları", $"Veri tarihi: {Format(_view.DataDate)}", headers.Length);

        var row = 4;
        for (var i = 0; i < headers.Length; i++)
            ExcelBuilder.WriteColumnHeader(ws.Cell(row, 1 + i), headers[i]);
        row++;

        foreach (var m in _measures)
        {
            ws.Cell(row, 1).Value = m.Code;
            ws.Cell(row, 2).Value = m.Name;
            ws.Cell(row, 3).Value = IsBase(m) ? "Temel" : "Hesaplanan";
            ws.Cell(row, 4).Value = m.DisplayExpression ?? string.Empty;
            ws.Cell(row, 5).Value = m.Description ?? string.Empty;
            ws.Cell(row, 6).Value = m.Format switch
            {
                "Percent" => $"Yüzde ({m.Decimals} ondalık)",
                "Currency" => m.Decimals > 0 ? $"TL ({m.Decimals} ondalık)" : "TL",
                _ => m.Decimals > 0 ? $"Sayı ({m.Decimals} ondalık)" : "Sayı",
            };
            ws.Cell(row, 7).Value = m.VersionNo;
            if (m.PublishedDate is { } published)
            {
                ws.Cell(row, 8).Value = ToTurkey(published);
                ws.Cell(row, 8).Style.NumberFormat.Format = "dd.mm.yyyy";
            }
            ws.Cell(row, 9).Value = m.InReport ? "Evet" : "Hayır (formülde kullanılıyor)";

            var range = ws.Range(row, 1, row, headers.Length);
            range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            ws.Range(row, 4, row, 5).Style.Alignment.WrapText = true;
            if (row % 2 == 0) range.Style.Fill.BackgroundColor = Zebra;
            row++;
        }

        row++;
        string[] notes =
        [
            "Temel ölçüler kaynak tablodaki kolonun seçili filtrelerle toplamıdır; Veri sayfasında tam TL olarak yer alır.",
            "Hesaplanan ölçüler bu toplamlardan hesaplanır. Ara toplam ve Toplam satırlarında oranların ortalaması değil, toplamların oranı kullanılır.",
            "Sıfıra bölme ya da hesaplanamayan değer boş bırakılır; 0 yazmak yanlış bir sonuç gösterirdi.",
            "İçinde bulunulan yıl tamamlanmadığı için o yılın değerleri kesinleşmemiştir (Rapor ve Kırılım'da turuncu).",
        ];
        foreach (var n in notes)
            Note(ws, row++, n, headers.Length);

        ws.Column(1).Width = 24;
        ws.Column(2).Width = 26;
        ws.Column(3).Width = 13;
        ws.Column(4).Width = 48;
        ws.Column(5).Width = 56;
        ws.Column(6).Width = 18;
        ws.Column(7).Width = 8;
        ws.Column(8).Width = 13;
        ws.Column(9).Width = 26;
        ws.SheetView.FreezeRows(4);
    }

    // ------------------------------------------------------------ ölçü hücreleri

    private void MeasureHeader(IXLWorksheet ws, int row, string first)
    {
        ExcelBuilder.WriteColumnHeader(ws.Cell(row, 1), first);
        ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        foreach (var m in _measures)
        {
            var cell = ws.Cell(row, _column[m.Code]);
            ExcelBuilder.WriteColumnHeader(cell, m.Name);
            cell.Style.Alignment.WrapText = true;
            if (!m.InReport) cell.Style.Fill.BackgroundColor = Slate;
        }
        ws.Row(row).Height = 30;
    }

    /// <summary>
    /// Bir satırın bütün ölçü hücreleri: temel ölçüde verilen toplam formülü,
    /// hesaplanan ölçüde aynı satırdaki hücrelere bağlı formül.
    /// </summary>
    private void MeasureCells(IXLWorksheet ws, int row, Func<ReportMeasureInfo, string> baseFormula)
    {
        foreach (var m in _measures)
        {
            var cell = ws.Cell(row, _column[m.Code]);
            cell.FormulaA1 = IsBase(m)
                ? baseFormula(m)
                : $"IFERROR({_expressions[m.Code].ToExcel(id => $"{Col(_column[_byId[id].Code])}{row}")},\"\")";
            cell.Style.NumberFormat.Format = Number(m);
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }
    }

    /// <summary>Renk kuralı olan ölçülerde (Hasar/Prim) eşiği aşan değer kırmızı.</summary>
    private void DangerRules(IXLWorksheet ws, int firstRow, int lastRow)
    {
        foreach (var m in _measures)
        {
            if (DangerAbove(m) is not { } limit) continue;
            var col = _column[m.Code];
            ws.Range(firstRow, col, lastRow, col).AddConditionalFormat()
                .WhenGreaterThan((double)limit)
                .Font.SetFontColor(Bad).Font.SetBold();
        }
    }

    private string VeriCell(ReportMeasureInfo m, int row) => $"'{VeriSheet}'!{Col(_veriColumn[m.Code])}{row}";

    private string VeriRange(ReportMeasureInfo m, int first, int last)
    {
        var c = Col(_veriColumn[m.Code]);
        return $"'{VeriSheet}'!{c}{first}:{c}{last}";
    }

    private string VeriKeyRange(int column) => $"'{VeriSheet}'!${Col(column)}$2:${Col(column)}${_veriLastRow}";

    /// <summary>SUMIF ölçütü: Veri'de sayı olarak yazılan anahtar sayı, diğerleri tırnaklı metin.</summary>
    private static string SumIfCriteria(string? key, ReportFieldInfo field)
    {
        if (key is null)
            return $"\"{Blank}\"";
        if (field.Type == "Number" && decimal.TryParse(key, NumberStyles.Number, CultureInfo.InvariantCulture, out var n))
            return n.ToString(CultureInfo.InvariantCulture);
        return $"\"{key.Replace("\"", "\"\"")}\"";
    }

    private static int IndexOf(IReadOnlyList<string> items, string value)
    {
        for (var i = 0; i < items.Count; i++)
            if (items[i] == value) return i;
        return -1;
    }

    // ------------------------------------------------------------- yardımcılar

    private static bool IsBase(ReportMeasureInfo m) => m.Kind == "Temel";

    private static string Number(ReportMeasureInfo m)
    {
        var decimals = m.Decimals > 0 ? "." + new string('0', m.Decimals) : string.Empty;
        return m.Format == "Percent" ? $"0{decimals}%" : $"#,##0{decimals}";
    }

    private static decimal? DangerAbove(ReportMeasureInfo m) =>
        m.ColorRule is { ValueKind: JsonValueKind.Object } rule
        && rule.TryGetProperty("dangerAbove", out var value)
        && value.TryGetDecimal(out var limit)
            ? limit
            : null;

    private bool IsImmature(string? key) =>
        int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) && year >= _now.Year;

    private string YearLabel(string? key) =>
        key is null ? Blank : IsImmature(key) ? $"{key} (devam ediyor)" : key;

    /// <summary>
    /// Kartlarda seçili yıl; yoksa içinde bulunulan yıl, o da yoksa ondan önceki en son
    /// yıl (ekrandaki kuralla aynı: ileri tarihli poliçelerin yılı özet olarak açılmaz).
    /// </summary>
    private int? PickYear(IReadOnlyList<ReportViewNode> rows, string? selected)
    {
        if (selected is not null && IndexOf(rows, selected) is { } i) return i;
        int? latest = null, fallback = null;
        for (var j = 0; j < rows.Count; j++)
        {
            if (rows[j].Key is not { } key) continue;
            fallback = j;
            if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) && year <= _now.Year)
                latest = j;
        }
        return latest ?? fallback;
    }

    private static int? IndexOf(IReadOnlyList<ReportViewNode> rows, string key)
    {
        for (var i = 0; i < rows.Count; i++)
            if (rows[i].Key == key) return i;
        return null;
    }

    private static void Key(IXLCell cell, string? key, ReportFieldInfo field)
    {
        if (key is null)
            cell.Value = Blank;
        else if (field.Type == "Number" && decimal.TryParse(key, NumberStyles.Number, CultureInfo.InvariantCulture, out var n))
            cell.Value = n;
        else
            cell.Value = key;
    }

    private static void Linked(IXLCell cell, string address, string format)
    {
        cell.FormulaA1 = address;
        cell.Style.NumberFormat.Format = format;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }

    private static string Col(int index) => XLHelper.GetColumnLetterFromNumber(index);

    private string Format(DateTime? utc) => utc is { } d ? $"{ToTurkey(d):dd.MM.yyyy HH:mm}" : "—";

    /// <summary>Sunucu (Docker) UTC'de çalışır; tarihler Türkiye saatiyle yazılır.</summary>
    private static DateTime ToTurkey(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        try
        {
            return TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));
        }
        catch (TimeZoneNotFoundException)
        {
            return utc.AddHours(3);
        }
    }

    private static void Title(IXLWorksheet ws, string text, string subtitle, int lastCol)
    {
        var cell = ws.Cell(1, 1);
        cell.Value = text;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 13;
        cell.Style.Font.FontColor = XLColor.White;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        cell.Style.Alignment.Indent = 1;
        ws.Range(1, 1, 1, lastCol).Style.Fill.BackgroundColor = Navy;
        ws.Range(1, 1, 1, lastCol).Merge();
        ws.Row(1).Height = 28;

        var sub = ws.Cell(2, 1);
        sub.Value = subtitle;
        sub.Style.Font.FontSize = 9;
        sub.Style.Font.FontColor = TextMuted;
        sub.Style.Alignment.Indent = 1;
        ws.Range(2, 1, 2, lastCol).Merge();
    }

    private static void SectionTitle(IXLWorksheet ws, int row, string text, int lastCol)
    {
        var cell = ws.Cell(row, 1);
        cell.Value = text;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 11;
        cell.Style.Font.FontColor = Navy;
        ws.Range(row, 1, row, Math.Max(lastCol, 2)).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        ws.Range(row, 1, row, Math.Max(lastCol, 2)).Style.Border.BottomBorderColor = Navy;
        ws.Row(row).Height = 20;
    }

    private static void Band(IXLWorksheet ws, int row, int first, int last, string text, XLColor color)
    {
        if (last < first) return;
        var range = ws.Range(row, first, row, last);
        range.Merge();
        range.Style.Fill.BackgroundColor = color;
        var cell = ws.Cell(row, first);
        cell.Value = text;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 9;
        cell.Style.Font.FontColor = XLColor.White;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void TotalStyle(IXLRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.Border.TopBorder = XLBorderStyleValues.Medium;
        range.Style.Border.TopBorderColor = Navy;
    }

    private static IXLCell Note(IXLWorksheet ws, int row, string text, int lastCol)
    {
        var cell = ws.Cell(row, 1);
        cell.Value = text;
        cell.Style.Font.FontSize = 9;
        cell.Style.Font.FontColor = Slate;
        ws.Range(row, 1, row, lastCol).Merge();
        return cell;
    }

    private static void Muted(IXLCell cell, string text)
    {
        cell.Value = text;
        cell.Style.Font.Italic = true;
        cell.Style.Font.FontColor = TextMuted;
    }
}
