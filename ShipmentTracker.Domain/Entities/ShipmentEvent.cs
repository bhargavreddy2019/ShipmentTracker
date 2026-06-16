namespace ShipmentTracker.Domain.Entities;

public class ShipmentEvent
{
    public Guid Id { get; private set; }
    public string? ExternalEventId { get; private set; }
    public string Partner { get; private set; } = string.Empty;
    public string ShipmentId { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset ReceivedAt { get; private set; }
    public string? Location { get; private set; }
    public string ContentHash { get; private set; } = string.Empty;
    public bool IsAccepted { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset PersistedAt { get; private set; }

    private ShipmentEvent() { }

    public static ShipmentEvent Create(
        string? externalEventId,
        string partner,
        string shipmentId,
        string status,
        DateTimeOffset occurredAt,
        DateTimeOffset receivedAt,
        string? location,
        string contentHash)
    {
        return new ShipmentEvent
        {
            Id = Guid.NewGuid(),
            ExternalEventId = externalEventId,
            Partner = partner,
            ShipmentId = shipmentId,
            Status = status,
            OccurredAt = occurredAt,
            ReceivedAt = receivedAt,
            Location = location,
            ContentHash = contentHash,
            IsAccepted = false,
            PersistedAt = DateTimeOffset.UtcNow
        };
    }

    public void Accept()
    {
        IsAccepted = true;
        RejectionReason = null;
    }

    public void Reject(string reason)
    {
        IsAccepted = false;
        RejectionReason = reason;
    }
}