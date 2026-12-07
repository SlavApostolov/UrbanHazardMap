using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.Services.Interfaces
{
    public interface IVolunteerEventService
    {
        Task<List<VolunteerEvent>> GetUpcomingAsync();

        Task<VolunteerEvent?> GetByIdAsync(int id);

        Task<JoinResult> JoinAsync(int eventId, string userId);

        Task<bool> LeaveAsync(int eventId, string userId);
    }
}
