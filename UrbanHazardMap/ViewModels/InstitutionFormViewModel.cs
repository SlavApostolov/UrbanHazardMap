using System.ComponentModel.DataAnnotations;

namespace UrbanHazardMap.ViewModels
{
    // Create and Edit form for an institution (admin).
    public class InstitutionFormViewModel
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Abbreviation { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(256)]
        [Display(Name = "Contact email")]
        public string ContactEmail { get; set; } = string.Empty;

        [Required]
        [Phone]
        [MaxLength(30)]
        public string Phone { get; set; } = string.Empty;
    }
}
