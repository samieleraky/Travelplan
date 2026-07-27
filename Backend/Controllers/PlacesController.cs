using Backend.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlacesController : ControllerBase
{//Når React kalder GET /api/places/search?query=Costa
    private readonly IPlaceService _placeService;

    public PlacesController(IPlaceService placeService)
    {
        _placeService = placeService;
    }
    //kommer det ind her [HttpGet("search). Denne linje [FromQuery] string query læser URL parametere
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return BadRequest("Query is required.");

        var result = await _placeService.SearchAsync(query);

        return Ok(result);
    }
}