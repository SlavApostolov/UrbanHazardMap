using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Tests.Infrastructure;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Tasks 21, 22, 26 and 29: approve, reject, visibility and confirmations.
    [Collection("database")]
    public class IssueReportServiceTests
    {
        private readonly TestDatabase _database;

        public IssueReportServiceTests(TestDatabase database) => _database = database;

        // The institution emails have their own tests, so here the notifications are a mock.
        private readonly Mock<IReportNotificationService> _notifications = CreateNotifications();

        private static Mock<IReportNotificationService> CreateNotifications()
        {
            var mock = new Mock<IReportNotificationService>();
            mock.Setup(n => n.NotifyInstitutionsAsync(It.IsAny<int>()))
                .ReturnsAsync(new List<ReportNotification>());
            return mock;
        }

        private IssueReportService Service(Data.ApplicationDbContext context) => new(
            context, _notifications.Object, Mock.Of<IPhotoStorageService>(),
            NullLogger<IssueReportService>.Instance);

        private async Task<IssueReport> LoadAsync(int id)
        {
            await using var context = _database.CreateContext();
            return await context.IssueReports.AsNoTracking().SingleAsync(r => r.Id == id);
        }

        [Fact]
        public async Task Approve_ByTenAdminsAtOnce_SucceedsAndNotifiesExactlyOnce()
        {
            var reportId = await _database.AddReportAsync(ReportStatus.Pending);

            var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var context = _database.CreateContext();
                return await Service(context).ApproveAsync(reportId);
            }));

            Assert.Single(results, result => result.Approved);
            _notifications.Verify(n => n.NotifyInstitutionsAsync(reportId), Times.Once);
            Assert.NotNull((await LoadAsync(reportId)).ReviewedAt);
        }

        [Theory]
        [InlineData(ReportStatus.Approved)]
        [InlineData(ReportStatus.Rejected)]
        [InlineData(ReportStatus.Resolved)]
        public async Task ApproveOrReject_ReportThatIsNotPending_ChangesNothing(ReportStatus status)
        {
            var reportId = await _database.AddReportAsync(status);
            await using var context = _database.CreateContext();

            Assert.False((await Service(context).ApproveAsync(reportId)).Approved);
            Assert.False(await Service(context).RejectAsync(reportId, "too late"));

            Assert.Equal(status, (await LoadAsync(reportId)).Status);
            _notifications.Verify(n => n.NotifyInstitutionsAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task Approve_NotificationsThrow_ReportStaysApproved()
        {
            var reportId = await _database.AddReportAsync(ReportStatus.Pending);
            _notifications.Setup(n => n.NotifyInstitutionsAsync(reportId))
                .ThrowsAsync(new InvalidOperationException("mail server is down"));

            await using var context = _database.CreateContext();
            var result = await Service(context).ApproveAsync(reportId);

            Assert.True(result.Approved);
            Assert.Equal(1, result.FailedNotifications);
            Assert.Equal(ReportStatus.Approved, (await LoadAsync(reportId)).Status);
        }

        [Fact]
        public async Task Reject_LongReasonIsCutAndBlankReasonBecomesNull()
        {
            var first = await _database.AddReportAsync(ReportStatus.Pending);
            var second = await _database.AddReportAsync(ReportStatus.Pending);
            await using var context = _database.CreateContext();

            Assert.True(await Service(context).RejectAsync(first, new string('a', 5000)));
            Assert.True(await Service(context).RejectAsync(second, "   "));

            Assert.Equal(500, (await LoadAsync(first)).RejectionReason!.Length);
            Assert.Null((await LoadAsync(second)).RejectionReason);
        }

        [Theory]
        [InlineData(ReportStatus.Pending)]
        [InlineData(ReportStatus.Rejected)]
        public async Task HiddenReport_IsVisibleOnlyToItsAuthorAndAdmins(ReportStatus status)
        {
            var authorId = await _database.AddUserAsync();
            var strangerId = await _database.AddUserAsync();
            var reportId = await _database.AddReportAsync(status, authorId);
            var anonymousReportId = await _database.AddReportAsync(status);
            await using var context = _database.CreateContext();
            var service = Service(context);

            Assert.Null(await service.GetVisibleByIdAsync(reportId, null, false));
            Assert.Null(await service.GetVisibleByIdAsync(reportId, strangerId, false));
            // A guest (null) must not "own" a report that has no author (null).
            Assert.Null(await service.GetVisibleByIdAsync(anonymousReportId, null, false));
            Assert.NotNull(await service.GetVisibleByIdAsync(reportId, authorId, false));
            Assert.NotNull(await service.GetVisibleByIdAsync(reportId, strangerId, true));
            Assert.DoesNotContain(await service.GetPublicAsync(), r => r.Id == reportId);
        }

        // Task 29: "Confirm this problem".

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
