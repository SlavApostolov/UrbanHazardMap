namespace UrbanHazardMap.Services
{
    public interface IPersonalDataService
    {
        // Gets the user's data
        Task<PersonalDataExport> GetAsync(string userId);
    }
}
