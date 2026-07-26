using Backend.DTOs;

namespace Backend.Interfaces
{// IPlaceService defines the contract for a service that provides place-related operations.
    public interface IPlaceService
    {
        Task<List<PlaceDto>>SearchAsync(string query);
    }
}
