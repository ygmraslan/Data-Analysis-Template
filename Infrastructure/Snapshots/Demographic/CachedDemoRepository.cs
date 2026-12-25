using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Application.Features.Demographic.Abstractions;
using DataAnalysis.Application.Features.Demographic.Dtos;

namespace DataAnalysis.Infrastructure.Snapshots.Demographic;

public class CachedDemoRepository : IDemoRepository
{
    private readonly IDemoRepository _inner;
    private readonly ISnapshotReader _reader;

    public CachedDemoRepository(IDemoRepository inner, ISnapshotReader reader)
    {
        _inner = inner;
        _reader = reader;
    }

    public Task<DemoKpiDto> GetKpiAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetKpiAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(DemographicSnapshotKeys.Kpi(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetKpiAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<DemoDistributionDto>> GetInsuredTypeAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetInsuredTypeAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(DemographicSnapshotKeys.InsuredType(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetInsuredTypeAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<DemoDistributionDto>> GetGenderAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetGenderAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(DemographicSnapshotKeys.Gender(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetGenderAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<DemoDistributionDto>> GetAgeGroupAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetAgeGroupAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(DemographicSnapshotKeys.AgeGroup(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetAgeGroupAsync(productGroup, filter, c), cancellationToken);
    }

    public Task<List<DemoDistributionDto>> GetInsuredCityAsync(ProductGroup productGroup, DetailFilter filter, CancellationToken cancellationToken = default)
    {
        if (!filter.IsEmpty)
            return _inner.GetInsuredCityAsync(productGroup, filter, cancellationToken);

        return _reader.GetOrLiveAsync(DemographicSnapshotKeys.InsuredCity(productGroup) + SnapshotVariant.Suffix(productGroup, filter),
            c => _inner.GetInsuredCityAsync(productGroup, filter, c), cancellationToken);
    }
}
