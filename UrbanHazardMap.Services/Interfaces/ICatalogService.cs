using UrbanHazardMap.Data.Models;

namespace UrbanHazardMap.Services.Interfaces
{
    // Admin management of institutions and categories (FR-16).
    // There is no delete on purpose: reports depend on categories and institutions.
    // Rule violations throw ArgumentException; its ParamName names the form field.
    public interface ICatalogService
    {
        Task<List<Institution>> GetInstitutionsAsync();

        Task<Institution?> GetInstitutionByIdAsync(int id);

        Task<int> CreateInstitutionAsync(string name, string abbreviation, string contactEmail, string phone);

        // Returns false when the institution does not exist.
        Task<bool> UpdateInstitutionAsync(int id, string name, string abbreviation, string contactEmail, string phone);

        Task<List<Category>> GetCategoriesAsync();

        Task<Category?> GetCategoryByIdAsync(int id);

        // Institutions without a category, plus the one of the category being edited.
        Task<List<Institution>> GetInstitutionsForCategoryFormAsync(int? categoryId = null);

        Task<int> CreateCategoryAsync(string title, string? description, string color, int institutionId);

        // Returns false when the category does not exist.
        Task<bool> UpdateCategoryAsync(int id, string title, string? description, string color, int institutionId);
    }
}
