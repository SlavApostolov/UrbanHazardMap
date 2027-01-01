using Microsoft.EntityFrameworkCore;
using Npgsql;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services.Interfaces;

namespace UrbanHazardMap.Services
{
    public class VolunteerEventService: IVolunteerEventService
    {
        private readonly ApplicationDbContext _context;
        public VolunteerEventService(ApplicationDbContext context)
        {
            _context = context; 
        }

        public async Task<List<VolunteerEvent>> GetUpcomingAsync()
        {
            return await _context.VolunteerEvents
                .Where(volunteerEvent => volunteerEvent.EventDate >= DateTime.UtcNow)
               .OrderBy(volunteerEvent => volunteerEvent.EventDate)
               .Include(volunteerEvent => volunteerEvent.IssueReport)
               .Include(volunteerEvent => volunteerEvent.Participants)
               .ToListAsync();
        }

        public async Task<List<VolunteerEvent>> GetUpcomingByReportAsync(int reportId)
        {
            var now = DateTime.UtcNow;

            return await _context.VolunteerEvents
                .Where(volunteerEvent => volunteerEvent.IssueReportId == reportId
                    && volunteerEvent.EventDate >= now)
                .OrderBy(volunteerEvent => volunteerEvent.EventDate)
                .Include(volunteerEvent => volunteerEvent.Participants)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> GetUpcomingCountsAsync(IEnumerable<int> reportIds)
        {
            var ids = reportIds.Distinct().ToList();

            if (ids.Count == 0)
            {
                return new Dictionary<int, int>();
            }

            var now = DateTime.UtcNow;

            // Count in one query
            return await _context.VolunteerEvents
                .Where(volunteerEvent => ids.Contains(volunteerEvent.IssueReportId)
                    && volunteerEvent.EventDate >= now)
                .GroupBy(volunteerEvent => volunteerEvent.IssueReportId)
                .Select(group => new { ReportId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.ReportId, item => item.Count);
        }

        public async Task<VolunteerEvent?> GetByIdAsync(int id)
        {
            return await _context.VolunteerEvents
                .Include(volunteerEvent => volunteerEvent.IssueReport)
                .Include(volunteerEvent => volunteerEvent.Participants)
                .AsNoTracking()
                .FirstOrDefaultAsync(volunteerEvent => volunteerEvent.Id == id);
        }

        public async Task<JoinResult> JoinAsync(int eventId, string userId)
        {
            try
            {
                return await TryJoinAsync(eventId, userId);
            }
            catch (Exception exception) when (FindSqlState(exception) == PostgresErrorCodes.UniqueViolation)
            {
                // Double click on Join
                return JoinResult.AlreadyJoined;
            }
        }

        private async Task<JoinResult> TryJoinAsync(int eventId, string userId)
        {
            var volunteerEvent = await _context.VolunteerEvents
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (volunteerEvent == null)
            {
                return JoinResult.NotFound;
            }

            if (volunteerEvent.EventDate <= DateTime.UtcNow)
            {
                return JoinResult.EventPassed;
            }

            var alreadyJoined = await _context.EventParticipants
                .AnyAsync(p => p.VolunteerEventId == eventId && p.UserId == userId);

            if (alreadyJoined)
            {
                return JoinResult.AlreadyJoined;
            }

            _context.EventParticipants.Add(new EventParticipant
            {
                VolunteerEventId = eventId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return JoinResult.Joined;
        }

        public async Task<int> CreateAsync(int reportId, string title, string description,
            DateTime eventDate, int minParticipants, string? createdById)
        {
            var report = await _context.IssueReports
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null || report.Status != ReportStatus.Approved)
            {
                throw new ArgumentException(
                    "Events can only be organised for approved reports.", nameof(reportId));
            }

            // PostgreSQL needs
            // UTC dates
            var utcDate = DateTime.SpecifyKind(eventDate, DateTimeKind.Utc);

            if (utcDate <= DateTime.UtcNow)
            {
                throw new ArgumentException(
                    "The event date must be in the future.", nameof(eventDate));
            }

            var volunteerEvent = new VolunteerEvent
            {
                IssueReportId = reportId,
                Title = title,
                Description = description,
                EventDate = utcDate,
                MinParticipants = minParticipants,
                CreatedById = createdById,
                CreatedAt = DateTime.UtcNow
            };

            _context.VolunteerEvents.Add(volunteerEvent);
            await _context.SaveChangesAsync();

            return volunteerEvent.Id;
        }

        public async Task<bool> LeaveAsync(int eventId, string userId)
        {
            var participant = await _context.EventParticipants
                .FirstOrDefaultAsync(p => p.VolunteerEventId == eventId && p.UserId == userId);

            if (participant == null)
            {
                return false;
            }

            _context.EventParticipants.Remove(participant);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Already removed
            }

            return true;
        }

        // Find the database error code
        private static string? FindSqlState(Exception? exception)
        {
            while (exception != null)
            {
                if (exception is PostgresException postgresException)
                {
                    return postgresException.SqlState;
                }

                exception = exception.InnerException;
            }

            return null;
        }
    }
}
