using Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransitController : ControllerBase
{
    private readonly TransitPlanner _planner;

    public TransitController(TransitPlanner planner)
    {
        _planner = planner;
    }

    [HttpGet("nearest")]
    public IActionResult GetNearest(
        double lat,
        double lon)
    {
        var stop = _planner.FindNearestStop(lat, lon);

        if (stop == null)
            return NotFound();

        return Ok(stop);
    }
}