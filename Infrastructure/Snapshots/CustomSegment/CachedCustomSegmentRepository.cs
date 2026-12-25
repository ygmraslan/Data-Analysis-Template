using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Application.Features.CustomSegment.Abstractions;
using DataAnalysis.Application.Features.CustomSegment.Dtos;

namespace DataAnalysis.Infrastructure.Snapshots.CustomSegment;

public class CachedCustomSegmentRepository : ICustomSegmentRepository
{
    private readonly ICustomSegmentRepository _inner;
    private readonly ISnapshotReader _reader;

    public CachedCustomSegmentRepository(ICustomSegmentRepository inner, ISnapshotReader reader)
    {
        _inner = inner;
        _reader = reader;
    }

    public Task<List<SegmentDriftWeekDto>> CalculateDriftAsync(
        ProductGroup productGroup,
        SegmentFilterDto filters,
        DateTime startDate,
        DateTime endDate,
        bool includeOptionalProduct,
        CancellationToken cancellationToken = default)
        => _inner.CalculateDriftAsync(
            productGroup, filters, startDate, endDate, includeOptionalProduct, cancellationToken);

    public async Task<SegmentOptionsDto> GetOptionsAsync(
        ProductGroup productGroup,
        bool includeOptionalProduct,
        CancellationToken cancellationToken = default)
    {
        var key = SegmentOptionsSnapshotKeys.Options(productGroup)
                + SnapshotVariant.Suffix(productGroup, includeOptionalProduct);

        return await _reader.GetOrLiveAsync(key,
            c => _inner.GetOptionsAsync(productGroup, includeOptionalProduct, c), cancellationToken);
    }
}
