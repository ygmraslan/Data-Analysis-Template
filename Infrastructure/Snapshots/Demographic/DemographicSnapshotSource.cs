using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.Demographic;

public class DemographicSnapshotSource : ISnapshotSource
{
    private readonly DemoRepository _repository;

    public DemographicSnapshotSource(DemoRepository repository)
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

            await writer.WriteAsync(DemographicSnapshotKeys.Kpi(pg) + sfx,
                await _repository.GetKpiAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DemographicSnapshotKeys.InsuredType(pg) + sfx,
                await _repository.GetInsuredTypeAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DemographicSnapshotKeys.Gender(pg) + sfx,
                await _repository.GetGenderAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DemographicSnapshotKeys.AgeGroup(pg) + sfx,
                await _repository.GetAgeGroupAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(DemographicSnapshotKeys.InsuredCity(pg) + sfx,
                await _repository.GetInsuredCityAsync(pg, filter, cancellationToken), cancellationToken);
        }
    }
}
