using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.Agency;

public class AgencySnapshotSource : ISnapshotSource
{
    private readonly AgencyRepository _repository;

    public AgencySnapshotSource(AgencyRepository repository)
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

            await writer.WriteAsync(AgencySnapshotKeys.Kpi(pg) + sfx,
                await _repository.GetKpiAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(AgencySnapshotKeys.RegionDistribution(pg) + sfx,
                await _repository.GetRegionDistributionAsync(pg, filter, cancellationToken), cancellationToken);
        }
    }
}
