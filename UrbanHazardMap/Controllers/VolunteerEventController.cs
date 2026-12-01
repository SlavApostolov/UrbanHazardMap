using Microsoft.AspNetCore.Mvc;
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
                MaxParticipants = volunteerEvent.MaxParticipants
            }).ToList();
            return View(model);
        }
    }
}
