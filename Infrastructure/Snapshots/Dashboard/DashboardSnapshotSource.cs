using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.Dashboard;

public class DashboardSnapshotSource : ISnapshotSource
{
    private readonly DashboardRepository _repository;

    public DashboardSnapshotSource(DashboardRepository repository)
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

            await writer.WriteAsync(DashboardSnapshotKeys.Kpi(pg) + sfx,
                await _repository.GetKpiAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DashboardSnapshotKeys.SegmentDrift(pg) + sfx,
                await _repository.GetSegmentDriftAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DashboardSnapshotKeys.BrandDistribution(pg) + sfx,
                await _repository.GetBrandDistributionAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DashboardSnapshotKeys.RegionDistribution(pg) + sfx,
                await _repository.GetRegionDistributionAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DashboardSnapshotKeys.VehicleAgeDistribution(pg) + sfx,
                await _repository.GetVehicleAgeDistributionAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DashboardSnapshotKeys.InsuredAgeDistribution(pg) + sfx,
                await _repository.GetInsuredAgeDistributionAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DashboardSnapshotKeys.Heatmap(pg) + sfx,
                await _repository.GetHeatmapAsync(pg, filter, cancellationToken), cancellationToken);
                
            await writer.WriteAsync(DashboardSnapshotKeys.WeeklyTotals(pg) + sfx,
                await _repository.GetWeeklyTotalsAsync(pg, filter, cancellationToken), cancellationToken);    
        }
    }
}
