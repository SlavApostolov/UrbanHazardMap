using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Services.Interfaces;
using UrbanHazardMap.ViewModels;

namespace UrbanHazardMap.Controllers
{
    public class IssueReportController : Controller
    {
        private readonly IIssueReportService _issueReportService;
        private readonly IPhotoStorageService _photoStorageService;
        private readonly IVolunteerEventService _volunteerEventService;

public IssueReportController(
    IIssueReportService issueReportService,
    IPhotoStorageService photoStorageService,
    IVolunteerEventService volunteerEventService)
{
    _issueReportService = issueReportService;
    _photoStorageService = photoStorageService;
    _volunteerEventService = volunteerEventService;
}

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Create()
        {
            var model = new CreateIssueReportViewModel();
            await LoadCategoriesAsync(model);
            return View(model);
        }

        [Authorize]
        public async Task<IActionResult> Mine()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userReports = await _issueReportService.GetByUserAsync(userId);
            var model = userReports.Select(userReport => new MyReportViewModel
            {
                Id= userReport.Id,
                Title = userReport.Title,
                CreatedAt = userReport.CreatedAt,
                Status = userReport.Status,
                ReviewedAt = userReport.ReviewedAt,
                RejectionReason = userReport.RejectionReason,
                Categories = userReport.Categories.ToList()
            }).ToList();
            return View(model);

        }

        
[HttpPost]
[Authorize]
[ValidateAntiForgeryToken]
[RequestSizeLimit(10_000_000)]
public async Task<IActionResult> Create(
    CreateIssueReportViewModel model)
{
    const long maxPhotoSize = 5 * 1024 * 1024;

    if (model.Photo != null)
    {
        var extension = Path.GetExtension(
            model.Photo.FileName).ToLowerInvariant();

        if (extension != ".jpg" &&
            extension != ".jpeg" &&
            extension != ".png")
        {
            ModelState.AddModelError(
                nameof(model.Photo),
                "Only JPG and PNG photos are allowed.");
        }

        if (model.Photo.Length > maxPhotoSize)
        {
            ModelState.AddModelError(
                nameof(model.Photo),
                "Photo must not exceed 5 MB.");
        }

        if (model.Photo.Length == 0)
        {
            ModelState.AddModelError(
                nameof(model.Photo),
                "The selected photo is empty.");
        }
    }

    if (!ModelState.IsValid)
    {
        await LoadCategoriesAsync(model);
        return View(model);
    }

    var userId = User.FindFirstValue(
        ClaimTypes.NameIdentifier);

    string? photoPath = null;

    if (model.Photo != null)
    {
        try
        {
            await using var stream =
                model.Photo.OpenReadStream();

            photoPath = await _photoStorageService.SaveAsync(
                stream,
                model.Photo.FileName);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(
                nameof(model.Photo),
                ex.Message);

            await LoadCategoriesAsync(model);
            return View(model);
        }
    }

    try
    {
        await _issueReportService.CreateAsync(
            model.Title,
            model.Description,
            model.Latitude!.Value,
            model.Longitude!.Value,
            model.CategoryIds,
            userId,
            photoPath);
    }
    catch (ArgumentException)
    {
        ModelState.AddModelError(
            nameof(model.CategoryIds),
            "One or more selected categories are invalid.");

        await LoadCategoriesAsync(model);
        return View(model);
    }

    return RedirectToAction(nameof(Success));
}

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole(RoleNames.Admin);
            var report = await _issueReportService.GetVisibleByIdAsync(id, userId, isAdmin);

            if (report == null)
            {
                return NotFound();
            }

            var isAuthenticated = userId != null;
            var isOwner = isAuthenticated && report.ReportedById == userId;
            var confirmationCount = await _issueReportService.GetConfirmationCountAsync(id);
            var hasConfirmed = isAuthenticated &&
                await _issueReportService.HasUserConfirmedAsync(id, userId!);

            // Events can only be organised for approved reports (Task 32),
            // so only those reports show their upcoming events.
            var upcomingEvents = report.Status == ReportStatus.Approved
                ? await _volunteerEventService.GetUpcomingByReportAsync(id)
                : new List<VolunteerEvent>();

            var model = new IssueReportDetailsViewModel
            {
                Id = report.Id,
                Title = report.Title,
                Description = report.Description,
                CreatedAt = report.CreatedAt,
                ReviewedAt = report.ReviewedAt,
                RejectionReason= report.RejectionReason,
                Latitude = report.Latitude,
                Longitude = report.Longitude,
                Status = report.Status.ToString(),
                PhotoPath = report.PhotoPath,
                ConfirmationCount = confirmationCount,
                IsAuthenticated = isAuthenticated,
                HasConfirmed = hasConfirmed,
                CanConfirm = isAuthenticated && !isOwner && report.Status == ReportStatus.Approved,
                Categories = report.Categories.Select(MapCategory).ToList(),
                UpcomingEvents = upcomingEvents.Select(volunteerEvent => new ReportVolunteerEventViewModel
                {
                    Id = volunteerEvent.Id,
                    Title = volunteerEvent.Title,
                    EventDate = volunteerEvent.EventDate,
                    MaxParticipants = volunteerEvent.MaxParticipants,
                    ParticipantCount = volunteerEvent.Participants.Count
                }).ToList()
            };
            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Challenge();
            }

            // The service decides if the vote is allowed. If it is blocked (own report,
            // not approved), nothing changes and the user simply returns to the page.
            await _issueReportService.ToggleConfirmationAsync(id, userId);

            return RedirectToAction(nameof(Details), new { id });
        }

        public IActionResult Success()
        {
            return View();
        }

        private async Task LoadCategoriesAsync(CreateIssueReportViewModel model)
        {
            var categories = await _issueReportService.GetAllCategoriesAsync();
            model.AvailableCategories = categories
                .Select(category => new CategoryOptionViewModel
                {
                    Id = category.Id,
                    Title = category.Title,
                    MarkedHexColor = category.MarkedHexColor
                })
                .ToList();
        }

        private static AdminReportCategoryViewModel MapCategory(Category category)
        {
            return new AdminReportCategoryViewModel
            {
                Title = category.Title,
                Color = category.MarkedHexColor,
                InstitutionName = category.Institution?.Name ?? string.Empty
            };
        }

    }
}


