namespace UrbanHazardMap.ViewModels
{
    public class InstitutionListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Abbreviation { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? CategoryTitle { get; set; }
    }
}
