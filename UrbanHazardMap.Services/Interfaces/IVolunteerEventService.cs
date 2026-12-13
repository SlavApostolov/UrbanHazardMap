using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.Services.Interfaces
{
    public interface IVolunteerEventService
    {
        Task<List<VolunteerEvent>> GetUpcomingAsync();

        Task<VolunteerEvent?> GetByIdAsync(int id);

        Task<JoinResult> JoinAsync(int eventId, string userId);

        Task<bool> LeaveAsync(int eventId, string userId);

        // Throws ArgumentException when the report does not exist or is not
        // approved, or when the date is not in the future. Returns the new event id.
        Task<int> CreateAsync(int reportId, string title, string description,
            DateTime eventDate, int? maxParticipants, string? createdById);
    }
}
