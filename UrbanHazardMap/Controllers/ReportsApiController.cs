using Microsoft.AspNetCore.Mvc;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Services.Interfaces;

namespace UrbanHazardMap.Controllers
{
    [ApiController]
    [Route("api/reports")]
    public class ReportsApiController : ControllerBase
    {
        private readonly IIssueReportService _issueReportService;
        private readonly IVolunteerEventService _volunteerEventService;

        public ReportsApiController(
            IIssueReportService issueReportService,
            IVolunteerEventService volunteerEventService)
        {
            _issueReportService = issueReportService;
            _volunteerEventService = volunteerEventService;
        }

        [HttpGet]
        public async Task<ActionResult<List<ApprovedReportDto>>> Get()
        {
            var reports = await _issueReportService.GetPublicAsync();

            // One grouped query for all reports instead of one query per report.
            // Only approved reports show events on their page, so only they are counted.
            var eventCounts = await _volunteerEventService.GetUpcomingCountsAsync(
                reports
                    .Where(report => report.Status == ReportStatus.Approved)
                    .Select(report => report.Id));

            var result = reports.Select(report => new ApprovedReportDto
            {
                Id = report.Id,
                Title = report.Title,
                Description = report.Description,
                Status = report.Status.ToString(),
                Latitude = report.Latitude,
                Longitude = report.Longitude,
                PhotoPath = report.PhotoPath,
                CreatedAt = report.CreatedAt,
                ConfirmationCount = report.Confirmations.Count,
                UpcomingEventCount = eventCounts.GetValueOrDefault(report.Id),
                Categories = report.Categories
                    .Select(category => new ApprovedReportCategoryDto
                    {
                        Id = category.Id,
                        Title = category.Title,
                        Color = category.MarkedHexColor
                    })
                    .ToList()
            }).ToList();

            return Ok(result);
        }
    }
}
