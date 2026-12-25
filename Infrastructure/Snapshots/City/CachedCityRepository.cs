using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Application.Features.City.Abstractions;
using DataAnalysis.Application.Features.City.Dtos;

namespace DataAnalysis.Infrastructure.Snapshots.City;

public class CachedCityRepository : ICityRepository
{
    private readonly ICityRepository _inner;
    private readonly ISnapshotReader _reader;
    private readonly ISnapshotLazyCache _lazyCache;

    public CachedCityRepository(ICityRepository inner, ISnapshotReader reader, ISnapshotLazyCache lazyCache)
    {
        _inner = inner;
        _reader = reader;
        _lazyCache = lazyCache;
    }

    // Weekly snapshot (filtre varsa → live)
    public Task<CityKpiDto> GetKpiAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetKpiAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(CitySnapshotKeys.Kpi(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetKpiAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<CityListDto>> GetListAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetListAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(CitySnapshotKeys.List(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetListAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<CityHeatmapDto>> GetHeatmapAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetHeatmapAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(CitySnapshotKeys.Heatmap(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetHeatmapAsync(productGroup, filter, c), cancellationToken);
    }

    // Drill-down (lazy; filtre varsa → live, cache bypass)
    public Task<List<CityTrendDto>> GetTrendAsync(ProductGroup productGroup, string city, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetTrendAsync(productGroup, city, filter, cancellationToken);

        return _lazyCache.GetOrAddAsync(CitySnapshotKeys.Trend(productGroup, city) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetTrendAsync(productGroup, city, filter, c), cancellationToken);
    }

    public Task<List<CityTopBrandDto>> GetTopBrandsAsync(ProductGroup productGroup, string city, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetTopBrandsAsync(productGroup, city, filter, cancellationToken);

        return _lazyCache.GetOrAddAsync(CitySnapshotKeys.TopBrands(productGroup, city) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetTopBrandsAsync(productGroup, city, filter, c), cancellationToken);
    }

    public Task<List<CityProfileDto>> GetProfileAsync(ProductGroup productGroup, string city, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetProfileAsync(productGroup, city, filter, cancellationToken);

        return _lazyCache.GetOrAddAsync(CitySnapshotKeys.Profile(productGroup, city) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetProfileAsync(productGroup, city, filter, c), cancellationToken);
    }
}
