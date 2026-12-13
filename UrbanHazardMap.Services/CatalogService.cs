using Microsoft.EntityFrameworkCore;
using Npgsql;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services.Interfaces;

namespace UrbanHazardMap.Services
{
    public class CatalogService : ICatalogService
    {
        private readonly ApplicationDbContext _context;

        public CatalogService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- Institutions ----------

        public async Task<List<Institution>> GetInstitutionsAsync()
        {
            return await _context.Institutions
                .Include(institution => institution.Category)
                .AsNoTracking()
                .OrderBy(institution => institution.Name)
                .ToListAsync();
        }

        public async Task<Institution?> GetInstitutionByIdAsync(int id)
        {
            return await _context.Institutions
                .Include(institution => institution.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(institution => institution.Id == id);
        }

        public async Task<int> CreateInstitutionAsync(string name, string abbreviation, string contactEmail, string phone)
        {
            name = name.Trim();
            await EnsureInstitutionNameIsFreeAsync(name, exceptId: null);

            var institution = new Institution
            {
                Name = name,
                Abbreviation = abbreviation.Trim(),
                ContactEmail = contactEmail.Trim(),
                Phone = phone.Trim()
            };

            _context.Institutions.Add(institution);
            await _context.SaveChangesAsync();

            return institution.Id;
        }

        public async Task<bool> UpdateInstitutionAsync(int id, string name, string abbreviation, string contactEmail, string phone)
        {
            var institution = await _context.Institutions.FirstOrDefaultAsync(item => item.Id == id);

            if (institution == null)
            {
                return false;
            }

            name = name.Trim();
            await EnsureInstitutionNameIsFreeAsync(name, exceptId: id);

            institution.Name = name;
            institution.Abbreviation = abbreviation.Trim();
            institution.ContactEmail = contactEmail.Trim();
            institution.Phone = phone.Trim();

            await _context.SaveChangesAsync();
            return true;
        }

        private async Task EnsureInstitutionNameIsFreeAsync(string name, int? exceptId)
        {
            var lowerName = name.ToLower();

            var taken = await _context.Institutions
                .AnyAsync(item => item.Name.ToLower() == lowerName && item.Id != exceptId);

            if (taken)
            {
                throw new ArgumentException("An institution with this name already exists.", nameof(name));
            }
        }

        // ---------- Categories ----------

        public async Task<List<Category>> GetCategoriesAsync()
        {
            return await _context.Categories
                .Include(category => category.Institution)
                .AsNoTracking()
                .OrderBy(category => category.Title)
                .ToListAsync();
        }

        public async Task<Category?> GetCategoryByIdAsync(int id)
        {
            return await _context.Categories
                .Include(category => category.Institution)
                .AsNoTracking()
                .FirstOrDefaultAsync(category => category.Id == id);
        }

        public async Task<List<Institution>> GetInstitutionsForCategoryFormAsync(int? categoryId = null)
        {
            return await _context.Institutions
                .Where(institution => institution.Category == null
                    || (categoryId != null && institution.Category.Id == categoryId))
                .AsNoTracking()
                .OrderBy(institution => institution.Name)
                .ToListAsync();
        }

        public async Task<int> CreateCategoryAsync(string title, string? description, string color, int institutionId)
        {
            title = title.Trim();
            await EnsureCategoryRulesAsync(title, institutionId, exceptId: null);

            var category = new Category
            {
                Title = title,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                MarkedHexColor = color.Trim().ToUpperInvariant(),
                InstitutionId = institutionId
            };

            _context.Categories.Add(category);
            await SaveCategoryAsync();

            return category.Id;
        }

        public async Task<bool> UpdateCategoryAsync(int id, string title, string? description, string color, int institutionId)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(item => item.Id == id);

            if (category == null)
            {
                return false;
            }

            title = title.Trim();
            await EnsureCategoryRulesAsync(title, institutionId, exceptId: id);

            category.Title = title;
            category.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            category.MarkedHexColor = color.Trim().ToUpperInvariant();
            category.InstitutionId = institutionId;

            await SaveCategoryAsync();
            return true;
        }

        private async Task EnsureCategoryRulesAsync(string title, int institutionId, int? exceptId)
        {
            var lowerTitle = title.ToLower();

            // Titles are unique, ignoring upper/lower case.
            var titleTaken = await _context.Categories
                .AnyAsync(item => item.Title.ToLower() == lowerTitle && item.Id != exceptId);

            if (titleTaken)
            {
                throw new ArgumentException("A category with this title already exists.", nameof(title));
            }

            var institutionExists = await _context.Institutions.AnyAsync(item => item.Id == institutionId);

            if (!institutionExists)
            {
                throw new ArgumentException("Choose an existing institution.", nameof(institutionId));
            }

            // Each institution has at most one category. The database enforces this with a
            // unique index; checking first gives the admin a friendly message.
            var institutionTaken = await _context.Categories
                .AnyAsync(item => item.InstitutionId == institutionId && item.Id != exceptId);

            if (institutionTaken)
            {
                throw new ArgumentException("This institution already has a category.", nameof(institutionId));
            }
        }

        // If two admins pick the same institution at the same moment, the unique
        // index rejects the second save; turn that into the same friendly message.
        private async Task SaveCategoryAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new ArgumentException("This institution already has a category.", "institutionId");
            }
        }
    }
}
