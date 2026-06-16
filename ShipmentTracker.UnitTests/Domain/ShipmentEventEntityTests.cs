using ShipmentTracker.Domain.Entities;
using Xunit;

namespace ShipmentTracker.UnitTests.Domain;

public class ShipmentEventEntityTests
{
    [Fact]
    public void Create_ShouldDefaultToNotAccepted()
    {
        var ev = ShipmentEvent.Create("evt-1", "dhl", "ship-1", "IN_TRANSIT",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "Amsterdam", "hash123");

        Assert.False(ev.IsAccepted);
        Assert.Null(ev.RejectionReason);
    }

    [Fact]
    public void Accept_ShouldMarkEventAsAccepted()
    {
        var ev = ShipmentEvent.Create("evt-1", "dhl", "ship-1", "IN_TRANSIT",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, "hash123");

        ev.Accept();

        Assert.True(ev.IsAccepted);
        Assert.Null(ev.RejectionReason);
    }

    [Fact]
    public void Reject_ShouldMarkEventWithReason()
    {
        var ev = ShipmentEvent.Create("evt-1", "dhl", "ship-1", "IN_TRANSIT",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, "hash123");

        ev.Reject("Duplicate: eventId already processed");

        Assert.False(ev.IsAccepted);
        Assert.Equal("Duplicate: eventId already processed", ev.RejectionReason);
    }
}