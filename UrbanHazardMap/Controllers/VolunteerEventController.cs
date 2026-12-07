using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UrbanHazardMap.Services;
using UrbanHazardMap.Services.Interfaces;
using UrbanHazardMap.ViewModels;

namespace UrbanHazardMap.Controllers
{
    public class VolunteerEventController : Controller
    {
        private readonly IVolunteerEventService _volunteerEventService;
        public VolunteerEventController(IVolunteerEventService volunteerEvent)
        {
            _volunteerEventService = volunteerEvent;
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
                MaxParticipants = volunteerEvent.MaxParticipants,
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
                MaxParticipants = volunteerEvent.MaxParticipants,
                ParticipantCount = volunteerEvent.Participants.Count,
                IsAuthenticated = userId != null,
                HasJoined = userId != null && volunteerEvent.Participants.Any(p => p.UserId == userId),
                IsPast = volunteerEvent.EventDate <= DateTime.UtcNow
            };

            return View(model);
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
                JoinResult.Full => ("Sorry, the event is full.", "warning"),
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
