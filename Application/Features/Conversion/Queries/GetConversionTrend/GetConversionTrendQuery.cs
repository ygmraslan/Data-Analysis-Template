using DataAnalysis.Application.Common.Filters;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionTrend;

public class GetConversionTrendQuery : IRequest<List<ConversionTrendResponse>>
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate   { get; set; }

    /// <summary>Poliçe adedinden düşülecek iptal türü kodları; boşsa iptaller sayılmaz (brüt).</summary>
    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
}
