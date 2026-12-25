using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetCustomerRecords;

public class GetCustomerRecordsQuery : IRequest<List<CustomerRecordResponse>>
{
    public string TcKimlik { get; set; } = string.Empty;
}
