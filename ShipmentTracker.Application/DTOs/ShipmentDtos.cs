using ShipmentTracker.Domain.Enums;

namespace ShipmentTracker.Application.DTOs;

public class IngestEventResponseDto
{
    public EventIngestionResult Result { get; set; }
    public Guid EventId { get; set; }
    public string ShipmentId { get; set; } = string.Empty;
    public string? CurrentStatus { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool StateChanged { get; set; }
}

public class ShipmentStateDto
{
    public string ShipmentId { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = string.Empty;
    public DateTimeOffset CurrentStatusOccurredAt { get; set; }
    public int AcceptedEventCount { get; set; }
    public string? StateNote { get; set; }
}

public class ShipmentHistoryDto
{
    public string ShipmentId { get; set; } = string.Empty;
    public int TotalEvents { get; set; }
    public int AcceptedEvents { get; set; }
    public int RejectedEvents { get; set; }
    public string OrderingExplanation { get; set; } = string.Empty;
    public List<ShipmentEventDto> Events { get; set; } = new();
}

public class ShipmentEventDto
{
    public Guid Id { get; set; }
    public string? ExternalEventId { get; set; }
    public string Partner { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public string? Location { get; set; }
    public bool IsAccepted { get; set; }
    public string? RejectionReason { get; set; }
    public DateTimeOffset PersistedAt { get; set; }
}