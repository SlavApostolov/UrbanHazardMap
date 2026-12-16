using Microsoft.EntityFrameworkCore;
using UrbanHazardMap.Data;

namespace UrbanHazardMap.Services
{
    public class PersonalDataService : IPersonalDataService
    {
        private readonly ApplicationDbContext _context;

        public PersonalDataService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PersonalDataExport> GetAsync(string userId)
        {
            var reports = await _context.IssueReports
                .AsNoTracking()
                .Where(report => report.ReportedById == userId)
                .OrderBy(report => report.CreatedAt)
                .Select(report => new PersonalDataReport
                {
                    Title = report.Title,
                    Description = report.Description,
                    Status = report.Status.ToString(),
                    CreatedAt = report.CreatedAt,
                    Latitude = report.Latitude,
                    Longitude = report.Longitude,
                    RejectionReason = report.RejectionReason,
                    HasPhoto = report.PhotoPath != null
                })
                .ToListAsync();

            var confirmations = await _context.ReportConfirmations
                .AsNoTracking()
                .Where(confirmation => confirmation.UserId == userId)
                .OrderBy(confirmation => confirmation.CreatedAt)
                .Select(confirmation => new PersonalDataConfirmation
                {
                    ReportTitle = confirmation.IssueReport!.Title,
                    ConfirmedAt = confirmation.CreatedAt
                })
                .ToListAsync();

            var eventSignUps = await _context.EventParticipants
                .AsNoTracking()
                .Where(participant => participant.UserId == userId)
                .OrderBy(participant => participant.JoinedAt)
                .Select(participant => new PersonalDataEventSignUp
                {
                    EventTitle = participant.VolunteerEvent!.Title,
                    EventDate = participant.VolunteerEvent.EventDate,
                    JoinedAt = participant.JoinedAt
                })
                .ToListAsync();

            var organisedEvents = await _context.VolunteerEvents
                .AsNoTracking()
                .Where(volunteerEvent => volunteerEvent.CreatedById == userId)
                .OrderBy(volunteerEvent => volunteerEvent.CreatedAt)
                .Select(volunteerEvent => new PersonalDataOrganisedEvent
                {
                    Title = volunteerEvent.Title,
                    Description = volunteerEvent.Description,
                    EventDate = volunteerEvent.EventDate,
                    MaxParticipants = volunteerEvent.MaxParticipants,
                    CreatedAt = volunteerEvent.CreatedAt
                })
                .ToListAsync();

            return new PersonalDataExport
            {
                Reports = reports,
                Confirmations = confirmations,
                EventSignUps = eventSignUps,
                OrganisedEvents = organisedEvents
            };
        }
    }
}
