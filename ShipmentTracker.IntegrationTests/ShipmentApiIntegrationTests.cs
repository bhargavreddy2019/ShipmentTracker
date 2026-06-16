using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ShipmentTracker.IntegrationTests;

public class ShipmentApiIntegrationTests : IClassFixture<ShipmentTrackerWebFactory>
{
    private readonly HttpClient _client;

    public ShipmentApiIntegrationTests(ShipmentTrackerWebFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static object BuildEvent(
        string? eventId = "evt-001",
        string partner = "dhl",
        string shipmentId = "ship-001",
        string status = "IN_TRANSIT",
        string? occurredAt = null,
        string? location = "Amsterdam") =>
        new
        {
            eventId,
            partner,
            shipmentId,
            status,
            occurredAt = occurredAt ?? DateTimeOffset.UtcNow.AddMinutes(-10).ToString("O"),
            receivedAt = DateTimeOffset.UtcNow.ToString("O"),
            location
        };

    // ---------------------------------------------------------------
    // Health
    // ---------------------------------------------------------------
    [Fact]
    public async Task GET_Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body);
    }

    // ---------------------------------------------------------------
    // Happy path
    // ---------------------------------------------------------------
    [Fact]
    public async Task POST_ShipmentEvents_NewEvent_Returns200AndAcceptedWithStateChange()
    {
        var payload = BuildEvent(
            eventId: $"evt-{Guid.NewGuid()}",
            shipmentId: $"ship-{Guid.NewGuid()}");

        var response = await _client.PostAsJsonAsync("/shipment-events", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("AcceptedWithStateChange", body);
    }

    // ---------------------------------------------------------------
    // Duplicate by eventId
    // ---------------------------------------------------------------
    [Fact]
    public async Task POST_ShipmentEvents_DuplicateEventId_Returns409()
    {
        var payload = BuildEvent(
            eventId: $"evt-{Guid.NewGuid()}",
            shipmentId: $"ship-{Guid.NewGuid()}");

        // First ingest
        await _client.PostAsJsonAsync("/shipment-events", payload);

        // Second ingest — duplicate
        var response = await _client.PostAsJsonAsync("/shipment-events", payload);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Duplicate", body);
    }

    // ---------------------------------------------------------------
    // Change request: unstable eventId partner
    // ---------------------------------------------------------------
    [Fact]
    public async Task POST_ShipmentEvents_NoEventId_SameContent_DifferentReceivedAt_Returns409()
    {
        var shipmentId = $"ship-{Guid.NewGuid()}";
        var occurredAt = DateTimeOffset.UtcNow.AddMinutes(-20).ToString("O");

        // First send
        var first = new
        {
            partner = "unstable-courier",
            shipmentId,
            status = "IN_TRANSIT",
            occurredAt,
            receivedAt = DateTimeOffset.UtcNow.AddMinutes(-5).ToString("O"),
            location = "Cape Town"
        };
        await _client.PostAsJsonAsync("/shipment-events", first);

        // Resend same content with different receivedAt
        var second = new
        {
            partner = "unstable-courier",
            shipmentId,
            status = "IN_TRANSIT",
            occurredAt,
            receivedAt = DateTimeOffset.UtcNow.ToString("O"), // different receivedAt
            location = "Cape Town"
        };
        var response = await _client.PostAsJsonAsync("/shipment-events", second);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Duplicate", body);
    }

    // ---------------------------------------------------------------
    // Out-of-order event
    // ---------------------------------------------------------------
    [Fact]
    public async Task POST_ShipmentEvents_OutOfOrderEvent_AcceptedButStateUnchanged()
    {
        var shipmentId = $"ship-{Guid.NewGuid()}";
        var later = DateTimeOffset.UtcNow.AddHours(-1).ToString("O");
        var earlier = DateTimeOffset.UtcNow.AddHours(-3).ToString("O");

        // First: IN_TRANSIT at later time
        await _client.PostAsJsonAsync("/shipment-events",
            BuildEvent(eventId: $"evt-{Guid.NewGuid()}", shipmentId: shipmentId,
                status: "IN_TRANSIT", occurredAt: later));

        // Then: LABEL_CREATED at earlier time (out-of-order)
        var response = await _client.PostAsJsonAsync("/shipment-events",
            BuildEvent(eventId: $"evt-{Guid.NewGuid()}", shipmentId: shipmentId,
                status: "LABEL_CREATED", occurredAt: earlier));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Accepted", body);
        Assert.Contains("false", body);

        // Verify state is still IN_TRANSIT
        var shipmentResponse = await _client.GetAsync($"/shipments/{shipmentId}");
        var shipmentBody = await shipmentResponse.Content.ReadAsStringAsync();
        Assert.Contains("IN_TRANSIT", shipmentBody);
    }

    // ---------------------------------------------------------------
    // Conflicting updates — same occurredAt, first wins
    // ---------------------------------------------------------------
    [Fact]
    public async Task POST_ShipmentEvents_ConflictingEvents_SameOccurredAt_FirstWins()
    {
        var shipmentId = $"ship-{Guid.NewGuid()}";
        var sameTime = DateTimeOffset.UtcNow.AddHours(-1).ToString("O");

        // First event: IN_TRANSIT
        await _client.PostAsJsonAsync("/shipment-events",
            BuildEvent(eventId: $"evt-{Guid.NewGuid()}", shipmentId: shipmentId,
                status: "IN_TRANSIT", occurredAt: sameTime));

        // Second event: DELIVERY_EXCEPTION at same time
        var response = await _client.PostAsJsonAsync("/shipment-events",
            BuildEvent(eventId: $"evt-{Guid.NewGuid()}", shipmentId: shipmentId,
                status: "DELIVERY_EXCEPTION", occurredAt: sameTime));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("false", body); // stateChanged = false

        // State should still be IN_TRANSIT — first wins
        var shipmentResponse = await _client.GetAsync($"/shipments/{shipmentId}");
        var shipmentBody = await shipmentResponse.Content.ReadAsStringAsync();
        Assert.Contains("IN_TRANSIT", shipmentBody);
    }

    // ---------------------------------------------------------------
    // GET shipment — not found
    // ---------------------------------------------------------------
    [Fact]
    public async Task GET_Shipment_NotFound_Returns404()
    {
        var response = await _client.GetAsync("/shipments/does-not-exist-xyz");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------------------------------------------------------------
    // GET shipment history — audit trail includes rejected events
    // ---------------------------------------------------------------
    [Fact]
    public async Task GET_ShipmentHistory_ShowsAcceptedAndRejectedEvents()
    {
        var shipmentId = $"ship-{Guid.NewGuid()}";
        var payload = BuildEvent(
            eventId: $"evt-{Guid.NewGuid()}",
            shipmentId: shipmentId);

        await _client.PostAsJsonAsync("/shipment-events", payload);
        await _client.PostAsJsonAsync("/shipment-events", payload); // duplicate

        var response = await _client.GetAsync($"/shipments/{shipmentId}/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("shipmentId", body);
        Assert.Contains("isAccepted", body);
        Assert.Contains("rejectionReason", body);
    }

    // ---------------------------------------------------------------
    // Validation
    // ---------------------------------------------------------------
    [Fact]
    public async Task POST_ShipmentEvents_InvalidStatus_Returns400()
    {
        var payload = BuildEvent(status: "INVALID_STATUS");
        var response = await _client.PostAsJsonAsync("/shipment-events", payload);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}