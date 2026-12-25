using DataAnalysis.Application.Common.Filters;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionComparison;

/// <summary>
/// <see cref="Yil"/> ile bir önceki yılın ay ay karşılaştırması.
/// Her iki yıl da cari yılın kapanmış ay sayısına kısılır.
/// </summary>
public class GetConversionComparisonQuery : IRequest<ConversionComparisonResponse>
{
    public int Yil { get; set; }

    /// <summary>Poliçe adedinden düşülecek iptal türü kodları; boşsa iptaller sayılmaz (brüt).</summary>
    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
}
