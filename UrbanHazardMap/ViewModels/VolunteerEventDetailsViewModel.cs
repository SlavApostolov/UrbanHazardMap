namespace UrbanHazardMap.ViewModels
{
    // No names or emails of participants
    public class VolunteerEventDetailsViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public int ReportId { get; set; }
        public string ReportTitle { get; set; } = string.Empty;
        public int MinParticipants { get; set; }
        public int ParticipantCount { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool HasJoined { get; set; }
        public bool IsPast { get; set; }

        public bool HasEnough => ParticipantCount >= MinParticipants;
    }
}
