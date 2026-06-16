using ShipmentTracker.Domain.Enums;

namespace ShipmentTracker.Domain.Entities;

public class Shipment
{
    public Guid Id { get; private set; }
    public string ShipmentId { get; private set; } = string.Empty;
    public ShipmentStatus CurrentStatus { get; private set; }
    public DateTimeOffset CurrentStatusOccurredAt { get; private set; }
    public int AcceptedEventCount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public string? StateNote { get; private set; }

    private Shipment() { }

    public static Shipment Create(string shipmentId, ShipmentStatus initialStatus, DateTimeOffset occurredAt)
    {
        return new Shipment
        {
            Id = Guid.NewGuid(),
            ShipmentId = shipmentId,
            CurrentStatus = initialStatus,
            CurrentStatusOccurredAt = occurredAt,
            AcceptedEventCount = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            StateNote = null
        };
    }

    public bool TryUpdateState(ShipmentStatus newStatus, DateTimeOffset occurredAt)
    {
        AcceptedEventCount++;
        UpdatedAt = DateTimeOffset.UtcNow;

        if (occurredAt > CurrentStatusOccurredAt)
        {
            CurrentStatus = newStatus;
            CurrentStatusOccurredAt = occurredAt;
            StateNote = null;
            return true;
        }

        StateNote = $"An out-of-order event ({newStatus} at {occurredAt:O}) was accepted into history " +
                    $"but did not change the current state because a later event already exists " +
                    $"({CurrentStatus} at {CurrentStatusOccurredAt:O}).";
        return false;
    }
}