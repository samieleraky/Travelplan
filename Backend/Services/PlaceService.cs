using Backend.Data;
using Backend.DTOs;
using Backend.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class PlaceService : IPlaceService
{
    private readonly ViaGooDbContext _context;
    private readonly GTFSService _gtfsService;

    public PlaceService(ViaGooDbContext context, GTFSService gtfsService)
    {
        _context = context;
        _gtfsService = gtfsService;
    }

    public async Task<List<PlaceDto>> SearchAsync(string query)
    {
        // Kendte "toursite"-steder fra databasen
        var dbPlaces = await _context.Places
            .Where(p => p.Name.ToLower().Contains(query.ToLower()))
            .OrderBy(p => p.Name)
            .Select(p => new PlaceDto
            {
                Name = p.Name,
                Latitude = p.Latitude,
                Longitude = p.Longitude
            })
            .ToListAsync();

        // Faktiske busstoppesteder fra GTFS
        var gtfsStops = _gtfsService
            .SearchStopsByName(query, 10)
            .Select(s => new PlaceDto
            {
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude
            });

        return dbPlaces
            .Concat(gtfsStops)
            .GroupBy(p => p.Name) // undgå at vise samme navn to gange
            .Select(g => g.First())
            .OrderBy(p => p.Name)
            .ToList();
    }
}