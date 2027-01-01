using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.Services.Interfaces
{
    public interface IVolunteerEventService
    {
        Task<List<VolunteerEvent>> GetUpcomingAsync();

        Task<VolunteerEvent?> GetByIdAsync(int id);

        Task<JoinResult> JoinAsync(int eventId, string userId);

        Task<bool> LeaveAsync(int eventId, string userId);

        // Throws if report is not approved
        // or date is in the past. Returns id
        Task<int> CreateAsync(int reportId, string title, string description,
            DateTime eventDate, int minParticipants, string? createdById);

        // Upcoming events for a report
        Task<List<VolunteerEvent>> GetUpcomingByReportAsync(int reportId);

        // Event count per report
        // Reports with no events are skipped
        Task<Dictionary<int, int>> GetUpcomingCountsAsync(IEnumerable<int> reportIds);
    }
}
