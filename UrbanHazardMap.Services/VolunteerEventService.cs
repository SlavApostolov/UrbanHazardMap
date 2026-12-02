using Microsoft.EntityFrameworkCore;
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
               .ToListAsync();
        }
    }
}
