using System.ComponentModel.DataAnnotations;

namespace UrbanHazardMap.ViewModels
{
    // Only format and ranges are checked here. The business rules
    // (approved report, date in the future) live in VolunteerEventService.
    public class CreateVolunteerEventViewModel
    {
        public int ReportId { get; set; }

        // Shown on the page only; never trusted from the form.
        public string? ReportTitle { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Description { get; set; } = string.Empty;

        // Nullable so the field starts empty and [Required] can actually fail.
        [Required]
        [Display(Name = "Date and time (UTC)")]
        public DateTime? EventDate { get; set; }

        // Empty means unlimited.
        [Range(1, 1000)]
        [Display(Name = "Maximum participants")]
        public int? MaxParticipants { get; set; }
    }
}
