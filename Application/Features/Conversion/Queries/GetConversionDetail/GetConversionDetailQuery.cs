using DataAnalysis.Application.Common.Filters;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;

public class GetConversionDetailQuery : IRequest<ConversionDetailResponse>
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate   { get; set; }
    /// <summary>Poliçe adedinden düşülecek iptal türü kodları; boşsa iptaller sayılmaz (brüt).</summary>
    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
    public string   SortBy    { get; set; } = ConversionCatalog.DefaultSortBy;
    public int      Page      { get; set; } = 1;
    public int      PageSize  { get; set; } = ConversionCatalog.DetailPageSize;
}
