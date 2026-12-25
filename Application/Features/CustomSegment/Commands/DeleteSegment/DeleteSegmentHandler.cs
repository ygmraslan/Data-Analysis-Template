using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.CustomSegment.Abstractions;
using MediatR;

namespace DataAnalysis.Application.Features.CustomSegment.Commands.DeleteSegment;

public class DeleteSegmentHandler : IRequestHandler<DeleteSegmentCommand, DeleteSegmentResponse>
{
    private readonly ICustomSegmentDbRepository _repository;
    private readonly IAuditTrail _audit;

    public DeleteSegmentHandler(ICustomSegmentDbRepository repository, IAuditTrail audit)
    {
        _repository = repository;
        _audit = audit;
    }

    public async Task<DeleteSegmentResponse> Handle(DeleteSegmentCommand request, CancellationToken cancellationToken)
    {
        var segment = await _repository.GetByIdAsync(request.SegmentId, cancellationToken);

        if (segment == null)
        {
            return new DeleteSegmentResponse
            {
                Success = false,
                Message = "Segment bulunamadı."
            };
        }

        await _repository.DeleteAsync(request.SegmentId, request.UserId, cancellationToken);
        _audit.Describe($"\"{segment.Name}\" özel segmentini sildi", segment.Name);

        return new DeleteSegmentResponse
        {
            Success = true,
            Message = "Segment başarıyla silindi."
        };
    }
}
