using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Services.Interfaces;
using UrbanHazardMap.ViewModels;

namespace UrbanHazardMap.Controllers
{
    public class VolunteerEventController : Controller
    {
        private readonly IVolunteerEventService _volunteerEventService;
        private readonly IIssueReportService _issueReportService;

        public VolunteerEventController(
            IVolunteerEventService volunteerEvent,
            IIssueReportService issueReportService)
        {
            _volunteerEventService = volunteerEvent;
            _issueReportService = issueReportService;
        }
        public async Task<IActionResult> Index()
        {
            var volunteerEvents = await _volunteerEventService.GetUpcomingAsync();
            var model = volunteerEvents.Select(volunteerEvent => new VolunteerEventListViewModel
            {
                Id = volunteerEvent.Id,
                Title = volunteerEvent.Title,
                EventDate = volunteerEvent.EventDate,
                ReportId = volunteerEvent.IssueReport.Id,
                ReportTitle = volunteerEvent.IssueReport.Title,
                MinParticipants = volunteerEvent.MinParticipants,
                ParticipantCount = volunteerEvent.Participants.Count
            }).ToList();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var volunteerEvent = await _volunteerEventService.GetByIdAsync(id);

            if (volunteerEvent == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var model = new VolunteerEventDetailsViewModel
            {
                Id = volunteerEvent.Id,
                Title = volunteerEvent.Title,
                Description = volunteerEvent.Description,
                EventDate = volunteerEvent.EventDate,
                ReportId = volunteerEvent.IssueReport.Id,
                ReportTitle = volunteerEvent.IssueReport.Title,
                MinParticipants = volunteerEvent.MinParticipants,
                ParticipantCount = volunteerEvent.Participants.Count,
                IsAuthenticated = userId != null,
                HasJoined = userId != null && volunteerEvent.Participants.Any(p => p.UserId == userId),
                IsPast = volunteerEvent.EventDate <= DateTime.UtcNow
            };

            return View(model);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Create(int reportId)
        {
            var report = await _issueReportService.GetByIdAsync(reportId);

            // Only approved reports
            if (report == null || report.Status != ReportStatus.Approved)
            {
                return NotFound();
            }

            var model = new CreateVolunteerEventViewModel
            {
                ReportId = report.Id,
                ReportTitle = report.Title
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int reportId, CreateVolunteerEventViewModel model)
        {
            // Id from the route
            model.ReportId = reportId;

            if (!ModelState.IsValid)
            {
                await LoadReportTitleAsync(model);
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            try
            {
                await _volunteerEventService.CreateAsync(
                    reportId,
                    model.Title,
                    model.Description,
                    model.EventDate!.Value,
                    model.MinParticipants!.Value,
                    userId);
            }
            catch (ArgumentException ex)
            {
                // Date errors go to the date field,
                // others to the summary
                var key = ex.ParamName == "eventDate" ? nameof(model.EventDate) : string.Empty;
                ModelState.AddModelError(key, StripParamName(ex));

                await LoadReportTitleAsync(model);
                return View(model);
            }

            TempData["Message"] = "Your volunteer event was created.";
            TempData["MessageType"] = "success";

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadReportTitleAsync(CreateVolunteerEventViewModel model)
        {
            var report = await _issueReportService.GetByIdAsync(model.ReportId);
            model.ReportTitle = report?.Title;
        }

        // Remove the parameter name from the message
        private static string StripParamName(ArgumentException ex)
        {
            var message = ex.Message;
            var suffixStart = message.IndexOf(" (Parameter '", StringComparison.Ordinal);
            return suffixStart >= 0 ? message[..suffixStart] : message;
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Challenge();
            }

            var result = await _volunteerEventService.JoinAsync(id, userId);

            if (result == JoinResult.NotFound)
            {
                return NotFound();
            }

            (TempData["Message"], TempData["MessageType"]) = result switch
            {
                JoinResult.Joined => ("You joined the event.", "success"),
                JoinResult.AlreadyJoined => ("You have already joined this event.", "info"),
                _ => ("This event has already passed.", "warning")
            };

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Leave(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Challenge();
            }

            var left = await _volunteerEventService.LeaveAsync(id, userId);

            TempData["Message"] = left ? "You left the event." : "You had not joined this event.";
            TempData["MessageType"] = left ? "success" : "info";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
