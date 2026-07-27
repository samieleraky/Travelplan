using Backend.DTOs;
using Backend.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RouteController : ControllerBase
{
    private readonly IRouteService _routeService;

    public RouteController(IRouteService routeService)
    {
        _routeService = routeService;
    }

    [HttpPost]
    public async Task<IActionResult> GetRoute([FromBody] RouteRequestDto request)
    {
        var result = await _routeService.GetRouteAsync(request);

        return Ok(result);
    }
}