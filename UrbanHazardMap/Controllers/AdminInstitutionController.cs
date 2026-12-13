using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UrbanHazardMap.Data;
using UrbanHazardMap.Infrastructure;
using UrbanHazardMap.Services.Interfaces;
using UrbanHazardMap.ViewModels;

namespace UrbanHazardMap.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    public class AdminInstitutionController : Controller
    {
        private readonly ICatalogService _catalogService;

        public AdminInstitutionController(ICatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        public async Task<IActionResult> Index()
        {
            var institutions = await _catalogService.GetInstitutionsAsync();

            var model = institutions.Select(institution => new InstitutionListItemViewModel
            {
                Id = institution.Id,
                Name = institution.Name,
                Abbreviation = institution.Abbreviation,
                ContactEmail = institution.ContactEmail,
                Phone = institution.Phone,
                CategoryTitle = institution.Category?.Title
            }).ToList();

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new InstitutionFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InstitutionFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await _catalogService.CreateInstitutionAsync(
                    model.Name, model.Abbreviation, model.ContactEmail, model.Phone);
            }
            catch (ArgumentException exception)
            {
                ModelState.AddServiceError(exception);
                return View(model);
            }

            TempData["Message"] = $"Institution \"{model.Name.Trim()}\" was added.";
            TempData["MessageType"] = "success";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var institution = await _catalogService.GetInstitutionByIdAsync(id);

            if (institution == null)
            {
                return NotFound();
            }

            return View(new InstitutionFormViewModel
            {
                Id = institution.Id,
                Name = institution.Name,
                Abbreviation = institution.Abbreviation,
                ContactEmail = institution.ContactEmail,
                Phone = institution.Phone
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, InstitutionFormViewModel model)
        {
            // The id always comes from the route.
            model.Id = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var updated = await _catalogService.UpdateInstitutionAsync(
                    id, model.Name, model.Abbreviation, model.ContactEmail, model.Phone);

                if (!updated)
                {
                    return NotFound();
                }
            }
            catch (ArgumentException exception)
            {
                ModelState.AddServiceError(exception);
                return View(model);
            }

            TempData["Message"] = $"Institution \"{model.Name.Trim()}\" was updated.";
            TempData["MessageType"] = "success";
            return RedirectToAction(nameof(Index));
        }
    }
}
