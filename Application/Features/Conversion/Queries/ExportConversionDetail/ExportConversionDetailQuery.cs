using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.ExportConversionDetail;

public class ExportConversionDetailQuery : IRequest<List<ConversionDetailItem>>
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate   { get; set; }
    /// <summary>Poliçe adedinden düşülecek iptal türü kodları; boşsa iptaller sayılmaz (brüt).</summary>
    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
    public string   SortBy    { get; set; } = ConversionCatalog.DefaultSortBy;
}
