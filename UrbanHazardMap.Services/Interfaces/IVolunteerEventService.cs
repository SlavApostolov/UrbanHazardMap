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

        // Upcoming events of one report, soonest first, with their participants loaded.
        Task<List<VolunteerEvent>> GetUpcomingByReportAsync(int reportId);

        // Number of upcoming events per report id, in one grouped query.
        // Reports without upcoming events are not in the dictionary.
        Task<Dictionary<int, int>> GetUpcomingCountsAsync(IEnumerable<int> reportIds);
    }
}
