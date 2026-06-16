using ShipmentTracker.Domain.Entities;

namespace ShipmentTracker.Domain.Interfaces;

public interface IShipmentEventRepository
{
    Task<bool> ExistsByExternalEventIdAsync(string partner, string externalEventId, CancellationToken ct = default);
    Task<bool> ExistsByContentHashAsync(string contentHash, CancellationToken ct = default);
    Task AddAsync(ShipmentEvent shipmentEvent, CancellationToken ct = default);
    Task<IReadOnlyList<ShipmentEvent>> GetByShipmentIdAsync(string shipmentId, CancellationToken ct = default);
}

public interface IShipmentRepository
{
    Task<Shipment?> GetByShipmentIdAsync(string shipmentId, CancellationToken ct = default);
    Task AddAsync(Shipment shipment, CancellationToken ct = default);
    Task UpdateAsync(Shipment shipment, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}