using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Features.Conversion.Common;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdown;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdownComparison;

public class GetConversionBreakdownComparisonHandler
    : IRequestHandler<GetConversionBreakdownComparisonQuery, ConversionBreakdownComparisonResponse>
{
    private readonly IMediator _mediator;

    public GetConversionBreakdownComparisonHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<ConversionBreakdownComparisonResponse> Handle(
        GetConversionBreakdownComparisonQuery request,
        CancellationToken cancellationToken)
    {
        var bugun     = DateTime.Today;
        var oncekiYil = request.Yil - 1;
        var kapsanan  = ConversionCalendar.EtkinAySayisi(request.Yil, bugun);

        if (kapsanan == 0)
            return new ConversionBreakdownComparisonResponse
            {
                Yil        = request.Yil,
                OncekiYil  = oncekiYil,
                KapsananAy = 0,
                Uyari      = $"{request.Yil} yılında henüz kapanmış bir ay yok, kırılım oluşturulamıyor.",
            };

        // Her iki yıl da aynı ay sayısına kısılır; aksi hâlde geçmiş yılın
        // 12 aylık hacmi cari yılın 9 ayıyla kıyaslanır.
        var simdi  = ConversionCalendar.KapananAralik(request.Yil, bugun)!.Value;
        var onceki = ConversionCalendar.KapananAralik(oncekiYil, bugun, kapsanan)!.Value;

        var boyutlar = request.Dimensions.Count > 0
            ? request.Dimensions.Distinct().ToList()
            : Enum.GetValues<ConversionDimension>().ToList();

        var gruplar = new List<ConversionBreakdownComparisonGroup>(boyutlar.Count);

        foreach (var boyut in boyutlar)
        {
            // Boyutlar sırayla çekilir: her biri iki ağır sorgu demek, hepsini
            // aynı anda başlatmak veri ambarına gereksiz yük bindirir.
            var oncekiSatirlar = await Getir(boyut, onceki, request, cancellationToken);
            var simdiSatirlar  = await Getir(boyut, simdi,  request, cancellationToken);

            gruplar.Add(new ConversionBreakdownComparisonGroup
            {
                Boyut    = boyut,
                BoyutAdi = BoyutAdi(boyut),
                Satirlar = Birlestir(oncekiSatirlar, simdiSatirlar),
            });
        }

        return new ConversionBreakdownComparisonResponse
        {
            Yil        = request.Yil,
            OncekiYil  = oncekiYil,
            KapsananAy = kapsanan,
            Uyari      = kapsanan < 12
                ? $"Kırılım {request.Yil} ve {oncekiYil} yıllarının Ocak – {ConversionCalendar.AyAdi(kapsanan)} dönemini kapsar."
                : null,
            Boyutlar = gruplar,
        };
    }

    private Task<List<ConversionBreakdownResponse>> Getir(
        ConversionDimension boyut,
        (DateTime Start, DateTime EndExclusive) donem,
        GetConversionBreakdownComparisonQuery request,
        CancellationToken ct) =>
        _mediator.Send(new GetConversionBreakdownQuery
        {
            StartDate    = donem.Start,
            EndDate      = donem.EndExclusive,
            Dimension    = boyut,
            IptalKodlari = request.IptalKodlari,
        }, ct);

    private static List<ConversionBreakdownComparisonRow> Birlestir(
        List<ConversionBreakdownResponse> onceki,
        List<ConversionBreakdownResponse> simdi)
    {
        var o = onceki.ToDictionary(r => r.Etiket, StringComparer.OrdinalIgnoreCase);
        var s = simdi .ToDictionary(r => r.Etiket, StringComparer.OrdinalIgnoreCase);

        // Cari yılın sırası korunur, yalnızca geçmiş yılda görünen etiketler sona eklenir.
        var etiketler = simdi.Select(r => r.Etiket)
            .Concat(onceki.Select(r => r.Etiket).Where(e => !s.ContainsKey(e)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return etiketler.Select(etiket =>
        {
            var a = o.GetValueOrDefault(etiket);
            var b = s.GetValueOrDefault(etiket);

            return new ConversionBreakdownComparisonRow
            {
                Etiket = etiket,

                OncekiTeklif = a?.TeklifAdedi ?? 0,
                OncekiPolice = a?.PoliceAdedi ?? 0,
                OncekiOran   = a?.PolicelesmeOrani,

                SimdiTeklif = b?.TeklifAdedi ?? 0,
                SimdiPolice = b?.PoliceAdedi ?? 0,
                SimdiOran   = b?.PolicelesmeOrani,

                TeklifDegisim = ConversionMetrics.PercentChange(a?.TeklifAdedi ?? 0, b?.TeklifAdedi ?? 0),
                PoliceDegisim = ConversionMetrics.PercentChange(a?.PoliceAdedi ?? 0, b?.PoliceAdedi ?? 0),
                OranFarkiPuan = ConversionMetrics.PointDifference(a?.PolicelesmeOrani, b?.PolicelesmeOrani),

                TekYilda = a is null || b is null,
            };
        }).ToList();
    }

    private static string BoyutAdi(ConversionDimension boyut) => boyut switch
    {
        ConversionDimension.Urun          => "Ürün",
        ConversionDimension.SigortaliYasi => "Sigortalı Yaşı",
        ConversionDimension.Cinsiyet      => "Cinsiyet",
        ConversionDimension.Il            => "İl",
        ConversionDimension.Marka         => "Marka",
        ConversionDimension.AracYasi      => "Araç Yaşı",
        ConversionDimension.Basamak       => "Hasarsızlık Basamağı",
        _ => boyut.ToString(),
    };
}
