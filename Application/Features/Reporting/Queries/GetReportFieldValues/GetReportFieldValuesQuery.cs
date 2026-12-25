using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Abstractions;
using DataAnalysis.Application.Features.Reporting.Models;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.Queries.GetReportFieldValues;

/// <param name="Filters">Seçili filtreler; yalnızca raporun zorunlu filtreleri (ör. ürün grubu) listeyi daraltır.</param>
public sealed record GetReportFieldValuesQuery(string ReportCode, string Column, IReadOnlyList<ReportFilterValue> Filters)
    : IRequest<Result<ReportFieldValues>>;

public sealed class GetReportFieldValuesHandler : IRequestHandler<GetReportFieldValuesQuery, Result<ReportFieldValues>>
{
    private readonly IReportQueryService _service;

    public GetReportFieldValuesHandler(IReportQueryService service)
    {
        _service = service;
    }

    public Task<Result<ReportFieldValues>> Handle(GetReportFieldValuesQuery query, CancellationToken cancellationToken) =>
        _service.GetFieldValuesAsync(query.ReportCode, query.Column, query.Filters, cancellationToken);
}
