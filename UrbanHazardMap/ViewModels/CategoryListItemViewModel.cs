namespace UrbanHazardMap.ViewModels
{
    public class CategoryListItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Color { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;
    }
}
