using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UrbanHazardMap.Data;
using UrbanHazardMap.Models;

namespace UrbanHazardMap.Controllers
{
    public class VolunteerEventsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VolunteerEventsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Списък със събитията (за да има къде да пренасочим след създаване)
        [HttpGet]
        public IActionResult Index()
        {
            var events = _context.VolunteerEvents
                .OrderBy(e => e.EventDate)
                .ToList();

            return View(events);
        }

        // Отваря формата за създаване на събитие
        [HttpGet]
        [Authorize]
        public IActionResult Create()
        {
            return View();
        }

        // Записва новото събитие в базата
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VolunteerEvent volunteerEvent)
        {
            if (!ModelState.IsValid)
            {
                return View(volunteerEvent);
            }

            volunteerEvent.CreatedBy = User.Identity?.Name;
            volunteerEvent.CreatedAt = DateTime.UtcNow;

            _context.VolunteerEvents.Add(volunteerEvent);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}