using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdownComparison;

/// <summary>
/// Seçilen boyutun iki yıl karşılaştırmalı kırılımı. Her iki yıl da cari yılın
/// kapanmış ay sayısına kısılır. <see cref="Dimensions"/> boşsa tüm boyutlar gelir.
/// </summary>
public class GetConversionBreakdownComparisonQuery : IRequest<ConversionBreakdownComparisonResponse>
{
    public int Yil { get; set; }

    public IReadOnlyList<ConversionDimension> Dimensions { get; set; } = [];

    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
}
