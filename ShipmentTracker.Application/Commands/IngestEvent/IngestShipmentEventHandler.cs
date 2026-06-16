using MediatR;
using ShipmentTracker.Application.DTOs;
using ShipmentTracker.Application.Interfaces;
using ShipmentTracker.Domain.Entities;
using ShipmentTracker.Domain.Enums;
using ShipmentTracker.Domain.Exceptions;
using ShipmentTracker.Domain.Interfaces;

namespace ShipmentTracker.Application.Commands.IngestEvent;

public record IngestShipmentEventCommand(
    string? EventId,
    string Partner,
    string ShipmentId,
    string Status,
    DateTimeOffset OccurredAt,
    DateTimeOffset ReceivedAt,
    string? Location
) : IRequest<IngestEventResponseDto>;

public class IngestShipmentEventHandler : IRequestHandler<IngestShipmentEventCommand, IngestEventResponseDto>
{
    private readonly IShipmentEventRepository _eventRepo;
    private readonly IShipmentRepository _shipmentRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IContentHashService _hashService;

    public IngestShipmentEventHandler(
        IShipmentEventRepository eventRepo,
        IShipmentRepository shipmentRepo,
        IUnitOfWork unitOfWork,
        IContentHashService hashService)
    {
        _eventRepo = eventRepo;
        _shipmentRepo = shipmentRepo;
        _unitOfWork = unitOfWork;
        _hashService = hashService;
    }

    public async Task<IngestEventResponseDto> Handle(
        IngestShipmentEventCommand cmd,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<ShipmentStatus>(cmd.Status, ignoreCase: true, out var parsedStatus))
            throw new InvalidShipmentStatusException(cmd.Status);

        var contentHash = _hashService.Compute(
            cmd.Partner, cmd.ShipmentId, cmd.Status, cmd.OccurredAt, cmd.Location);

        var incomingEvent = ShipmentEvent.Create(
            cmd.EventId,
            cmd.Partner,
            cmd.ShipmentId,
            cmd.Status,
            cmd.OccurredAt,
            cmd.ReceivedAt,
            cmd.Location,
            contentHash);

        string? duplicateReason = await DetectDuplicateAsync(cmd, contentHash, cancellationToken);

        if (duplicateReason is not null)
        {
            incomingEvent.Reject(duplicateReason);
            await _eventRepo.AddAsync(incomingEvent, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new IngestEventResponseDto
            {
                Result = EventIngestionResult.Duplicate,
                EventId = incomingEvent.Id,
                ShipmentId = cmd.ShipmentId,
                Message = $"Event rejected as duplicate. Reason: {duplicateReason}",
                StateChanged = false
            };
        }

        incomingEvent.Accept();
        await _eventRepo.AddAsync(incomingEvent, cancellationToken);

        bool stateChanged;
        var shipment = await _shipmentRepo.GetByShipmentIdAsync(cmd.ShipmentId, cancellationToken);

        if (shipment is null)
        {
            shipment = Shipment.Create(cmd.ShipmentId, parsedStatus, cmd.OccurredAt);
            await _shipmentRepo.AddAsync(shipment, cancellationToken);
            stateChanged = true;
        }
        else
        {
            stateChanged = shipment.TryUpdateState(parsedStatus, cmd.OccurredAt);
            await _shipmentRepo.UpdateAsync(shipment, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new IngestEventResponseDto
        {
            Result = stateChanged ? EventIngestionResult.AcceptedWithStateChange : EventIngestionResult.Accepted,
            EventId = incomingEvent.Id,
            ShipmentId = cmd.ShipmentId,
            CurrentStatus = shipment.CurrentStatus.ToString(),
            Message = stateChanged
                ? $"Event accepted. Shipment status updated to {shipment.CurrentStatus}."
                : "Event accepted and recorded. Current shipment state unchanged (out-of-order event).",
            StateChanged = stateChanged
        };
    }

    private async Task<string?> DetectDuplicateAsync(
        IngestShipmentEventCommand cmd,
        string contentHash,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(cmd.EventId))
        {
            var existsByEventId = await _eventRepo.ExistsByExternalEventIdAsync(cmd.Partner, cmd.EventId, ct);
            if (existsByEventId)
                return $"EventId '{cmd.EventId}' from partner '{cmd.Partner}' has already been processed.";
        }

        var existsByHash = await _eventRepo.ExistsByContentHashAsync(contentHash, ct);
        if (existsByHash)
            return "Event content matches an already-accepted event.";

        return null;
    }
}