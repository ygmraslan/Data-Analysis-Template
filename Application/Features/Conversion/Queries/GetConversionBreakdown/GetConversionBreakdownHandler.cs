using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdown;

public class GetConversionBreakdownHandler
    : IRequestHandler<GetConversionBreakdownQuery, List<ConversionBreakdownResponse>>
{
    private readonly IConversionRepository _repository;

    public GetConversionBreakdownHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ConversionBreakdownResponse>> Handle(
        GetConversionBreakdownQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _repository.GetBreakdownAsync(
            request.StartDate, request.EndDate, request.Dimension,
            request.IptalKodlari, cancellationToken);

        return rows.Select(x => new ConversionBreakdownResponse
        {
            Etiket           = x.Etiket,
            TeklifAdedi      = x.TeklifAdedi,
            PoliceAdedi      = x.PoliceAdedi,
            PolicelesmeOrani = ConversionMetrics.ConversionRate(x.PoliceAdedi, x.TeklifAdedi),
        }).ToList();
    }
}
