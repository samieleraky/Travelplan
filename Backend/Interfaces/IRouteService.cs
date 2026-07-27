using Backend.DTOs;

namespace Backend.Interfaces
{
    public interface IRouteService
    {
        Task<RouteResponseDto> GetRouteAsync(RouteRequestDto request);
    }
}
