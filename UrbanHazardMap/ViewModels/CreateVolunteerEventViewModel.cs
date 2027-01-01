using System.ComponentModel.DataAnnotations;

namespace UrbanHazardMap.ViewModels
{
    // Only basic checks here,
    // rules are in the service
    public class CreateVolunteerEventViewModel
    {
        public int ReportId { get; set; }

        // Only for display
        public string? ReportTitle { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Description { get; set; } = string.Empty;

        // Nullable so Required works
        [Required]
        [Display(Name = "Date and time (UTC)")]
        public DateTime? EventDate { get; set; }

        // Volunteers needed for the event
        [Required(ErrorMessage = "Enter the minimum number of volunteers.")]
        [Range(1, 1000)]
        [Display(Name = "Maximum participants")]
        public int? MinParticipants { get; set; }
    }
}
