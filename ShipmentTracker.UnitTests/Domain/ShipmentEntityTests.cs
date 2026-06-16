using ShipmentTracker.Domain.Entities;
using ShipmentTracker.Domain.Enums;
using Xunit;

namespace ShipmentTracker.UnitTests.Domain;

public class ShipmentEntityTests
{
    [Fact]
    public void Create_ShouldSetInitialStateCorrectly()
    {
        var shipmentId = "ship-001";
        var occurredAt = DateTimeOffset.UtcNow.AddHours(-1);

        var shipment = Shipment.Create(shipmentId, ShipmentStatus.LABEL_CREATED, occurredAt);

        Assert.Equal(shipmentId, shipment.ShipmentId);
        Assert.Equal(ShipmentStatus.LABEL_CREATED, shipment.CurrentStatus);
        Assert.Equal(occurredAt, shipment.CurrentStatusOccurredAt);
        Assert.Equal(1, shipment.AcceptedEventCount);
        Assert.Null(shipment.StateNote);
    }

    [Fact]
    public void TryUpdateState_WhenNewerEvent_ShouldUpdateStatusAndReturnTrue()
    {
        var earlier = DateTimeOffset.UtcNow.AddHours(-2);
        var later = DateTimeOffset.UtcNow.AddHours(-1);
        var shipment = Shipment.Create("ship-001", ShipmentStatus.LABEL_CREATED, earlier);

        var changed = shipment.TryUpdateState(ShipmentStatus.IN_TRANSIT, later);

        Assert.True(changed);
        Assert.Equal(ShipmentStatus.IN_TRANSIT, shipment.CurrentStatus);
        Assert.Equal(later, shipment.CurrentStatusOccurredAt);
        Assert.Equal(2, shipment.AcceptedEventCount);
        Assert.Null(shipment.StateNote);
    }

    [Fact]
    public void TryUpdateState_WhenOutOfOrderEvent_ShouldNotChangeStatusButStillCountIt()
    {
        var earlier = DateTimeOffset.UtcNow.AddHours(-3);
        var later = DateTimeOffset.UtcNow.AddHours(-1);
        var shipment = Shipment.Create("ship-001", ShipmentStatus.IN_TRANSIT, later);

        var changed = shipment.TryUpdateState(ShipmentStatus.LABEL_CREATED, earlier);

        Assert.False(changed);
        Assert.Equal(ShipmentStatus.IN_TRANSIT, shipment.CurrentStatus);
        Assert.Equal(later, shipment.CurrentStatusOccurredAt);
        Assert.Equal(2, shipment.AcceptedEventCount);
        Assert.NotNull(shipment.StateNote);
    }

    [Fact]
    public void TryUpdateState_WhenSameTimestamp_ShouldNotChangeStatus()
    {
        var timestamp = DateTimeOffset.UtcNow.AddHours(-1);
        var shipment = Shipment.Create("ship-001", ShipmentStatus.IN_TRANSIT, timestamp);

        var changed = shipment.TryUpdateState(ShipmentStatus.OUT_FOR_DELIVERY, timestamp);

        Assert.False(changed);
        Assert.Equal(ShipmentStatus.IN_TRANSIT, shipment.CurrentStatus);
    }

    [Fact]
    public void TryUpdateState_AcceptedEventCountIncreasesOnEveryCall()
    {
        var t0 = DateTimeOffset.UtcNow.AddHours(-5);
        var shipment = Shipment.Create("ship-001", ShipmentStatus.LABEL_CREATED, t0);

        shipment.TryUpdateState(ShipmentStatus.IN_TRANSIT, t0.AddHours(1));
        shipment.TryUpdateState(ShipmentStatus.OUT_FOR_DELIVERY, t0.AddHours(2));
        shipment.TryUpdateState(ShipmentStatus.LABEL_CREATED, t0.AddMinutes(30)); // out-of-order

        Assert.Equal(4, shipment.AcceptedEventCount);
    }
}