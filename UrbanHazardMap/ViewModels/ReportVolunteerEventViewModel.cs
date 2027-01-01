namespace UrbanHazardMap.ViewModels
{
    // Event shown on report page
    public class ReportVolunteerEventViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public int MinParticipants { get; set; }
        public int ParticipantCount { get; set; }
    }
}
