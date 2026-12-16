namespace UrbanHazardMap.ViewModels
{
    public class VolunteerEventListViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public DateTime EventDate { get; set; }
        public int ReportId { get; set; }
        public string ReportTitle { get; set; } = string.Empty;
        public int? MaxParticipants { get; set; }
        public int ParticipantCount { get; set; }
    }
}
