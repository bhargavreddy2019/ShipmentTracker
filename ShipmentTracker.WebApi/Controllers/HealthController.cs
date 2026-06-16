using Microsoft.AspNetCore.Mvc;
using ShipmentTracker.Infrastructure.Persistence;

namespace ShipmentTracker.WebApi.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
                return StatusCode(503, new { status = "Unhealthy", detail = "Database unreachable" });

            return Ok(new { status = "Healthy", timestamp = DateTimeOffset.UtcNow });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { status = "Unhealthy", detail = ex.Message });
        }
    }
}