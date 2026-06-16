namespace ShipmentTracker.Domain.Exceptions;

public class ShipmentNotFoundException : Exception
{
    public ShipmentNotFoundException(string shipmentId)
        : base($"Shipment '{shipmentId}' was not found.") { }
}

public class InvalidShipmentStatusException : Exception
{
    public InvalidShipmentStatusException(string status)
        : base($"'{status}' is not a valid shipment status.") { }
}