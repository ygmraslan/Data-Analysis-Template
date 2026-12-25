using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Common;
using DataAnalysis.Application.Features.Conversion.Dtos;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;

public class GetConversionMonthlyHandler
    : IRequestHandler<GetConversionMonthlyQuery, ConversionMonthlyResponse>
{
    private readonly IConversionRepository _repository;

    public GetConversionMonthlyHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConversionMonthlyResponse> Handle(
        GetConversionMonthlyQuery request,
        CancellationToken cancellationToken)
    {
        var bugun   = DateTime.Today;
        var kapanan = ConversionCalendar.EtkinAySayisi(request.Yil, bugun, request.AyaKadar);
        var aralik  = ConversionCalendar.KapananAralik(request.Yil, bugun, request.AyaKadar);

        if (aralik is not { } donem)
            return new ConversionMonthlyResponse
            {
                Yil       = request.Yil,
                KapananAy = 0,
                Uyari     = $"{request.Yil} yılında henüz kapanmış ay yok, rapor oluşturulamıyor.",
            };

        var rows = await _repository.GetMonthlyAsync(
            donem.Start, donem.EndExclusive, request.IptalKodlari, cancellationToken);

        return new ConversionMonthlyResponse
        {
            Yil       = request.Yil,
            KapananAy = kapanan,
            Uyari     = request.AyaKadar is null && kapanan < 12
                ? $"{ConversionCalendar.AyAdi(kapanan + 1)} ayı verileri henüz kapanmadığı için " +
                  $"rapora dahil edilmemiştir. Rapor {ConversionCalendar.AyAdi(kapanan)} ayı sonuna kadardır."
                : null,
            // Veri gelmeyen ay satır üretmez; ay listesi burada tamamlanır ki
            // pivotta boşluk yerine sıfır görünsün ve 12 satır her yıl aynı olsun.
            Aylar = Tamamla(rows, kapanan),
        };
    }

    private static List<ConversionMonthlyRow> Tamamla(List<ConversionMonthlyDto> rows, int kapanan)
    {
        var gelen = rows.ToDictionary(r => (r.AyBaslangic.Month, r.Yontem));
        var yontemler = rows.Select(r => (r.Sira, r.Yontem)).Distinct().OrderBy(x => x.Sira).ToList();

        // Hiç satır dönmediyse yöntem adlarını veriden öğrenemeyiz; sabit sırayla kurarız.
        if (yontemler.Count == 0)
            yontemler = [(1, "Tekil Sayım"), (2, "Gruplanmış")];

        var sonuc = new List<ConversionMonthlyRow>(kapanan * yontemler.Count);

        for (var ay = 1; ay <= kapanan; ay++)
            foreach (var (_, yontem) in yontemler)
                sonuc.Add(gelen.TryGetValue((ay, yontem), out var d)
                    ? Map(ay, yontem, d)
                    : new ConversionMonthlyRow { Ay = ay, AyAdi = ConversionCalendar.AyAdi(ay), Yontem = yontem });

        return sonuc;
    }

    private static ConversionMonthlyRow Map(int ay, string yontem, ConversionMonthlyDto d) => new()
    {
        Ay     = ay,
        AyAdi  = ConversionCalendar.AyAdi(ay),
        Yontem = yontem,

        TeklifAdedi = d.TeklifAdedi,
        PoliceAdedi = d.PoliceAdedi,
        YazilanPrim = d.YazilanPrim,
        TeklifPrimi = d.TeklifPrimi,

        PolicelesmeOrani     = ConversionMetrics.ConversionRate(d.PoliceAdedi, d.TeklifAdedi),
        PoliceOrtPrim        = ConversionMetrics.AveragePolicyPremium(d.YazilanPrim, d.PoliceAdedi),
        TeklifOrtPrim        = ConversionMetrics.AverageQuotePremium(d.TeklifPrimi, d.TeklifAdedi),
        PolicelesmeOraniPrim = ConversionMetrics.PremiumConversionRate(d.YazilanPrim, d.TeklifPrimi),

        PoliceOrtBedel = d.PoliceOrtBedel,
        TeklifOrtBedel = d.TeklifOrtBedel,
    };
}
