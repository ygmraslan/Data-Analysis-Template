using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionTrend;

public class GetConversionTrendHandler
    : IRequestHandler<GetConversionTrendQuery, List<ConversionTrendResponse>>
{
    private readonly IConversionRepository _repository;

    public GetConversionTrendHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ConversionTrendResponse>> Handle(
        GetConversionTrendQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _repository.GetTrendAsync(
            request.StartDate, request.EndDate, request.IptalKodlari, cancellationToken);

        var gunler = rows.ToDictionary(x => x.Tarih.Date);

        // Veri olmayan günler sorgudan hiç dönmez. Atlanırlarsa grafik o günleri
        // yokmuş gibi sıkıştırır ve boşluk görünmez; sıfırla dolduruyoruz.
        var seri = new List<ConversionTrendResponse>();
        for (var gun = request.StartDate.Date; gun < request.EndDate.Date; gun = gun.AddDays(1))
        {
            gunler.TryGetValue(gun, out var v);

            var teklif = v?.TeklifAdedi ?? 0;
            var police = v?.PoliceAdedi ?? 0;

            seri.Add(new ConversionTrendResponse
            {
                Tarih            = gun,
                TeklifAdedi      = teklif,
                PoliceAdedi      = police,
                PolicelesmeOrani = ConversionMetrics.ConversionRate(police, teklif),
            });
        }

        return seri;
    }
}
