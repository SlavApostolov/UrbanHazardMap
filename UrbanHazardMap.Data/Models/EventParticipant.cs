using Microsoft.AspNetCore.Identity;

namespace UrbanHazardMap.Data.Models
{
    public class EventParticipant
    {
        public int Id { get; set; }
        public int VolunteerEventId { get; set; }
        public VolunteerEvent? VolunteerEvent { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
