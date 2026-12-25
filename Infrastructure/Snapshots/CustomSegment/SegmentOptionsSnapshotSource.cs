using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Infrastructure.Repositories;

namespace DataAnalysis.Infrastructure.Snapshots.CustomSegment;

public class SegmentOptionsSnapshotSource : ISnapshotSource
{
    private readonly CustomSegmentRepository _repository;

    public SegmentOptionsSnapshotSource(CustomSegmentRepository repository)
    {
        _repository = repository;
    }

    public async Task BuildAsync(ISnapshotWriter writer, CancellationToken cancellationToken = default)
    {
        foreach (ProductGroup pg in Enum.GetValues<ProductGroup>())
        foreach (var include in SnapshotVariant.ModesFor(pg))
        {
            var options = await _repository.GetOptionsAsync(pg, include, cancellationToken);

            await writer.WriteAsync(
                SegmentOptionsSnapshotKeys.Options(pg) + SnapshotVariant.Suffix(pg, include),
                options,
                cancellationToken);
        }
    }
}
