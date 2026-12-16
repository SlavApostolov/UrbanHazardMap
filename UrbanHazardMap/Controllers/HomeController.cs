using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using UrbanHazardMap.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.ViewModels;

namespace UrbanHazardMap.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private readonly IIssueReportService _issueReportService;
        public HomeController(ILogger<HomeController> logger, IIssueReportService issueReportService)
        {
            _logger = logger;
            _issueReportService = issueReportService;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _issueReportService.GetAllCategoriesAsync();
            var model = categories.Select(category => new CategoryOptionViewModel
            {
                Id = category.Id,
                Title = category.Title,
                MarkedHexColor = category.MarkedHexColor

            }).ToList();
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult About()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
