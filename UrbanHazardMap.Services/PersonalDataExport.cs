namespace UrbanHazardMap.Services
{
    public class PersonalDataExport
    {
        public List<PersonalDataReport> Reports { get; set; } = new();

        public List<PersonalDataConfirmation> Confirmations { get; set; } = new();

        public List<PersonalDataEventSignUp> EventSignUps { get; set; } = new();

        public List<PersonalDataOrganisedEvent> OrganisedEvents { get; set; } = new();
    }

    public class PersonalDataReport
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? RejectionReason { get; set; }
        public bool HasPhoto { get; set; }
    }

    public class PersonalDataConfirmation
    {
        public string ReportTitle { get; set; } = string.Empty;
        public DateTime ConfirmedAt { get; set; }
    }

    public class PersonalDataEventSignUp
    {
        public string EventTitle { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public DateTime JoinedAt { get; set; }
    }

    public class PersonalDataOrganisedEvent
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public int? MaxParticipants { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
