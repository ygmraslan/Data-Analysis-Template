using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.Vehicle;

public class VehicleSnapshotSource : ISnapshotSource
{
    private readonly VehicleRepository _repository;

    public VehicleSnapshotSource(VehicleRepository repository)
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

            await writer.WriteAsync(VehicleSnapshotKeys.Kpi(pg) + sfx,
                await _repository.GetKpiAsync(pg, filter, cancellationToken), cancellationToken);

            foreach (var grouped in new[] { false, true })
                await writer.WriteAsync(VehicleSnapshotKeys.Age(pg, grouped) + sfx,
                    await _repository.GetAgeAsync(pg, grouped, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(VehicleSnapshotKeys.Price(pg) + sfx,
                await _repository.GetPriceAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(VehicleSnapshotKeys.Body(pg) + sfx,
                await _repository.GetBodyAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(VehicleSnapshotKeys.Segment(pg) + sfx,
                await _repository.GetSegmentAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(VehicleSnapshotKeys.AgeHeatmap(pg) + sfx,
                await _repository.GetAgeHeatmapAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(VehicleSnapshotKeys.PriceHeatmap(pg) + sfx,
                await _repository.GetPriceHeatmapAsync(pg, filter, cancellationToken), cancellationToken);
        }
    }
}
