namespace UrbanHazardMap.ViewModels
{
    // One upcoming event in the "Volunteer events" section of a report page.
    public class ReportVolunteerEventViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public int? MaxParticipants { get; set; }
        public int ParticipantCount { get; set; }
    }
}
