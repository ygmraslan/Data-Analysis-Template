using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdown;

public class GetConversionBreakdownQuery : IRequest<List<ConversionBreakdownResponse>>
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate   { get; set; }

    public ConversionDimension Dimension { get; set; } = ConversionDimension.Urun;

    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
}
