using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Tests.Infrastructure;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Task 29: "Confirm this problem".
    [Collection("database")]
    public class ConfirmationTests
    {
        private readonly TestDatabase _database;

        public ConfirmationTests(TestDatabase database) => _database = database;

        private IssueReportService Service(Data.ApplicationDbContext context) => new(
            context, Mock.Of<IReportNotificationService>(), Mock.Of<IPhotoStorageService>(),
            NullLogger<IssueReportService>.Instance);

        [Fact]
        public async Task SecondClick_RemovesTheConfirmation()
        {
            var userId = await _database.AddUserAsync();
            var reportId = await _database.AddReportAsync(ReportStatus.Approved);

            await using var context = _database.CreateContext();
            var service = Service(context);

            await service.ToggleConfirmationAsync(reportId, userId);
            Assert.Equal(1, await service.GetConfirmationCountAsync(reportId));

            await service.ToggleConfirmationAsync(reportId, userId);
            Assert.Equal(0, await service.GetConfirmationCountAsync(reportId));
        }

        [Fact]
        public async Task OwnOrPendingReport_CannotBeConfirmed()
        {
            var authorId = await _database.AddUserAsync();
            var strangerId = await _database.AddUserAsync();
            var approved = await _database.AddReportAsync(ReportStatus.Approved, authorId);
            var pending = await _database.AddReportAsync(ReportStatus.Pending, authorId);

            await using var context = _database.CreateContext();
            var service = Service(context);

            Assert.False(await service.ToggleConfirmationAsync(approved, authorId));
            Assert.False(await service.ToggleConfirmationAsync(pending, strangerId));
            Assert.Equal(0, await service.GetConfirmationCountAsync(approved));
        }

        [Fact]
        public async Task TenClicksAtOnce_NeverCountTheSameUserTwice()
        {
            var userId = await _database.AddUserAsync();
            var reportId = await _database.AddReportAsync(ReportStatus.Approved);

            await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var context = _database.CreateContext();
                await Service(context).ToggleConfirmationAsync(reportId, userId);
            }));

            await using var check = _database.CreateContext();
            Assert.InRange(await check.ReportConfirmations.CountAsync(x => x.IssueReportId == reportId), 0, 1);
        }
    }
}
