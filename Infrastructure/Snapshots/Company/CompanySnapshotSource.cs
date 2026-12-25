using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.Company;

public class CompanySnapshotSource : ISnapshotSource
{
    private readonly CompanyRepository _repository;

    public CompanySnapshotSource(CompanyRepository repository)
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

            await writer.WriteAsync(CompanySnapshotKeys.Kpi(pg) + sfx,
                await _repository.GetKpiAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(CompanySnapshotKeys.List(pg) + sfx,
                await _repository.GetListAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(CompanySnapshotKeys.Renewal(pg) + sfx,
                await _repository.GetRenewalAsync(pg, filter, cancellationToken), cancellationToken);

            await writer.WriteAsync(CompanySnapshotKeys.Heatmap(pg) + sfx,
                await _repository.GetHeatmapAsync(pg, filter, cancellationToken), cancellationToken);
        }
    }
}
