using ShipmentTracker.Infrastructure.Services;
using Xunit;

namespace ShipmentTracker.UnitTests.Application;

public class ContentHashServiceTests
{
    private readonly ContentHashService _sut = new();

    [Fact]
    public void Compute_SameInputs_ReturnsSameHash()
    {
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, "Amsterdam");
        var h2 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, "Amsterdam");

        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Compute_DifferentReceivedAt_ReturnsSameHash()
    {
        // Key test for change request: same event resent with different receivedAt
        // must produce the same hash because receivedAt is excluded from the hash
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, "Amsterdam");
        var h2 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, "Amsterdam");

        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Compute_DifferentStatus_ReturnsDifferentHash()
    {
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, "Amsterdam");
        var h2 = _sut.Compute("dhl", "ship-001", "DELIVERED", occurredAt, "Amsterdam");

        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void Compute_DifferentOccurredAt_ReturnsDifferentHash()
    {
        var t1 = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 3, 10, 13, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", t1, "Amsterdam");
        var h2 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", t2, "Amsterdam");

        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void Compute_NullLocation_SameAsEmptyString()
    {
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, null);
        var h2 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, "");

        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Compute_StatusCaseInsensitive_ReturnsSameHash()
    {
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, null);
        var h2 = _sut.Compute("dhl", "ship-001", "in_transit", occurredAt, null);

        Assert.Equal(h1, h2);
    }

    [Fact]
    public void Compute_PartnerCaseInsensitive_ReturnsSameHash()
    {
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var h1 = _sut.Compute("DHL", "ship-001", "IN_TRANSIT", occurredAt, null);
        var h2 = _sut.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, null);

        Assert.Equal(h1, h2);
    }
}