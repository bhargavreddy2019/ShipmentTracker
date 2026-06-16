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
        var input = $"{partner.ToLowerInvariant()}|{shipmentId}|{status.ToUpperInvariant()}|{occurredAt.ToUniversalTime():O}|{location?.Trim().ToLowerInvariant() ?? ""}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}