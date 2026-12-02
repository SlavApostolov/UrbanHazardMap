using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.ViewModels
{
    public class MyReportViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ReportStatus Status { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? RejectionReason { get; set; }
        public List<Category> Categories { get; set; } = new List<Category>();
    }
}