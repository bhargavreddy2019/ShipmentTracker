using MediatR;
using Microsoft.AspNetCore.Mvc;
using ShipmentTracker.Application.DTOs;
using ShipmentTracker.Application.Queries.GetShipment;
using ShipmentTracker.Application.Queries.GetShipmentHistory;

namespace ShipmentTracker.WebApi.Controllers;

[ApiController]
[Route("shipments")]
[Produces("application/json")]
public class ShipmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ShipmentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{shipmentId}")]
    public async Task<IActionResult> GetShipment(string shipmentId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetShipmentQuery(shipmentId), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{shipmentId}/events")]
    public async Task<IActionResult> GetShipmentHistory(string shipmentId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetShipmentHistoryQuery(shipmentId), cancellationToken);
        return Ok(result);
    }
}