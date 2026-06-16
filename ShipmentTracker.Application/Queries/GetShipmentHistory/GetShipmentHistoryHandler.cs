using MediatR;
using ShipmentTracker.Application.DTOs;
using ShipmentTracker.Domain.Exceptions;
using ShipmentTracker.Domain.Interfaces;

namespace ShipmentTracker.Application.Queries.GetShipmentHistory;

public record GetShipmentHistoryQuery(string ShipmentId) : IRequest<ShipmentHistoryDto>;

public class GetShipmentHistoryHandler : IRequestHandler<GetShipmentHistoryQuery, ShipmentHistoryDto>
{
    private readonly IShipmentEventRepository _eventRepo;
    private readonly IShipmentRepository _shipmentRepo;

    public GetShipmentHistoryHandler(
        IShipmentEventRepository eventRepo,
        IShipmentRepository shipmentRepo)
    {
        _eventRepo = eventRepo;
        _shipmentRepo = shipmentRepo;
    }

    public async Task<ShipmentHistoryDto> Handle(GetShipmentHistoryQuery request, CancellationToken cancellationToken)
    {
        var shipment = await _shipmentRepo.GetByShipmentIdAsync(request.ShipmentId, cancellationToken);
        if (shipment is null)
            throw new ShipmentNotFoundException(request.ShipmentId);

        var events = await _eventRepo.GetByShipmentIdAsync(request.ShipmentId, cancellationToken);

        var orderedEvents = events
            .OrderBy(e => e.IsAccepted ? 0 : 1)
            .ThenBy(e => e.OccurredAt)
            .ThenBy(e => e.ReceivedAt)
            .Select(e => new ShipmentEventDto
            {
                Id = e.Id,
                ExternalEventId = e.ExternalEventId,
                Partner = e.Partner,
                Status = e.Status,
                OccurredAt = e.OccurredAt,
                ReceivedAt = e.ReceivedAt,
                Location = e.Location,
                IsAccepted = e.IsAccepted,
                RejectionReason = e.RejectionReason,
                PersistedAt = e.PersistedAt
            })
            .ToList();

        return new ShipmentHistoryDto
        {
            ShipmentId = request.ShipmentId,
            TotalEvents = events.Count,
            AcceptedEvents = events.Count(e => e.IsAccepted),
            RejectedEvents = events.Count(e => !e.IsAccepted),
            OrderingExplanation = "Accepted events ordered by OccurredAt ASC (physical timeline). Rejected events appended after for audit visibility.",
            Events = orderedEvents
        };
    }
}