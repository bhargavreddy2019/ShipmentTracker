namespace ShipmentTracker.Application.Interfaces;

public interface IContentHashService
{
    string Compute(string partner, string shipmentId, string status, DateTimeOffset occurredAt, string? location);
}