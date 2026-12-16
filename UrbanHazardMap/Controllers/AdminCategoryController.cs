using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using UrbanHazardMap.Data;
using UrbanHazardMap.Infrastructure;
using UrbanHazardMap.Services.Interfaces;
using UrbanHazardMap.ViewModels;

namespace UrbanHazardMap.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    public class AdminCategoryController : Controller
    {
        private readonly ICatalogService _catalogService;

        public AdminCategoryController(ICatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _catalogService.GetCategoriesAsync();

            var model = categories.Select(category => new CategoryListItemViewModel
            {
                Id = category.Id,
                Title = category.Title,
                Description = category.Description,
                Color = category.MarkedHexColor,
                InstitutionName = category.Institution.Name
            }).ToList();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new CategoryFormViewModel();
            await LoadInstitutionsAsync(model, categoryId: null);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadInstitutionsAsync(model, categoryId: null);
                return View(model);
            }

            try
            {
                await _catalogService.CreateCategoryAsync(
                    model.Title, model.Description, model.Color, model.InstitutionId!.Value);
            }
            catch (ArgumentException exception)
            {
                ModelState.AddServiceError(exception);
                await LoadInstitutionsAsync(model, categoryId: null);
                return View(model);
            }

            TempData["Message"] = $"Category \"{model.Title.Trim()}\" was added.";
            TempData["MessageType"] = "success";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _catalogService.GetCategoryByIdAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            var model = new CategoryFormViewModel
            {
                Id = category.Id,
                Title = category.Title,
                Description = category.Description,
                Color = category.MarkedHexColor,
                InstitutionId = category.InstitutionId
            };

            await LoadInstitutionsAsync(model, categoryId: id);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
        {
            // The id always comes from the route.
            model.Id = id;

            if (!ModelState.IsValid)
            {
                await LoadInstitutionsAsync(model, categoryId: id);
                return View(model);
            }

            try
            {
                var updated = await _catalogService.UpdateCategoryAsync(
                    id, model.Title, model.Description, model.Color, model.InstitutionId!.Value);

                if (!updated)
                {
                    return NotFound();
                }
            }
            catch (ArgumentException exception)
            {
                ModelState.AddServiceError(exception);
                await LoadInstitutionsAsync(model, categoryId: id);
                return View(model);
            }

            TempData["Message"] = $"Category \"{model.Title.Trim()}\" was updated.";
            TempData["MessageType"] = "success";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadInstitutionsAsync(CategoryFormViewModel model, int? categoryId)
        {
            var institutions = await _catalogService.GetInstitutionsForCategoryFormAsync(categoryId);

            model.AvailableInstitutions = institutions
                .Select(institution => new SelectListItem(
                    $"{institution.Name} ({institution.Abbreviation})",
                    institution.Id.ToString()))
                .ToList();
        }
    }
}
