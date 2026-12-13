using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace UrbanHazardMap.ViewModels
{
    // Create and Edit form for a category (admin).
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        [Required]
        [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Use a colour in the format #RRGGBB.")]
        [Display(Name = "Marker colour")]
        public string Color { get; set; } = "#3498DB";

        [Required(ErrorMessage = "Choose an institution.")]
        [Display(Name = "Institution")]
        public int? InstitutionId { get; set; }

        // Only institutions without a category, plus the current one when editing.
        [ValidateNever]
        public List<SelectListItem> AvailableInstitutions { get; set; } = new();
    }
}
