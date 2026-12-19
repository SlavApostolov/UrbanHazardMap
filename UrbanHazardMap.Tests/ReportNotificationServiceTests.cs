
using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using Xunit;

namespace UrbanHazardMap.Tests
{
    public class ReportNotificationServiceTests
    {
        // TEST 1: Report content

        [Fact]
        public void BuildBody_ContainsTitleAndDescription()
        {
            var report = CreateReport();

            var html = ReportNotificationEmailBuilder.BuildBody(
                report, report.Categories);

            Assert.Contains(report.Title, html);
            Assert.Contains(report.Description, html);
        }

        // TEST 2: HTML injection protection

        [Fact]
        public void BuildBody_EncodesUserProvidedHtml()
        {
            var report = CreateReport();

            report.Title = "<script>alert('test')</script>";
            report.Description = "<b>Dangerous road</b>";

            var html = ReportNotificationEmailBuilder.BuildBody(
                report, report.Categories);

            Assert.DoesNotContain(report.Title, html);
            Assert.DoesNotContain(report.Description, html);

            Assert.Contains(
                WebUtility.HtmlEncode(report.Title), html);

            Assert.Contains(
                WebUtility.HtmlEncode(report.Description), html);
        }

        // TEST 3: Culture-independent coordinates

        [Fact]
        public void BuildBody_BulgarianCulture_UsesDecimalPoints()
        {
            var originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture =
                    new CultureInfo("bg-BG");

                var report = CreateReport();

                report.Latitude = 42.6977;
                report.Longitude = 23.3219;

                var html =
                    ReportNotificationEmailBuilder.BuildBody(
                        report, report.Categories);

                var expectedUrl =
                    "https://www.openstreetmap.org/" +
                    "?mlat=42.6977&mlon=23.3219" +
                    "#map=17/42.6977/23.3219";

                Assert.Contains(
                    WebUtility.HtmlEncode(expectedUrl), html);

                Assert.DoesNotContain("mlat=42,6977", html);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        // TEST 4: Relevant categories only

        [Fact]
        public void BuildBody_ContainsOnlyInstitutionCategories()
        {
            var report = CreateReport(2);

            var selectedCategory = report.Categories.First();
            var excludedCategory = report.Categories.Last();

            var html = ReportNotificationEmailBuilder.BuildBody(
                report, new[] { selectedCategory });

            Assert.Contains(selectedCategory.Title, html);

            Assert.DoesNotContain(
                excludedCategory.Title, html);
        }

        // TEST 5: Privacy protection (NFR-09)

        [Fact]
        public void BuildBody_DoesNotExposeAuthorInformation()
        {
            var report = CreateReport();

            report.ReportedById = "private-author-id-12345";

            report.ReportedByUser = new IdentityUser
            {
                Id = report.ReportedById,
                Email = "private-author@example.com",
                UserName = "PrivateAuthorUsername"
            };

            var html = ReportNotificationEmailBuilder.BuildBody(
                report, report.Categories);

            Assert.DoesNotContain(
                report.ReportedById, html);

            Assert.DoesNotContain(
                report.ReportedByUser.Email!, html);

            Assert.DoesNotContain(
                report.ReportedByUser.UserName!, html);
        }

        // TEST 6: Single institution

        [Fact]
        public async Task NotifyInstitutionsAsync_SingleInstitution_SendsOneEmail()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport();

            await database.SeedAsync(report);

            var email = CreateEmailMock();
            var service = CreateService(database.Context, email);

            var results = await service.NotifyInstitutionsAsync(
                report.Id);

            Assert.Single(results);

            email.Verify(e => e.SendAsync(
                "test@example.com",
                report.Categories.First().Institution.Name,
                It.IsAny<string>(),
                It.IsAny<string>(),
                null),
                Times.Once);
        }

        // TEST 7: Multiple institutions

        [Fact]
        public async Task NotifyInstitutionsAsync_MultipleInstitutions_SendsSeparateEmails()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport(2);

            await database.SeedAsync(report);

            var email = CreateEmailMock();
            var service = CreateService(database.Context, email);

            var results = await service.NotifyInstitutionsAsync(
                report.Id);

            Assert.Equal(2, results.Count);

            Assert.All(results, result =>
                Assert.True(result.IsSuccessful));

            foreach (var category in report.Categories)
            {
                var otherCategory = report.Categories
                    .Single(c => c.Id != category.Id);

                email.Verify(e => e.SendAsync(
                    "test@example.com",
                    category.Institution.Name,
                    It.IsAny<string>(),
                    It.Is<string>(html =>
                        html.Contains(category.Title) &&
                        !html.Contains(otherCategory.Title)),
                    null),
                    Times.Once);
            }
        }

        // TEST 8: OverrideRecipient

        [Fact]
        public async Task NotifyInstitutionsAsync_OverrideRecipient_RedirectsEmail()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport(2);

            await database.SeedAsync(report);

            var email = CreateEmailMock();

            var service = CreateService(
                database.Context,
                email,
                overrideRecipient: "developer@example.com");

            await service.NotifyInstitutionsAsync(report.Id);

            email.Verify(e => e.SendAsync(
                "developer@example.com",
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<EmailAttachment?>()),
                Times.Exactly(2));

            foreach (var category in report.Categories)
            {
                email.Verify(e => e.SendAsync(
                    category.Institution.ContactEmail,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<EmailAttachment?>()),
                    Times.Never);
            }
        }

        // TEST 9: Database persistence

        [Fact]
        public async Task NotifyInstitutionsAsync_Success_PersistsNotification()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport();

            await database.SeedAsync(report);

            var service = CreateService(
                database.Context, CreateEmailMock());

            var before = DateTime.UtcNow;

            await service.NotifyInstitutionsAsync(report.Id);

            var after = DateTime.UtcNow;

            var saved = await database.Context
                .ReportNotifications
                .AsNoTracking()
                .SingleAsync();

            Assert.Equal(report.Id, saved.IssueReportId);

            Assert.Equal(
                report.Categories.First().InstitutionId,
                saved.InstitutionId);

            Assert.True(saved.IsSuccessful);
            Assert.Null(saved.Error);

            Assert.InRange(saved.SentAt, before, after);
        }

        // TEST 10: Photo attachment

        [Fact]
        public async Task NotifyInstitutionsAsync_WithPhoto_AttachesPhoto()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport();

            report.PhotoPath = "/uploads/reports/photo.png";

            await database.SeedAsync(report);

            byte[] expectedBytes = { 1, 2, 3, 4, 5 };

            var photoStream = new MemoryStream(expectedBytes);

            var photo = new Mock<IPhotoStorageService>();

            photo.Setup(p => p.OpenReadAsync(report.PhotoPath))
                .ReturnsAsync((Stream?)photoStream);

            var email = CreateEmailMock();

            byte[]? receivedBytes = null;
            string? receivedFileName = null;
            string? receivedContentType = null;

            email.Setup(e => e.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<EmailAttachment?>()))
                .Returns(async (
                    string address,
                    string name,
                    string subject,
                    string body,
                    EmailAttachment? attachment) =>
                {
                    Assert.NotNull(attachment);

                    receivedFileName = attachment!.FileName;
                    receivedContentType = attachment.ContentType;

                    using var buffer = new MemoryStream();

                    await attachment.Content.CopyToAsync(buffer);

                    receivedBytes = buffer.ToArray();
                });

            var service = CreateService(
                database.Context, email, photo);

            var results = await service.NotifyInstitutionsAsync(
                report.Id);

            Assert.True(Assert.Single(results).IsSuccessful);

            Assert.Equal("report-photo.png", receivedFileName);
            Assert.Equal("image/png", receivedContentType);
            Assert.Equal(expectedBytes, receivedBytes);

            Assert.False(photoStream.CanRead);
        }

        // TEST 11: Unreadable photo

        [Fact]
        public async Task NotifyInstitutionsAsync_PhotoReadFails_StillSendsEmail()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport();

            report.PhotoPath = "/uploads/reports/missing.jpg";

            await database.SeedAsync(report);

            var photo = new Mock<IPhotoStorageService>();

            photo.Setup(p => p.OpenReadAsync(report.PhotoPath))
                .ThrowsAsync(new IOException("Photo cannot be read."));

            var email = CreateEmailMock();

            var service = CreateService(
                database.Context, email, photo);

            var results = await service.NotifyInstitutionsAsync(
                report.Id);

            Assert.True(Assert.Single(results).IsSuccessful);

            email.Verify(e => e.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                null),
                Times.Once);
        }

        // TEST 12: Failure isolation and error truncation

        [Fact]
        public async Task NotifyInstitutionsAsync_OneEmailFails_OthersStillSucceed()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport(2);

            await database.SeedAsync(report);

            var failingInstitution =
                report.Categories.First().Institution;

            var successfulInstitution =
                report.Categories.Last().Institution;

            var longError = new string('X', 600);

            var email = CreateEmailMock();

            email.Setup(e => e.SendAsync(
                    It.IsAny<string>(),
                    failingInstitution.Name,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<EmailAttachment?>()))
                .ThrowsAsync(new InvalidOperationException(longError));

            var service = CreateService(database.Context, email);

            var results = await service.NotifyInstitutionsAsync(
                report.Id);

            Assert.Equal(2, results.Count);

            var failed = Assert.Single(
                results.Where(n => !n.IsSuccessful));

            var successful = Assert.Single(
                results.Where(n => n.IsSuccessful));

            Assert.Equal(
                failingInstitution.Id, failed.InstitutionId);

            Assert.Equal(
                successfulInstitution.Id, successful.InstitutionId);

            Assert.Equal(500, failed.Error!.Length);

            var saved = await database.Context
                .ReportNotifications
                .AsNoTracking()
                .ToListAsync();

            Assert.Equal(2, saved.Count);

            Assert.Single(saved.Where(n => !n.IsSuccessful));
            Assert.Single(saved.Where(n => n.IsSuccessful));
        }

        // TEST 13: Concurrent email execution

        [Fact]
        public async Task NotifyInstitutionsAsync_SendsEmailsConcurrently()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport(2);

            await database.SeedAsync(report);

            int startedEmails = 0;

            var bothStarted = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            var releaseEmails = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            var email = CreateEmailMock();

            email.Setup(e => e.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<EmailAttachment?>()))
                .Returns(async () =>
                {
                    if (Interlocked.Increment(
                        ref startedEmails) == 2)
                    {
                        bothStarted.TrySetResult(true);
                    }

                    await releaseEmails.Task;
                });

            var service = CreateService(database.Context, email);

            var notificationTask =
                service.NotifyInstitutionsAsync(report.Id);

            try
            {
                // Both sends must start before either
                // is allowed to complete.
                await bothStarted.Task.WaitAsync(
                    TimeSpan.FromSeconds(5));

                Assert.Equal(2, startedEmails);
                Assert.False(notificationTask.IsCompleted);
            }
            finally
            {
                releaseEmails.TrySetResult(true);

                await notificationTask.WaitAsync(
                    TimeSpan.FromSeconds(5));
            }

            var results = await notificationTask;

            Assert.Equal(2, results.Count);

            Assert.All(results, result =>
                Assert.True(result.IsSuccessful));
        }

        // TEST 14: Approval survives email failure

        [Fact]
        public async Task ApproveAsync_EmailFails_ReportRemainsApproved()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport();

            report.Status = ReportStatus.Pending;

            await database.SeedAsync(report);

            var email = CreateEmailMock();

            email.Setup(e => e.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<EmailAttachment?>()))
                .ThrowsAsync(new TimeoutException("SMTP timeout"));

            var photo = new Mock<IPhotoStorageService>();

            var notificationService = CreateService(
                database.Context, email, photo);

            var issueReportService = new IssueReportService(
                database.Context,
                notificationService,
                photo.Object,
                NullLogger<IssueReportService>.Instance);

            var result = await issueReportService.ApproveAsync(
                report.Id);

            Assert.True(result.Approved);
            Assert.Equal(1, result.FailedNotifications);

            var savedReport = await database.Context
                .IssueReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == report.Id);

            Assert.Equal(
                ReportStatus.Approved, savedReport.Status);

            Assert.NotNull(savedReport.ReviewedAt);

            var notification = await database.Context
                .ReportNotifications
                .AsNoTracking()
                .SingleAsync();

            Assert.False(notification.IsSuccessful);
            Assert.Equal("SMTP timeout", notification.Error);

            var publicReports =
                await issueReportService.GetPublicAsync();

            Assert.Contains(publicReports,
                r => r.Id == report.Id);
        }

        // TEST 15: Duplicate approval prevention

        [Fact]
        public async Task ApproveAsync_AlreadyApproved_DoesNotSendNotifications()
        {
            await using var database = await TestDatabase.CreateAsync();

            var report = CreateReport();

            report.Status = ReportStatus.Approved;

            await database.SeedAsync(report);

            var notifications =
                new Mock<IReportNotificationService>();

            var photo = new Mock<IPhotoStorageService>();

            var service = new IssueReportService(
                database.Context,
                notifications.Object,
                photo.Object,
                NullLogger<IssueReportService>.Instance);

            var result = await service.ApproveAsync(report.Id);

            Assert.False(result.Approved);
            Assert.Equal(0, result.FailedNotifications);

            notifications.Verify(
                n => n.NotifyInstitutionsAsync(It.IsAny<int>()),
                Times.Never);
        }

        // HELPER: Create sample report

        private static IssueReport CreateReport(
            int institutionCount = 1)
        {
            var report = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };

            for (int i = 1; i <= institutionCount; i++)
            {
                var institution = new Institution
                {
                    Name = $"Institution {i}",
                    Abbreviation = $"INST{i}",
                    ContactEmail = $"institution{i}@example.com",
                    Phone = "0000000000"
                };

                report.Categories.Add(new Category
                {
                    Title = $"UniqueCategory{i}",
                    Description = $"Description {i}",
                    MarkedHexColor = "#123456",
                    Institution = institution
                });
            }

            return report;
        }

        // HELPER: Mock email service

        private static Mock<IEmailService> CreateEmailMock()
        {
            var email = new Mock<IEmailService>();

            email.Setup(e => e.SendAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<EmailAttachment?>()))
                .Returns(Task.CompletedTask);

            return email;
        }

        // HELPER: Create notification service

        private static ReportNotificationService CreateService(
            ApplicationDbContext context,
            Mock<IEmailService> email,
            Mock<IPhotoStorageService>? photo = null,
            string overrideRecipient = "test@example.com")
        {
            photo ??= new Mock<IPhotoStorageService>();

            var settings = Options.Create(new EmailSettings
            {
                OverrideRecipient = overrideRecipient
            });

            return new ReportNotificationService(
                context,
                email.Object,
                photo.Object,
                settings,
                NullLogger<ReportNotificationService>.Instance);
        }

        // HELPER: Temporary relational database

        private sealed class TestDatabase : IAsyncDisposable
        {
            private readonly SqliteConnection _connection;

            public ApplicationDbContext Context { get; }

            private TestDatabase(
                SqliteConnection connection,
                ApplicationDbContext context)
            {
                _connection = connection;
                Context = context;
            }

            public static async Task<TestDatabase> CreateAsync()
            {
                var connection = new SqliteConnection(
                    "Data Source=:memory:");

                await connection.OpenAsync();

                var options =
                    new DbContextOptionsBuilder<ApplicationDbContext>()
                        .UseSqlite(connection)
                        .Options;

                var context = new ApplicationDbContext(options);

                await context.Database.EnsureCreatedAsync();

                return new TestDatabase(connection, context);
            }

            public async Task SeedAsync(IssueReport report)
            {
                Context.IssueReports.Add(report);

                await Context.SaveChangesAsync();

                Context.ChangeTracker.Clear();
            }

            public async ValueTask DisposeAsync()
            {
                await Context.DisposeAsync();
                await _connection.DisposeAsync();
            }
        }
    }
}
