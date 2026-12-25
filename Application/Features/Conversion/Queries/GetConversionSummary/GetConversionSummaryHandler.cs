using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionSummary;

public class GetConversionSummaryHandler
    : IRequestHandler<GetConversionSummaryQuery, List<ConversionSummaryResponse>>
{
    private readonly IConversionRepository _repository;

    public GetConversionSummaryHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ConversionSummaryResponse>> Handle(
        GetConversionSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _repository.GetSummaryAsync(
            request.StartDate, request.EndDate, request.IptalKodlari, cancellationToken);

        return rows.Select(x => new ConversionSummaryResponse
        {
            Yontem      = x.Yontem,
            TeklifAdedi = x.TeklifAdedi,
            PoliceAdedi = x.PoliceAdedi,
            YazilanPrim = x.YazilanPrim,
            TeklifPrimi = x.TeklifPrimi,

            PolicelesmeOrani     = ConversionMetrics.ConversionRate(x.PoliceAdedi, x.TeklifAdedi),
            PoliceOrtPrim        = ConversionMetrics.AveragePolicyPremium(x.YazilanPrim, x.PoliceAdedi),
            TeklifOrtPrim        = ConversionMetrics.AverageQuotePremium(x.TeklifPrimi, x.TeklifAdedi),
            PolicelesmeOraniPrim = ConversionMetrics.PremiumConversionRate(x.YazilanPrim, x.TeklifPrimi),

            PoliceOrtBedel = x.PoliceOrtBedel,
            TeklifOrtBedel = x.TeklifOrtBedel,
        }).ToList();
    }
}
