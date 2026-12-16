using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services.Interfaces;

namespace UrbanHazardMap.Services
{
    public class VolunteerEventService: IVolunteerEventService
    {
        private const int MaxJoinAttempts = 3;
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

            // One query: WHERE "IssueReportId" = ANY(@ids) ... GROUP BY "IssueReportId"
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
            // When two requests collide, the database rejects one of them. Trying again
            // gives the accurate answer (joined, already joined or full).
            for (var attempt = 1; attempt <= MaxJoinAttempts; attempt++)
            {
                try
                {
                    return await TryJoinAsync(eventId, userId);
                }
                catch (Exception exception) when (FindSqlState(exception) == PostgresErrorCodes.UniqueViolation)
                {
                    // The same user clicked "Join" twice.
                    return JoinResult.AlreadyJoined;
                }
                catch (Exception exception) when (FindSqlState(exception) == PostgresErrorCodes.SerializationFailure)
                {
                    _context.ChangeTracker.Clear();
                }
            }

            // Still colliding after several attempts: the event is very busy.
            return JoinResult.Full;
        }

        private async Task<JoinResult> TryJoinAsync(int eventId, string userId)
        {
            // Serializable: if two people take the last spot at the same moment,
            // the database lets only one of the two transactions succeed.
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var volunteerEvent = await _context.VolunteerEvents
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == eventId);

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

            if (volunteerEvent.MaxParticipants.HasValue)
            {
                var taken = await _context.EventParticipants
                    .CountAsync(p => p.VolunteerEventId == eventId);

                if (taken >= volunteerEvent.MaxParticipants.Value)
                {
                    return JoinResult.Full;
                }
            }

            _context.EventParticipants.Add(new EventParticipant
            {
                VolunteerEventId = eventId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return JoinResult.Joined;
        }

        public async Task<int> CreateAsync(int reportId, string title, string description,
            DateTime eventDate, int? maxParticipants, string? createdById)
        {
            var report = await _context.IssueReports
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null || report.Status != ReportStatus.Approved)
            {
                throw new ArgumentException(
                    "Events can only be organised for approved reports.", nameof(reportId));
            }

            // The form sends the date as UTC. PostgreSQL stores
            // "timestamp with time zone", so the Kind has to be Utc.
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
                MaxParticipants = maxParticipants,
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
                // A double click: the other request already removed the row.
            }

            return true;
        }

        // The database error is usually wrapped inside other exceptions.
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
