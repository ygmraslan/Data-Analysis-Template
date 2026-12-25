using DataAnalysis.Application.Features.Conversion.Abstractions;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetCustomerRecords;

public class GetCustomerRecordsHandler
    : IRequestHandler<GetCustomerRecordsQuery, List<CustomerRecordResponse>>
{
    private readonly IConversionRepository _repository;

    public GetCustomerRecordsHandler(IConversionRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<CustomerRecordResponse>> Handle(
        GetCustomerRecordsQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _repository.GetCustomerRecordsAsync(
            request.TcKimlik, cancellationToken);

        return rows.Select(x => new CustomerRecordResponse
        {
            TanzimTar     = x.TanzimTar,
            Brans         = x.Brans,
            IptKayit      = x.IptKayit,
            ZeyilAdi      = x.ZeyilAdi,
            PoliceNo      = x.PoliceNo,
            SasiNo        = x.SasiNo,
            Plaka         = x.Plaka,
            Marka         = x.Marka,
            Model         = x.Model,
            PoliceAdedi   = x.PoliceAdedi,
            NetPrim       = x.NetPrim,
            SigortaBedeli = x.SigortaBedeli,
            AcenteKodu    = x.AcenteKodu,
            Basamak       = x.Basamak,
        }).ToList();
    }
}
