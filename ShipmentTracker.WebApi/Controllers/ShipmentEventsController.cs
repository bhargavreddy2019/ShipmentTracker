using MediatR;
using Microsoft.AspNetCore.Mvc;
using ShipmentTracker.Application.Commands.IngestEvent;
using ShipmentTracker.Domain.Enums;

namespace ShipmentTracker.WebApi.Controllers;

[ApiController]
[Route("shipment-events")]
[Produces("application/json")]
public class ShipmentEventsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ShipmentEventsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> IngestEvent(
        [FromBody] IngestEventRequest request,
        CancellationToken cancellationToken)
    {
        var command = new IngestShipmentEventCommand(
            EventId: request.EventId,
            Partner: request.Partner,
            ShipmentId: request.ShipmentId,
            Status: request.Status,
            OccurredAt: request.OccurredAt,
            ReceivedAt: request.ReceivedAt ?? DateTimeOffset.UtcNow,
            Location: request.Location
        );

        var result = await _mediator.Send(command, cancellationToken);

        var response = new IngestEventResponse
        {
            EventId = result.EventId,
            ShipmentId = result.ShipmentId,
            Result = result.Result.ToString(),
            CurrentStatus = result.CurrentStatus,
            Message = result.Message,
            StateChanged = result.StateChanged
        };

        return result.Result == EventIngestionResult.Duplicate
            ? Conflict(response)
            : Ok(response);
    }
}

public class IngestEventRequest
{
    public string? EventId { get; set; }
    public string Partner { get; set; } = string.Empty;
    public string ShipmentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    public string? Location { get; set; }
}

public class IngestEventResponse
{
    public Guid EventId { get; set; }
    public string ShipmentId { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string? CurrentStatus { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool StateChanged { get; set; }
}