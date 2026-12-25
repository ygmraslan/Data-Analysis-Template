using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;    
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.Region;

public class RegionSnapshotSource : ISnapshotSource
{
    private readonly RegionRepository _repository;

    public RegionSnapshotSource(RegionRepository repository)
    {
        _repository = repository;
    }

    public async Task BuildAsync(ISnapshotWriter writer, CancellationToken cancellationToken = default)
    {
        foreach (ProductGroup pg in Enum.GetValues<ProductGroup>())
        foreach (var include in SnapshotVariant.ModesFor(pg))
        {
            var filter = new DetailFilter { IncludeOptionalProduct = include };
            var sfx    = SnapshotVariant.Suffix(pg, include);

            await writer.WriteAsync(RegionSnapshotKeys.Kpi(pg) + sfx,
                await _repository.GetKpiAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(RegionSnapshotKeys.Trend(pg) + sfx,
                await _repository.GetTrendAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(RegionSnapshotKeys.Heatmap(pg) + sfx,
                await _repository.GetHeatmapAsync(pg, filter, cancellationToken), cancellationToken);
        }
    }
}
