using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.ExportConversionDetail;

public class ExportConversionDetailHandler
    : IRequestHandler<ExportConversionDetailQuery, List<ConversionDetailItem>>
{
    private readonly IConversionRepository _repository;

    public ExportConversionDetailHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ConversionDetailItem>> Handle(
        ExportConversionDetailQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _repository.GetDetailForExportAsync(
            request.StartDate, request.EndDate, request.SortBy, request.IptalKodlari, cancellationToken);

        return rows.Select(ConversionDetailItem.From).ToList();
    }
}
