using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;   
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Application.Features.Region.Abstractions;
using DataAnalysis.Application.Features.Region.Dtos;

namespace DataAnalysis.Infrastructure.Snapshots.Region;

public class CachedRegionRepository : IRegionRepository
{
    private readonly IRegionRepository _inner;
    private readonly ISnapshotReader _reader;

    public CachedRegionRepository(IRegionRepository inner, ISnapshotReader reader)
    {
        _inner = inner;
        _reader = reader;
    }

    public Task<RegionKpiDto> GetKpiAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetKpiAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(RegionSnapshotKeys.Kpi(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetKpiAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<RegionTrendDto>> GetTrendAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetTrendAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(RegionSnapshotKeys.Trend(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetTrendAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<RegionHeatmapDto>> GetHeatmapAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetHeatmapAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(RegionSnapshotKeys.Heatmap(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetHeatmapAsync(productGroup, filter, c), cancellationToken);
    }
}
