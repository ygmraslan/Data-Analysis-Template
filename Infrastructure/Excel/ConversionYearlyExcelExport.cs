using ClosedXML.Excel;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdownComparison;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionComparison;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;

namespace DataAnalysis.Infrastructure.Excel;

/// <summary>
/// Senelik poliçeleştirme raporu: özet pivot, grafik verisi, kırılımlar ve ham tablo.
/// <para>
/// GRAFİK NOTU: ClosedXML gömülü Excel grafiği üretemez. "Grafikler" sayfası
/// grafiğe hazır, bitişik aralıklar hâlinde veriyi ve hücre içi veri çubuklarını
/// taşır; kullanıcı aralığı seçip grafiği iki tıkla ekleyebilir.
/// </para>
/// </summary>
public class ConversionYearlyExcelExport
{
    private static readonly XLColor Navy      = XLColor.FromArgb(15, 31, 60);
    private static readonly XLColor NavyLight = XLColor.FromArgb(30, 52, 88);
    private static readonly XLColor Zebra     = XLColor.FromArgb(248, 250, 252);
    private static readonly XLColor Border    = XLColor.FromArgb(226, 232, 240);
    private static readonly XLColor TextMuted = XLColor.FromArgb(148, 163, 184);
    private static readonly XLColor Artis     = XLColor.FromArgb(22, 163, 74);
    private static readonly XLColor Azalis    = XLColor.FromArgb(220, 38, 38);
    private static readonly XLColor OncekiRenk = XLColor.FromArgb(42, 120, 214);
    private static readonly XLColor SimdiRenk  = XLColor.FromArgb(235, 104, 52);

    private const string NumFmt  = "#,##0";
    private const string PrmFmt  = "#,##0.00";
    private const string PctFmt  = "0.00\"%\"";
    private const string PuanFmt = "+0.00\" puan\";-0.00\" puan\";0.00\" puan\"";
    private const string DegFmt  = "+0.0\"%\";-0.0\"%\";0.0\"%\"";

    private const string GrafikSayfaAdi = "Grafikler";

    public byte[] Build(
        ConversionComparisonResponse kiyas,
        ConversionBreakdownComparisonResponse kirilim)
    {
        List<ExcelChartSpec> grafikler;

        using (var workbook = new XLWorkbook())
        {
            OzetSayfasi(workbook.AddWorksheet("Senelik Özet"), kiyas);
            grafikler = GrafikSayfasi(workbook.AddWorksheet(GrafikSayfaAdi), kiyas, kirilim);
            KirilimSayfasi(workbook.AddWorksheet("Kırılım"), kirilim);
            VeriSayfasi(workbook.AddWorksheet("Veri"), kiyas);

            // Grafikler kaydedilmiş dosyaya ekleniyor; ClosedXML grafik üretemiyor.
            return ExcelChartInjector.Add(ExcelBuilder.ToBytes(workbook), grafikler);
        }
    }

    // ---------------------------------------------------------------- 1) Özet

    private static readonly (string Baslik, string Bicim)[] Olculer =
    [
        ("Teklif Adedi",      NumFmt),
        ("Poliçe Adedi",      NumFmt),
        ("Poliçeleşme Oranı", PctFmt),
        ("Teklif Primi",      PrmFmt),
        ("Yazılan Prim",      PrmFmt),
        ("Prim Bazlı Oran",   PctFmt),
        ("Poliçe Ort. Prim",  PrmFmt),
        ("Teklif Ort. Prim",  PrmFmt),
        ("Poliçe Ort. Bedel", PrmFmt),
        ("Teklif Ort. Bedel", PrmFmt),
    ];

    private static object?[] Degerler(ConversionMonthlyRow r) =>
    [
        r.TeklifAdedi, r.PoliceAdedi, r.PolicelesmeOrani,
        r.TeklifPrimi, r.YazilanPrim, r.PolicelesmeOraniPrim,
        r.PoliceOrtPrim, r.TeklifOrtPrim, r.PoliceOrtBedel, r.TeklifOrtBedel,
    ];

    private void OzetSayfasi(IXLWorksheet ws, ConversionComparisonResponse k)
    {
        const int kolonSayisi = 1 + 10 + 10 + 4;

        Baslik(ws, $"Poliçeleştirme — Senelik Özet  ({k.OncekiYil} / {k.Yil})", k.Uyari, kolonSayisi);

        var satir = 4;

        foreach (var seri in k.Yontemler)
        {
            BlokBasligi(ws, satir++, seri.Yontem, kolonSayisi);

            Grup(ws, satir, 2, 11, k.OncekiYil.ToString(), OncekiRenk);
            Grup(ws, satir, 12, 21, k.Yil.ToString(), SimdiRenk);
            Grup(ws, satir, 22, 25, "DEĞİŞİM", NavyLight);
            satir++;

            ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 1), "Ay");
            for (var i = 0; i < Olculer.Length; i++)
            {
                ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 2 + i),  Olculer[i].Baslik);
                ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 12 + i), Olculer[i].Baslik);
            }
            ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 22), "Teklif");
            ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 23), "Poliçe");
            ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 24), "Prim");
            ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 25), "Oran Farkı");
            satir++;

            foreach (var ay in seri.Aylar)
                OzetSatiri(ws, satir++, ay, kalin: false);

            OzetSatiri(ws, satir++, seri.Toplam, kalin: true);
            satir += 2;
        }

        ws.Column(1).Width = 12;
        for (var c = 2; c <= kolonSayisi; c++) ws.Column(c).Width = 15;
        ws.SheetView.FreezeRows(3);
        ws.SheetView.FreezeColumns(1);
    }

    private void OzetSatiri(IXLWorksheet ws, int satir, ConversionComparisonRow r, bool kalin)
    {
        ws.Cell(satir, 1).Value = r.AyAdi;

        var onceki = Degerler(r.Onceki);
        var simdi  = Degerler(r.Simdi);

        for (var i = 0; i < Olculer.Length; i++)
        {
            Sayi(ws.Cell(satir, 2 + i),  onceki[i], Olculer[i].Bicim);
            Sayi(ws.Cell(satir, 12 + i), simdi[i],  Olculer[i].Bicim);
        }

        Degisim(ws.Cell(satir, 22), r.TeklifDegisim, DegFmt);
        Degisim(ws.Cell(satir, 23), r.PoliceDegisim, DegFmt);
        Degisim(ws.Cell(satir, 24), r.PrimDegisim,   DegFmt);
        Degisim(ws.Cell(satir, 25), r.OranFarkiPuan, PuanFmt);

        var aralik = ws.Range(satir, 1, satir, 25);
        if (kalin)
        {
            aralik.Style.Font.Bold = true;
            aralik.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            aralik.Style.Border.TopBorderColor = Navy;
        }
        else if (satir % 2 == 0)
        {
            aralik.Style.Fill.BackgroundColor = Zebra;
        }
    }

    // ------------------------------------------------------------ 2) Grafikler

    private List<ExcelChartSpec> GrafikSayfasi(
        IXLWorksheet ws, ConversionComparisonResponse k, ConversionBreakdownComparisonResponse kirilim)
    {
        Baslik(ws, "Grafikler", k.Uyari, 14);

        var grafikler = new List<ExcelChartSpec>();

        // Tek bir yöntem çizilir; iki sayım yöntemini aynı grafiğe koymak
        // okuyanın hangi seriyi gördüğünü belirsizleştirir.
        var seri = k.Yontemler.FirstOrDefault();
        if (seri is null || seri.Aylar.Count == 0)
        {
            VeriYok(ws, 4, "Kapanmış ay bulunmadığı için grafik oluşturulamadı.");
            return grafikler;
        }

        var satir = 4;

        satir = GrafikBloku(ws, grafikler, satir, $"Aylık Poliçe Adedi ({seri.Yontem})",
            [k.OncekiYil.ToString(), k.Yil.ToString()],
            seri.Aylar.Select(a => new object?[] { a.AyAdi, a.Onceki.PoliceAdedi, a.Simdi.PoliceAdedi }),
            NumFmt, ExcelChartKind.Bar);

        satir = GrafikBloku(ws, grafikler, satir, $"Aylık Poliçeleşme Oranı ({seri.Yontem})",
            [k.OncekiYil.ToString(), k.Yil.ToString()],
            seri.Aylar.Select(a => new object?[] { a.AyAdi, a.Onceki.PolicelesmeOrani, a.Simdi.PolicelesmeOrani }),
            PctFmt, ExcelChartKind.Line);

        satir = GrafikBloku(ws, grafikler, satir, $"Aylık Teklif Adedi ({seri.Yontem})",
            [k.OncekiYil.ToString(), k.Yil.ToString()],
            seri.Aylar.Select(a => new object?[] { a.AyAdi, a.Onceki.TeklifAdedi, a.Simdi.TeklifAdedi }),
            NumFmt, ExcelChartKind.Bar);

        foreach (var boyut in kirilim.Boyutlar)
            satir = GrafikBloku(ws, grafikler, satir, $"{boyut.BoyutAdi} Bazında Poliçe Adedi",
                [kirilim.OncekiYil.ToString(), kirilim.Yil.ToString()],
                boyut.Satirlar.Select(r => new object?[] { r.Etiket, r.OncekiPolice, r.SimdiPolice }),
                NumFmt, ExcelChartKind.Bar);

        ws.Column(1).Width = 24;
        ws.Column(2).Width = 14;
        ws.Column(3).Width = 14;

        return grafikler;
    }

    /// <summary>
    /// Grafiğin kaynak verisini soldaki üç sütuna yazar, grafiği de aynı hizada
    /// sağa yerleştirir. Veri referansla bağlanır; hücre değişirse grafik de değişir.
    /// </summary>
    private int GrafikBloku(
        IXLWorksheet ws, List<ExcelChartSpec> grafikler, int satir, string baslik,
        string[] seriAdlari, IEnumerable<object?[]> satirlar, string bicim, ExcelChartKind tur)
    {
        var veri = satirlar.ToList();

        var b = ws.Cell(satir, 1);
        b.Value = baslik;
        b.Style.Font.Bold = true;
        b.Style.Font.FontSize = 11;
        b.Style.Font.FontColor = Navy;
        satir++;

        if (veri.Count == 0)
        {
            VeriYok(ws, satir, "Bu kırılım için veri yok.");
            return satir + 2;
        }

        var baslikSatiri = satir;
        ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 1), "Kategori");
        for (var i = 0; i < seriAdlari.Length; i++)
            ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 2 + i), seriAdlari[i]);
        satir++;

        var ilkVeri = satir;
        foreach (var v in veri)
        {
            ws.Cell(satir, 1).Value = v[0]?.ToString() ?? string.Empty;
            Sayi(ws.Cell(satir, 2), v[1], bicim);
            Sayi(ws.Cell(satir, 3), v[2], bicim);
            satir++;
        }
        var sonVeri = satir - 1;

        grafikler.Add(new ExcelChartSpec(
            SheetName:        GrafikSayfaAdi,
            Title:            baslik,
            HeaderRow:        baslikSatiri,
            FirstDataRow:     ilkVeri,
            LastDataRow:      sonVeri,
            CategoryColumn:   1,
            FirstValueColumn: 2,
            ValueColumnCount: seriAdlari.Length,
            Kind:             tur,
            AnchorColumn:     5,
            AnchorRow:        baslikSatiri,
            HeightRows:       Math.Max(15, veri.Count + 3)));

        // Grafik yüksekliği kadar boşluk bırakılır, aksi hâlde bloklar üst üste biner.
        return Math.Max(satir, baslikSatiri + Math.Max(15, veri.Count + 3)) + 2;
    }

    private static void VeriYok(IXLWorksheet ws, int satir, string metin)
    {
        var cell = ws.Cell(satir, 1);
        cell.Value = metin;
        cell.Style.Font.Italic = true;
        cell.Style.Font.FontColor = TextMuted;
        ws.Range(satir, 1, satir, 3).Merge();
    }

    // -------------------------------------------------------------- 3) Kırılım

    private void KirilimSayfasi(IXLWorksheet ws, ConversionBreakdownComparisonResponse k)
    {
        const int kolonSayisi = 10;

        Baslik(ws, $"Kırılımlar  ({k.OncekiYil} / {k.Yil})", k.Uyari, kolonSayisi);

        var satir = 4;

        foreach (var boyut in k.Boyutlar)
        {
            BlokBasligi(ws, satir++, boyut.BoyutAdi, kolonSayisi);

            Grup(ws, satir, 2, 4, k.OncekiYil.ToString(), OncekiRenk);
            Grup(ws, satir, 5, 7, k.Yil.ToString(), SimdiRenk);
            Grup(ws, satir, 8, 10, "DEĞİŞİM", NavyLight);
            satir++;

            string[] basliklar =
            [
                boyut.BoyutAdi,
                "Teklif", "Poliçe", "Oran",
                "Teklif", "Poliçe", "Oran",
                "Teklif", "Poliçe", "Oran Farkı",
            ];
            for (var i = 0; i < basliklar.Length; i++)
                ExcelBuilder.WriteColumnHeader(ws.Cell(satir, 1 + i), basliklar[i]);
            satir++;

            foreach (var r in boyut.Satirlar)
            {
                ws.Cell(satir, 1).Value = r.Etiket;

                Sayi(ws.Cell(satir, 2), r.OncekiTeklif, NumFmt);
                Sayi(ws.Cell(satir, 3), r.OncekiPolice, NumFmt);
                Sayi(ws.Cell(satir, 4), r.OncekiOran,   PctFmt);

                Sayi(ws.Cell(satir, 5), r.SimdiTeklif, NumFmt);
                Sayi(ws.Cell(satir, 6), r.SimdiPolice, NumFmt);
                Sayi(ws.Cell(satir, 7), r.SimdiOran,   PctFmt);

                Degisim(ws.Cell(satir, 8),  r.TeklifDegisim, DegFmt);
                Degisim(ws.Cell(satir, 9),  r.PoliceDegisim, DegFmt);
                Degisim(ws.Cell(satir, 10), r.OranFarkiPuan, PuanFmt);

                if (r.TekYilda)
                {
                    // Tek yılın ilk 15'inde yer alan etiket: sıfırlar "iş yok" demek değil.
                    ws.Cell(satir, 1).Style.Font.Italic = true;
                    ws.Cell(satir, 1).Style.Font.FontColor = TextMuted;
                }
                else if (satir % 2 == 0)
                {
                    ws.Range(satir, 1, satir, kolonSayisi).Style.Fill.BackgroundColor = Zebra;
                }

                satir++;
            }

            var dipnot = ws.Cell(satir, 1);
            dipnot.Value = "İtalik etiketler yalnızca bir yılın ilk 15 listesinde yer alıyor; "
                         + "diğer yıldaki sıfırlar o yıl iş olmadığı anlamına gelmez.";
            dipnot.Style.Font.FontSize = 8;
            dipnot.Style.Font.FontColor = TextMuted;
            ws.Range(satir, 1, satir, kolonSayisi).Merge();

            satir += 3;
        }

        ws.Column(1).Width = 28;
        for (var c = 2; c <= kolonSayisi; c++) ws.Column(c).Width = 14;
        ws.SheetView.FreezeRows(3);
    }

    // ----------------------------------------------------------------- 4) Veri

    /// <summary>
    /// Düz tablo: her satır bir (yıl, ay, yöntem) birleşimi. Kullanıcının kendi
    /// pivotunu kurabilmesi için tek başlık satırı ve boşluksuz tek blok hâlinde.
    /// </summary>
    private void VeriSayfasi(IXLWorksheet ws, ConversionComparisonResponse k)
    {
        string[] basliklar =
        [
            "Yıl", "Ay No", "Ay", "Yöntem",
            .. Olculer.Select(o => o.Baslik),
        ];

        for (var i = 0; i < basliklar.Length; i++)
            ExcelBuilder.WriteColumnHeader(ws.Cell(1, 1 + i), basliklar[i]);

        var satir = 2;

        foreach (var seri in k.Yontemler)
        foreach (var ay in seri.Aylar)
        foreach (var (yil, veri) in new[] { (k.OncekiYil, ay.Onceki), (k.Yil, ay.Simdi) })
        {
            ws.Cell(satir, 1).Value = yil;
            ws.Cell(satir, 2).Value = ay.Ay;
            ws.Cell(satir, 3).Value = ay.AyAdi;
            ws.Cell(satir, 4).Value = seri.Yontem;

            var degerler = Degerler(veri);
            for (var i = 0; i < Olculer.Length; i++)
                Sayi(ws.Cell(satir, 5 + i), degerler[i], Olculer[i].Bicim);

            satir++;
        }

        if (satir > 2)
            ws.Range(1, 1, satir - 1, basliklar.Length).CreateTable("PolicelestirmeVeri");

        ws.Columns(1, basliklar.Length).AdjustToContents();
        ws.SheetView.FreezeRows(1);
    }

    // -------------------------------------------------------------- yardımcılar

    private void Baslik(IXLWorksheet ws, string metin, string? uyari, int kolonSayisi)
    {
        var cell = ws.Cell(1, 1);
        cell.Value = metin;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 13;
        cell.Style.Font.FontColor = XLColor.White;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        cell.Style.Alignment.Indent = 1;

        ws.Range(1, 1, 1, kolonSayisi).Style.Fill.BackgroundColor = Navy;
        ws.Range(1, 1, 1, kolonSayisi).Merge();
        ws.Row(1).Height = 28;

        var sub = ws.Cell(2, 1);
        sub.Value = string.IsNullOrEmpty(uyari)
            ? $"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}"
            : $"{uyari}   ·   Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}";
        sub.Style.Font.FontSize = 9;
        sub.Style.Font.FontColor = TextMuted;
        sub.Style.Alignment.Indent = 1;
        ws.Range(2, 1, 2, kolonSayisi).Merge();
        ws.Row(2).Height = 16;
    }

    private void BlokBasligi(IXLWorksheet ws, int satir, string metin, int kolonSayisi)
    {
        var cell = ws.Cell(satir, 1);
        cell.Value = metin;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontSize = 11;
        cell.Style.Font.FontColor = Navy;
        ws.Range(satir, 1, satir, kolonSayisi).Merge();
        ws.Row(satir).Height = 20;
    }

    private void Grup(IXLWorksheet ws, int satir, int ilk, int son, string metin, XLColor renk)
    {
        var aralik = ws.Range(satir, ilk, satir, son);
        aralik.Merge();
        aralik.Style.Fill.BackgroundColor = renk;

        var cell = ws.Cell(satir, ilk);
        cell.Value = metin;
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontColor = XLColor.White;
        cell.Style.Font.FontSize = 10;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void Sayi(IXLCell cell, object? deger, string bicim)
    {
        switch (deger)
        {
            case null:
                // Oran hesaplanamadıysa boş bırakılır; 0 yazmak "hiç poliçeleşmedi" der.
                cell.Value = string.Empty;
                return;
            case int i:
                cell.Value = i;
                break;
            case decimal d:
                cell.Value = d;
                break;
            default:
                cell.Value = deger.ToString();
                return;
        }

        cell.Style.NumberFormat.Format = bicim;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        cell.Style.Border.BottomBorderColor = Border;
    }

    private static void Degisim(IXLCell cell, decimal? deger, string bicim)
    {
        Sayi(cell, deger, bicim);
        if (deger is null) return;

        cell.Style.Font.FontColor = deger >= 0 ? Artis : Azalis;
        cell.Style.Font.Bold = true;
    }
}
