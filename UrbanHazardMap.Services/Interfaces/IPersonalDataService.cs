namespace UrbanHazardMap.Services
{
    public interface IPersonalDataService
    {
        // Collects the data the application keeps about one user (GDPR, NFR-16).
        Task<PersonalDataExport> GetAsync(string userId);
    }
}
