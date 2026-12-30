using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace UrbanHazardMap.Data.Models
{
    public class VolunteerEvent
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; }

        [Required] 
        [MaxLength(255)]
        public string Description { get; set; }

        [Required]
        public DateTime EventDate { get; set; }
        public int MinParticipants { get; set; } = 1;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? CreatedById { get; set; }
        public IdentityUser? CreatedBy { get; set; }

        public int IssueReportId { get; set; }
        [Required]
        public IssueReport IssueReport { get; set; }

        public ICollection<EventParticipant> Participants { get; set; } = new List<EventParticipant>();
    }
}
