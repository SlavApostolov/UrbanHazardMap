using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.Services.Interfaces
{
    public interface IVolunteerEventService
    {
        Task<List<VolunteerEvent>> GetUpcomingAsync();
    }
}
