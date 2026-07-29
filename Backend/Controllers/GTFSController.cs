using Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GTFSController : ControllerBase
{
    private readonly GTFSService _gtfs;

    public GTFSController(GTFSService gtfs)
    {
        _gtfs = gtfs;
    }

    [HttpGet("stops")]
    public IActionResult GetStops()
    {
        return Ok(_gtfs.Stops.Take(20));
    }
}