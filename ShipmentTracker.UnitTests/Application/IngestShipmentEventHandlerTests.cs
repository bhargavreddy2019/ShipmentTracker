using Moq;
using ShipmentTracker.Application.Commands.IngestEvent;
using ShipmentTracker.Application.Interfaces;
using ShipmentTracker.Domain.Entities;
using ShipmentTracker.Domain.Enums;
using ShipmentTracker.Domain.Interfaces;
using Xunit;

namespace ShipmentTracker.UnitTests.Application;

public class IngestShipmentEventHandlerTests
{
    private readonly Mock<IShipmentEventRepository> _eventRepo = new();
    private readonly Mock<IShipmentRepository> _shipmentRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IContentHashService> _hashService = new();

    private IngestShipmentEventHandler CreateHandler() =>
        new(_eventRepo.Object, _shipmentRepo.Object, _unitOfWork.Object, _hashService.Object);

    private static IngestShipmentEventCommand BuildCommand(
        string? eventId = "evt-001",
        string partner = "dhl",
        string shipmentId = "ship-001",
        string status = "IN_TRANSIT",
        DateTimeOffset? occurredAt = null,
        string? location = "Amsterdam") =>
        new(
            EventId: eventId,
            Partner: partner,
            ShipmentId: shipmentId,
            Status: status,
            OccurredAt: occurredAt ?? DateTimeOffset.UtcNow.AddMinutes(-5),
            ReceivedAt: DateTimeOffset.UtcNow,
            Location: location
        );

    [Fact]
    public async Task Handle_NewEvent_NoExistingShipment_ReturnsAcceptedWithStateChange()
    {
        _hashService.Setup(h => h.Compute(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>()))
            .Returns("abc123");

        _eventRepo.Setup(r => r.ExistsByExternalEventIdAsync("dhl", "evt-001", default))
            .ReturnsAsync(false);
        _eventRepo.Setup(r => r.ExistsByContentHashAsync("abc123", default))
            .ReturnsAsync(false);

        _shipmentRepo.Setup(r => r.GetByShipmentIdAsync("ship-001", default))
            .ReturnsAsync((Shipment?)null);

        var handler = CreateHandler();
        var result = await handler.Handle(BuildCommand(), default);

        Assert.Equal(EventIngestionResult.AcceptedWithStateChange, result.Result);
        Assert.True(result.StateChanged);
        _shipmentRepo.Verify(r => r.AddAsync(It.IsAny<Shipment>(), default), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_DuplicateByEventId_ReturnsDuplicateAndPersistsRejectedEvent()
    {
        _hashService.Setup(h => h.Compute(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>()))
            .Returns("abc123");

        _eventRepo.Setup(r => r.ExistsByExternalEventIdAsync("dhl", "evt-001", default))
            .ReturnsAsync(true);

        var handler = CreateHandler();
        var result = await handler.Handle(BuildCommand(), default);

        Assert.Equal(EventIngestionResult.Duplicate, result.Result);
        Assert.False(result.StateChanged);

        // Rejected event must still be persisted for audit
        _eventRepo.Verify(r => r.AddAsync(
            It.Is<ShipmentEvent>(e => !e.IsAccepted && e.RejectionReason != null), default), Times.Once);

        // Shipment state must NOT be touched
        _shipmentRepo.Verify(r => r.AddAsync(It.IsAny<Shipment>(), default), Times.Never);
        _shipmentRepo.Verify(r => r.UpdateAsync(It.IsAny<Shipment>(), default), Times.Never);
    }

    [Fact]
    public async Task Handle_DuplicateByContentHash_WhenNoEventId_ReturnsDuplicate()
    {
        // Change request scenario: partner with no stable eventId
        _hashService.Setup(h => h.Compute(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>()))
            .Returns("contenthash456");

        _eventRepo.Setup(r => r.ExistsByContentHashAsync("contenthash456", default))
            .ReturnsAsync(true);

        var handler = CreateHandler();
        var result = await handler.Handle(BuildCommand(eventId: null), default);

        Assert.Equal(EventIngestionResult.Duplicate, result.Result);

        // EventId check should be skipped when no eventId provided
        _eventRepo.Verify(r => r.ExistsByExternalEventIdAsync(
            It.IsAny<string>(), It.IsAny<string>(), default), Times.Never);

        // Rejected event still persisted for audit
        _eventRepo.Verify(r => r.AddAsync(
            It.Is<ShipmentEvent>(e => !e.IsAccepted), default), Times.Once);
    }

    [Fact]
    public async Task Handle_OutOfOrderEvent_IsAcceptedButDoesNotChangeState()
    {
        var laterTime = DateTimeOffset.UtcNow.AddHours(-1);
        var earlierTime = DateTimeOffset.UtcNow.AddHours(-3);

        _hashService.Setup(h => h.Compute(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>()))
            .Returns("hashXYZ");

        _eventRepo.Setup(r => r.ExistsByExternalEventIdAsync("dhl", "evt-001", default))
            .ReturnsAsync(false);
        _eventRepo.Setup(r => r.ExistsByContentHashAsync("hashXYZ", default))
            .ReturnsAsync(false);

        // Existing shipment already at IN_TRANSIT from a later event
        var existingShipment = Shipment.Create("ship-001", ShipmentStatus.IN_TRANSIT, laterTime);
        _shipmentRepo.Setup(r => r.GetByShipmentIdAsync("ship-001", default))
            .ReturnsAsync(existingShipment);

        var handler = CreateHandler();
        var result = await handler.Handle(BuildCommand(
            status: "LABEL_CREATED",
            occurredAt: earlierTime), default);

        Assert.Equal(EventIngestionResult.Accepted, result.Result);
        Assert.False(result.StateChanged);
    }

    [Fact]
    public async Task Handle_ChangeRequest_SameContentDifferentReceivedAt_DetectedAsDuplicate()
    {
        // The critical change request test:
        // Same event resent with different receivedAt must be caught by content hash
        var occurredAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
        var location = "Amsterdam";

        _hashService.Setup(h => h.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, location))
            .Returns("stablehash");

        _eventRepo.Setup(r => r.ExistsByContentHashAsync("stablehash", default))
            .ReturnsAsync(true);

        var handler = CreateHandler();

        // Resend with no eventId and different receivedAt
        var cmd = new IngestShipmentEventCommand(
            EventId: null,
            Partner: "dhl",
            ShipmentId: "ship-001",
            Status: "IN_TRANSIT",
            OccurredAt: occurredAt,
            ReceivedAt: DateTimeOffset.UtcNow.AddMinutes(5), // different receivedAt
            Location: location);

        var result = await handler.Handle(cmd, default);

        Assert.Equal(EventIngestionResult.Duplicate, result.Result);

        // Verify hash was computed (receivedAt is NOT a parameter — proves it's excluded)
        _hashService.Verify(h => h.Compute("dhl", "ship-001", "IN_TRANSIT", occurredAt, location), Times.Once);
    }

    [Fact]
    public async Task Handle_ConflictingEvents_SameOccurredAt_FirstWins()
    {
        var sameTime = DateTimeOffset.UtcNow.AddHours(-1);

        _hashService.Setup(h => h.Compute(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>()))
            .Returns("newhash");

        _eventRepo.Setup(r => r.ExistsByExternalEventIdAsync(It.IsAny<string>(), It.IsAny<string>(), default))
            .ReturnsAsync(false);
        _eventRepo.Setup(r => r.ExistsByContentHashAsync("newhash", default))
            .ReturnsAsync(false);

        // Existing shipment already at IN_TRANSIT at same time
        var existing = Shipment.Create("ship-001", ShipmentStatus.IN_TRANSIT, sameTime);
        _shipmentRepo.Setup(r => r.GetByShipmentIdAsync("ship-001", default))
            .ReturnsAsync(existing);

        var handler = CreateHandler();
        var result = await handler.Handle(BuildCommand(
            eventId: "evt-002",
            status: "DELIVERY_EXCEPTION",
            occurredAt: sameTime), default);

        // Accepted but state did not change — first-wins on tie
        Assert.Equal(EventIngestionResult.Accepted, result.Result);
        Assert.False(result.StateChanged);
        Assert.Equal("IN_TRANSIT", result.CurrentStatus);
    }
}