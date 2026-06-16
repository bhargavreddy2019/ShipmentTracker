using MediatR;
using ShipmentTracker.Application.DTOs;
using ShipmentTracker.Domain.Exceptions;
using ShipmentTracker.Domain.Interfaces;

namespace ShipmentTracker.Application.Queries.GetShipment;

public record GetShipmentQuery(string ShipmentId) : IRequest<ShipmentStateDto>;

public class GetShipmentHandler : IRequestHandler<GetShipmentQuery, ShipmentStateDto>
{
    private readonly IShipmentRepository _shipmentRepo;

    public GetShipmentHandler(IShipmentRepository shipmentRepo)
    {
        _shipmentRepo = shipmentRepo;
    }

    public async Task<ShipmentStateDto> Handle(GetShipmentQuery request, CancellationToken cancellationToken)
    {
        var shipment = await _shipmentRepo.GetByShipmentIdAsync(request.ShipmentId, cancellationToken);

        if (shipment is null)
            throw new ShipmentNotFoundException(request.ShipmentId);

        return new ShipmentStateDto
        {
            ShipmentId = shipment.ShipmentId,
            CurrentStatus = shipment.CurrentStatus.ToString(),
            CurrentStatusOccurredAt = shipment.CurrentStatusOccurredAt,
            AcceptedEventCount = shipment.AcceptedEventCount,
            StateNote = shipment.StateNote
        };
    }
}