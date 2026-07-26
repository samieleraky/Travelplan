using Backend.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    
    public class PlacesController: ControllerBase
    {
        private readonly IPlaceService _placeService;

        public PlacesController(IPlaceService placeService)
        {
            _placeService = placeService;
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search(string query)
        {
            var result = await _placeService.SearchAsync(query);
            return Ok(result);
        }


    }
}
