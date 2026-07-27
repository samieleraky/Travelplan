using Backend.DTOs;
using Backend.Interfaces;

namespace Backend.Services;

public class PlaceService : IPlaceService
{
    public Task<List<PlaceDto>> SearchAsync(string query)
    {
        var places = new List<PlaceDto>
        {
            new()
            {
                Name = "Costa Adeje",
                Latitude = 28.1225,
                Longitude = -16.7260
            },

            new()
            {
                Name = "Los Cristianos",
                Latitude = 28.0497,
                Longitude = -16.7205
            },

            new()
            {
                Name = "Santa Cruz",
                Latitude = 28.4636,
                Longitude = -16.2518
            }
        };

        return Task.FromResult(
            places
                .Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList());
    }
}