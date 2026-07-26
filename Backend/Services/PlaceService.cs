using Backend.DTOs;
using Backend.Interfaces;

namespace Backend.Services;

public class PlaceService : IPlaceService
{
    public Task<List<PlaceDto>> SearchAsync(string query)
    {
        return Task.FromResult(new List<PlaceDto>());
    }
}