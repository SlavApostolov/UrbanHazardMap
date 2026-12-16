namespace UrbanHazardMap.ViewModels
{
    // Holds only counts and yes/no flags about participants, never their names or emails (NFR-09).
    public class VolunteerEventDetailsViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public int ReportId { get; set; }
        public string ReportTitle { get; set; } = string.Empty;
        public int? MaxParticipants { get; set; }
        public int ParticipantCount { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool HasJoined { get; set; }
        public bool IsPast { get; set; }

        public bool IsFull => MaxParticipants.HasValue && ParticipantCount >= MaxParticipants.Value;
    }
}
