using Backend.Data;
using Backend.DTOs;
using Backend.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class PlaceService : IPlaceService
{
    private readonly ViaGooDbContext _context;

    public PlaceService(ViaGooDbContext context)
    {
        _context = context;
    }

    public async Task<List<PlaceDto>> SearchAsync(string query)
    {
        return await _context.Places
            .Where(p => p.Name.ToLower().Contains(query.ToLower()))
            .OrderBy(p => p.Name)
            .Select(p => new PlaceDto
            {
                Name = p.Name,
                Latitude = p.Latitude,
                Longitude = p.Longitude
            })
            .ToListAsync();
    }
}