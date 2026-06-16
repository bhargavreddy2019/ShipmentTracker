namespace ShipmentTracker.Domain.Enums;

public enum EventIngestionResult
{
    Accepted,
    Duplicate,
    AcceptedWithStateChange
}