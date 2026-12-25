using DataAnalysis.Application.Features.Conversion.Abstractions;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;

public class GetConversionDetailHandler
    : IRequestHandler<GetConversionDetailQuery, ConversionDetailResponse>
{
    private readonly IConversionRepository _repository;

    public GetConversionDetailHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConversionDetailResponse> Handle(
        GetConversionDetailQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _repository.GetDetailAsync(
            request.StartDate, request.EndDate,
            request.SortBy, request.Page, request.PageSize,
            request.IptalKodlari, cancellationToken);

        var totalCount = rows.Count > 0 ? rows[0].ToplamKayit : 0;

        return new ConversionDetailResponse
        {
            Page       = request.Page,
            PageSize   = request.PageSize,
            TotalCount = totalCount,
            TotalPages = totalCount > 0
                ? (int)Math.Ceiling(totalCount / (double)request.PageSize)
                : 0,

            Items = rows.Select(ConversionDetailItem.From).ToList(),
        };
    }
}
