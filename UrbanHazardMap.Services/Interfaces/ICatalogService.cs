using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.Services.Interfaces
{
    // Institutions and categories for admin
    // No delete, reports use them
    // Errors throw ArgumentException
    public interface ICatalogService
    {
        Task<List<Institution>> GetInstitutionsAsync();

        Task<Institution?> GetInstitutionByIdAsync(int id);

        Task<int> CreateInstitutionAsync(string name, string abbreviation, string contactEmail, string phone);

        // False if not found
        Task<bool> UpdateInstitutionAsync(int id, string name, string abbreviation, string contactEmail, string phone);

        Task<List<Category>> GetCategoriesAsync();

        Task<Category?> GetCategoryByIdAsync(int id);

        // Free institutions + the current one
        Task<List<Institution>> GetInstitutionsForCategoryFormAsync(int? categoryId = null);

        Task<int> CreateCategoryAsync(string title, string? description, string color, int institutionId);

        // False if not found
        Task<bool> UpdateCategoryAsync(int id, string title, string? description, string color, int institutionId);
    }
}
