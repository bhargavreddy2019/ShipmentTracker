using System.Security.Cryptography;
using System.Text;
using ShipmentTracker.Application.Interfaces;

namespace ShipmentTracker.Infrastructure.Services;

public class ContentHashService : IContentHashService
{
    public string Compute(
        string partner,
        string shipmentId,
        string status,
        DateTimeOffset occurredAt,
        string? location)
    {
        // Change request: receivedAt is intentionally excluded from this hash.
        // A partner that cannot provide a stable eventId will resend the same
        // event multiple times with different receivedAt values.
        // Excluding receivedAt ensures the same physical event always produces
        // the same hash regardless of when it was received — allowing correct
        // duplicate detection without an eventId.
        var input = $"{partner.ToLowerInvariant()}|{shipmentId}|{status.ToUpperInvariant()}|{occurredAt.ToUniversalTime():O}|{location?.Trim().ToLowerInvariant() ?? ""}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}