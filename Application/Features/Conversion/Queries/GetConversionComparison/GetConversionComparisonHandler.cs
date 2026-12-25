using DataAnalysis.Application.Features.Conversion.Common;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionSummary;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionComparison;

public class GetConversionComparisonHandler
    : IRequestHandler<GetConversionComparisonQuery, ConversionComparisonResponse>
{
    private readonly IMediator _mediator;

    public GetConversionComparisonHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<ConversionComparisonResponse> Handle(
        GetConversionComparisonQuery request,
        CancellationToken cancellationToken)
    {
        var oncekiYil = request.Yil - 1;
        var kapsanan  = ConversionCalendar.EtkinAySayisi(request.Yil, DateTime.Today);

        if (kapsanan == 0)
            return new ConversionComparisonResponse
            {
                Yil        = request.Yil,
                OncekiYil  = oncekiYil,
                KapsananAy = 0,
                Uyari      = $"{request.Yil} yılında henüz kapanmış bir ay yok. " +
                             "Rapor yalnızca tamamlanmış ayları gösterir, bu yüzden henüz oluşturulamıyor.",
            };

        // Geçmiş yıl da cari yılın ay sayısına kısılır; aksi hâlde 12 aylık bir yıl
        // 9 aylık bir yılla karşılaştırılır ve kıyas kendiliğinden anlamsız çıkar.
        var simdiGorev  = Getir(request.Yil, ayaKadar: null,     request, cancellationToken);
        var oncekiGorev = Getir(oncekiYil,   ayaKadar: kapsanan, request, cancellationToken);

        // Yıl toplamı aylık satırlardan toplanamaz: "Gruplanmış" sayımda birden fazla
        // ayda teklif almış müşteri her ayda yeniden sayılır ve toplam şişer
        // Toplam, dönemin tamamı üzerinden ayrıca hesaplanır; böylece paneldeki
        // özet tablosunun aynı aralık için verdiği sayıyla birebir aynı olur.
        var simdiToplamGorev  = Toplam(request.Yil, kapsanan, request, cancellationToken);
        var oncekiToplamGorev = Toplam(oncekiYil,   kapsanan, request, cancellationToken);

        await Task.WhenAll(simdiGorev, oncekiGorev, simdiToplamGorev, oncekiToplamGorev);

        return new ConversionComparisonResponse
        {
            Yil        = request.Yil,
            OncekiYil  = oncekiYil,
            KapsananAy = kapsanan,
            // Tek cümle: ekranda sarı bir şerit olarak duruyor, uzun metin orada okunmuyor.
            Uyari      = kapsanan < 12
                ? $"Kıyaslama yalnızca kapanmış aylar üzerinden yapılır: {request.Yil} ve {oncekiYil} " +
                  $"yıllarının Ocak – {ConversionCalendar.AyAdi(kapsanan)} dönemi."
                : $"Kıyaslama {request.Yil} ve {oncekiYil} yıllarının tamamını kapsar.",
            Yontemler = Birlestir(oncekiGorev.Result, simdiGorev.Result,
                                  oncekiToplamGorev.Result, simdiToplamGorev.Result, kapsanan),
        };
    }

    private Task<ConversionMonthlyResponse> Getir(
        int yil, int? ayaKadar, GetConversionComparisonQuery request, CancellationToken ct) =>
        _mediator.Send(new GetConversionMonthlyQuery
        {
            Yil          = yil,
            AyaKadar     = ayaKadar,
            IptalKodlari = request.IptalKodlari,
        }, ct);

    /// <summary>
    /// Dönemin tamamı için özet; tekilleştirme bütün aralığa uygulanır.
    /// Aylık sorgudan farklı olarak burada ay bölmesi yoktur.
    /// </summary>
    private async Task<List<ConversionSummaryResponse>> Toplam(
        int yil, int kapsanan, GetConversionComparisonQuery request, CancellationToken ct)
    {
        var aralik = ConversionCalendar.KapananAralik(yil, DateTime.Today, kapsanan);
        if (aralik is not { } d)
            return [];

        return await _mediator.Send(new GetConversionSummaryQuery
        {
            StartDate    = d.Start,
            EndDate      = d.EndExclusive,
            IptalKodlari = request.IptalKodlari,
        }, ct);
    }

    private static List<ConversionComparisonSeries> Birlestir(
        ConversionMonthlyResponse onceki, ConversionMonthlyResponse simdi,
        List<ConversionSummaryResponse> oncekiToplam, List<ConversionSummaryResponse> simdiToplam,
        int kapsanan)
    {
        var yontemler = simdi.Aylar.Select(r => r.Yontem)
                                   .Concat(onceki.Aylar.Select(r => r.Yontem))
                                   .Distinct()
                                   .ToList();

        return yontemler.Select(yontem =>
        {
            var o = onceki.Aylar.Where(r => r.Yontem == yontem).ToDictionary(r => r.Ay);
            var s = simdi .Aylar.Where(r => r.Yontem == yontem).ToDictionary(r => r.Ay);

            var aylar = Enumerable.Range(1, kapsanan)
                .Select(ay => Satir(
                    ay,
                    ConversionCalendar.AyAdi(ay),
                    o.GetValueOrDefault(ay) ?? Bos(ay, yontem),
                    s.GetValueOrDefault(ay) ?? Bos(ay, yontem)))
                .ToList();

            return new ConversionComparisonSeries
            {
                Yontem = yontem,
                Aylar  = aylar,
                Toplam = Satir(0, "Toplam",
                    ToplamSatiri(oncekiToplam, yontem, o.Values),
                    ToplamSatiri(simdiToplam,  yontem, s.Values)),
            };
        }).ToList();
    }

    private static ConversionMonthlyRow Bos(int ay, string yontem) =>
        new() { Ay = ay, AyAdi = ConversionCalendar.AyAdi(ay), Yontem = yontem };

    /// <summary>
    /// Toplam satırı: dönemin tamamı üzerinden hesaplanmış özet. Aylık satırların
    /// toplamı değildir ve "Gruplanmış" sayımda ondan küçüktür — bir müşteri birkaç
    /// ayda teklif almışsa her ayda görünür ama dönem genelinde tek sayılır.
    /// <para>
    /// Ortalama bedel özet sorgusundan gelmez (dönem genelinde ayrı hesaplanmaz),
    /// aylık değerlerden adetle ağırlıklandırılarak türetilir.
    /// </para>
    /// </summary>
    private static ConversionMonthlyRow ToplamSatiri(
        List<ConversionSummaryResponse> ozet, string yontem, IEnumerable<ConversionMonthlyRow> aylar)
    {
        var liste = aylar.ToList();
        var o = ozet.FirstOrDefault(x => x.Yontem == yontem);

        if (o is null)
            return new ConversionMonthlyRow { Ay = 0, AyAdi = "Toplam", Yontem = yontem };

        var teklifAdedi = o.TeklifAdedi;
        var policeAdedi = o.PoliceAdedi;
        var yazilanPrim = o.YazilanPrim;
        var teklifPrimi = o.TeklifPrimi;

        return new ConversionMonthlyRow
        {
            Ay     = 0,
            AyAdi  = "Toplam",
            Yontem = yontem,

            TeklifAdedi = teklifAdedi,
            PoliceAdedi = policeAdedi,
            YazilanPrim = yazilanPrim,
            TeklifPrimi = teklifPrimi,

            PolicelesmeOrani     = ConversionMetrics.ConversionRate(policeAdedi, teklifAdedi),
            PoliceOrtPrim        = ConversionMetrics.AveragePolicyPremium(yazilanPrim, policeAdedi),
            TeklifOrtPrim        = ConversionMetrics.AverageQuotePremium(teklifPrimi, teklifAdedi),
            PolicelesmeOraniPrim = ConversionMetrics.PremiumConversionRate(yazilanPrim, teklifPrimi),

            // Ortalama bedel adetle ağırlıklandırılır; aylık ortalamaların
            // düz ortalaması, az poliçeli ayı çok poliçeli ayla eşitler.
            PoliceOrtBedel = o.PoliceOrtBedel ?? Agirlikli(liste, r => r.PoliceOrtBedel, r => r.PoliceAdedi),
            TeklifOrtBedel = o.TeklifOrtBedel ?? Agirlikli(liste, r => r.TeklifOrtBedel, r => r.TeklifAdedi),
        };
    }

    private static decimal? Agirlikli(
        List<ConversionMonthlyRow> aylar,
        Func<ConversionMonthlyRow, decimal?> deger,
        Func<ConversionMonthlyRow, int> agirlik)
    {
        decimal toplam = 0;
        var     adet   = 0;

        foreach (var ay in aylar)
        {
            if (deger(ay) is not { } d) continue;
            var a = agirlik(ay);
            if (a <= 0) continue;

            toplam += d * a;
            adet   += a;
        }

        return adet > 0 ? toplam / adet : null;
    }

    private static ConversionComparisonRow Satir(
        int ay, string ayAdi, ConversionMonthlyRow onceki, ConversionMonthlyRow simdi) => new()
    {
        Ay     = ay,
        AyAdi  = ayAdi,
        Onceki = onceki,
        Simdi  = simdi,

        TeklifDegisim = ConversionMetrics.PercentChange(onceki.TeklifAdedi, simdi.TeklifAdedi),
        PoliceDegisim = ConversionMetrics.PercentChange(onceki.PoliceAdedi, simdi.PoliceAdedi),
        PrimDegisim   = ConversionMetrics.PercentChange(onceki.YazilanPrim, simdi.YazilanPrim),
        OranFarkiPuan = ConversionMetrics.PointDifference(onceki.PolicelesmeOrani, simdi.PolicelesmeOrani),
    };
}
