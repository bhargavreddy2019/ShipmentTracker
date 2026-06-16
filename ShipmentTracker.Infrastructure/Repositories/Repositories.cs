using Microsoft.EntityFrameworkCore;
using ShipmentTracker.Domain.Entities;
using ShipmentTracker.Domain.Interfaces;
using ShipmentTracker.Infrastructure.Persistence;

namespace ShipmentTracker.Infrastructure.Repositories;

public class ShipmentEventRepository : IShipmentEventRepository
{
    private readonly AppDbContext _db;

    public ShipmentEventRepository(AppDbContext db) => _db = db;

    public async Task<bool> ExistsByExternalEventIdAsync(string partner, string externalEventId, CancellationToken ct = default)
    {
        return await _db.ShipmentEvents
            .AnyAsync(e => e.Partner == partner
                        && e.ExternalEventId == externalEventId
                        && e.IsAccepted, ct);
    }

    public async Task<bool> ExistsByContentHashAsync(string contentHash, CancellationToken ct = default)
    {
        return await _db.ShipmentEvents
            .AnyAsync(e => e.ContentHash == contentHash && e.IsAccepted, ct);
    }

    public async Task AddAsync(ShipmentEvent shipmentEvent, CancellationToken ct = default)
    {
        await _db.ShipmentEvents.AddAsync(shipmentEvent, ct);
    }

    public async Task<IReadOnlyList<ShipmentEvent>> GetByShipmentIdAsync(string shipmentId, CancellationToken ct = default)
    {
        var events = await _db.ShipmentEvents
            .Where(e => e.ShipmentId == shipmentId)
            .AsNoTracking()
            .ToListAsync(ct);

        return events
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.ReceivedAt)
            .ToList();
    }
}

public class ShipmentRepository : IShipmentRepository
{
    private readonly AppDbContext _db;

    public ShipmentRepository(AppDbContext db) => _db = db;

    public async Task<Shipment?> GetByShipmentIdAsync(string shipmentId, CancellationToken ct = default)
    {
        return await _db.Shipments
            .FirstOrDefaultAsync(s => s.ShipmentId == shipmentId, ct);
    }

    public async Task AddAsync(Shipment shipment, CancellationToken ct = default)
    {
        await _db.Shipments.AddAsync(shipment, ct);
    }

    public Task UpdateAsync(Shipment shipment, CancellationToken ct = default)
    {
        _db.Shipments.Update(shipment);
        return Task.CompletedTask;
    }
}