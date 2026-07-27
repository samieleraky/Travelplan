using Backend.Models;

namespace Backend.Data;

public static class DataSeeder
{
    public static void Seed(ViaGooDbContext context)
    {
        if (context.Places.Any())
            return;

        var places = new List<Place>
        {
            new()
            {
                Name = "Santa Cruz de Tenerife",
                Latitude = 28.4636,
                Longitude = -16.2518,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "La Laguna",
                Latitude = 28.4874,
                Longitude = -16.3159,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Costa Adeje",
                Latitude = 28.1225,
                Longitude = -16.7260,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Los Cristianos",
                Latitude = 28.0497,
                Longitude = -16.7205,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Playa de las Américas",
                Latitude = 28.0588,
                Longitude = -16.7290,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Puerto de la Cruz",
                Latitude = 28.4134,
                Longitude = -16.5452,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Los Gigantes",
                Latitude = 28.2415,
                Longitude = -16.8413,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Garachico",
                Latitude = 28.3723,
                Longitude = -16.7658,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "El Médano",
                Latitude = 28.0456,
                Longitude = -16.5368,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Candelaria",
                Latitude = 28.3547,
                Longitude = -16.3718,
                Category = "City",
                Country = "Spain"
            },

            new()
            {
                Name = "Tenerife South Airport",
                Latitude = 28.0445,
                Longitude = -16.5725,
                Category = "Airport",
                Country = "Spain"
            },

            new()
            {
                Name = "Tenerife North Airport",
                Latitude = 28.4827,
                Longitude = -16.3415,
                Category = "Airport",
                Country = "Spain"
            },

            new()
            {
                Name = "Teide Cable Car",
                Latitude = 28.2550,
                Longitude = -16.6250,
                Category = "Attraction",
                Country = "Spain"
            },

            new()
            {
                Name = "Siam Park",
                Latitude = 28.0714,
                Longitude = -16.7268,
                Category = "Attraction",
                Country = "Spain"
            },

            new()
            {
                Name = "Loro Parque",
                Latitude = 28.4080,
                Longitude = -16.5646,
                Category = "Attraction",
                Country = "Spain"
            }
        };

        context.Places.AddRange(places);
        context.SaveChanges();
    }
}