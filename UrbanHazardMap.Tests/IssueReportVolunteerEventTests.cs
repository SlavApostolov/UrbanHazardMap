using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Text.Json;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.ViewModels;
using Xunit;


namespace UrbanHazardMap.Tests
{
    public class IssueReportVolunteerEventTests
    {
        [Fact]
        public void IssueReport_DefaultIsPendingAndCanBeAssigned()
        {
            string testUserId = "private-author-id-12345";
            IdentityUser testUser = new IdentityUser
            {
                Id = testUserId,
                Email = "private-author@example.com",
                UserName = "PrivateAuthorUsername"
            };
            string testPhotoPath = "/uploads/reports/photo.jpg";
            IssueReport testIssueReport = new IssueReport
            {
                ReportedById = testUserId,
                PhotoPath = testPhotoPath,
                ReportedByUser = testUser
            };
            Assert.Equal(ReportStatus.Pending, testIssueReport.Status);
            Assert.Equal(testUserId, testIssueReport.ReportedById);
            Assert.Equal(testPhotoPath, testIssueReport.PhotoPath);
            Assert.Equal(testUser, testIssueReport.ReportedByUser);
        }

        [Fact]
        public async Task IssueReport_CanBeSavedOwnerAndPhotoPath()
        {
            string testUserId = "private-author-id-12345";
            IdentityUser testUser = new IdentityUser
            {
                Id = testUserId,
                Email = "private-author@example.com",
                UserName = "PrivateAuthorUsername"
            };
            string testPhotoPath = "/uploads/reports/photo.jpg";
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                ReportedById = testUserId,
                PhotoPath = testPhotoPath,
                ReportedByUser = testUser
            };
       
            await using var database = await TestDatabase.CreateAsync();
            await database.SeedReportAsync(testIssueReport);

            var returnedIssue = database.Context.IssueReports.First();
            var returnedUser = database.Context.Users.First(UID => UID.Id == testUserId);
            Assert.Equal(testUserId, returnedIssue.ReportedById);
            Assert.Equal(JsonSerializer.Serialize(testUser), JsonSerializer.Serialize(returnedUser));
            Assert.Equal(testPhotoPath, returnedIssue.PhotoPath);
        }

        [Fact]
        public async Task IssueReport_NoOwnerAndNoPhotoPathCanBeSaved()
        {
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow
            };

            await using var database = await TestDatabase.CreateAsync();
            await database.SeedReportAsync(testIssueReport);

            var returnedIssue = database.Context.IssueReports.First();
            var returnedUser = database.Context.Users;
            Assert.Null(returnedIssue.ReportedById);
            Assert.Empty(returnedUser);
            Assert.Null(returnedIssue.PhotoPath);
        }

        [Fact]
        public void CategoryOptionViewModel_ValuesCanBeStored()
        {
            int testId = 1; string testTitle = "UniqueCategory", testMarkedHexColor = "#123456";
            CategoryOptionViewModel categoryOptionViewModel = new CategoryOptionViewModel
                {
                  Id = testId,
                  Title =testTitle,
                  MarkedHexColor = testMarkedHexColor
                };
            Assert.Equal(testId, categoryOptionViewModel.Id);
            Assert.Equal(testTitle, categoryOptionViewModel.Title);
            Assert.Equal(testMarkedHexColor, categoryOptionViewModel.MarkedHexColor);
        }


        [Fact]
        public async Task GetAllCategoriesAsync_ReturnsAllCategoriesInAscendingTitleOrder()
        {
            int categoryAmmount = 3;
            await using var database = await TestDatabase.CreateAsync();

            await database.SeedRandomCategoryAsync(categoryAmmount);

            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            var returnedCategories =  await testIssueReportService.GetAllCategoriesAsync();
            Assert.Equal(categoryAmmount, returnedCategories.Count());
            returnedCategories.Should().BeInAscendingOrder(x => x.Title);
            
           
        }

        [Fact]
        public async Task GetAllCategoriesAsync_ReturnsEmptyListWhenNoCategoriesExist()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            var returnedCategories = await testIssueReportService.GetAllCategoriesAsync();
            Assert.Empty(returnedCategories);
        }

        [Fact]
        public async Task CreateAsync_CreateThrowsExceptionWhenInvalidOrEmptyCategoryId()
        {
            IdentityUser testUser = new IdentityUser
            {
                Id = "private-author-id-12345",
                Email = "private-author@example.com",
                UserName = "PrivateAuthorUsername"
            };
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            await database.SeedRandomCategoryAsync(1);
            await database.SeedUserAsync(testUser);
            List<int> categoryIdList = new List<int>() {9};
            var exceptionIfInvalid = await Assert.ThrowsAsync<ArgumentException>(
            () => testIssueReportService.CreateAsync("Damaged road", "A large pothole requires repair.", 42.6977, 23.3219, categoryIdList, "private-author-id-12345", "/uploads/reports/photo.jpg"));
            Assert.Equal(
                "There are no Ids coresponding to the given categoryIds",
                exceptionIfInvalid.Message);

            var exceptionIfEmpty = await Assert.ThrowsAsync<ArgumentException>(
           () => testIssueReportService.CreateAsync("Damaged road", "A large pothole requires repair.", 42.6977, 23.3219, null, "private-author-id-12345", "/uploads/reports/photo.jpg"));
            Assert.Equal(
                "There are no Ids coresponding to the given categoryIds",
                exceptionIfEmpty.Message);
        }

        [Fact]
        public async Task CreateAsync_CreatesIssueReportWithMultipleCategoriesCorrectly()
        {
            IdentityUser testUser = new IdentityUser
            {
                Id = "private-author-id-12345",
                Email = "private-author@example.com",
                UserName = "PrivateAuthorUsername"
            };
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            await database.SeedRandomCategoryAsync(2);
            await database.SeedUserAsync(testUser);
            List<int> categoryIdList = new List<int>() { 1, 2 };
            var returnedCategories = await testIssueReportService.CreateAsync("Damaged road", "A large pothole requires repair.", 42.6977, 23.3219, categoryIdList, "private-author-id-12345", "/uploads/reports/photo.jpg");
            var returnedIssue = database.Context.IssueReports;
            Assert.NotEmpty(returnedIssue);
            var returnedIssueValues = returnedIssue.First();
            Assert.Equal("Damaged road", returnedIssueValues.Title);
            Assert.Equal("A large pothole requires repair.", returnedIssueValues.Description);
            Assert.Equal(42.6977, returnedIssueValues.Latitude);
            Assert.Equal(23.3219, returnedIssueValues.Longitude);
            Assert.Equal("private-author-id-12345", returnedIssueValues.ReportedById);
            foreach (var categoryId in categoryIdList)
            {
                Assert.Contains(returnedIssueValues.Categories,
                   r => r.Id == categoryId);
            }
            Assert.Equal("/uploads/reports/photo.jpg", returnedIssueValues.PhotoPath);

        }

        [Fact]
        public async Task GetPublicAsync_ReturnsApprovedReportAndRejectsRejectedReport()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            await database.SeedReportAsync(testIssueReport);
            testIssueReport = new IssueReport
            {
                Title = "Tree Blocks Road",
                Description = "A tree fell down and is blocking half of the road",
                Latitude = 43.6977,
                Longitude = 23.3339,
                CreatedAt = DateTime.UtcNow.AddHours(2),
                Status = ReportStatus.Rejected
            };
            await database.SeedReportAsync(testIssueReport);
            var validIssues = await testIssueReportService.GetPublicAsync();
            Assert.Single(validIssues);
            var validIssue = validIssues.First();
            Assert.Equal(ReportStatus.Approved, validIssue.Status);
        }

        [Fact]
        public async Task GetPublicAsync_ReturnsResolvedReportAndRejectsPendingReport()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Pending
            };
            await database.SeedReportAsync(testIssueReport);
            testIssueReport = new IssueReport
            {
                Title = "Tree Blocks Road",
                Description = "A tree fell down and is blocking half of the road",
                Latitude = 43.6977,
                Longitude = 23.3339,
                CreatedAt = DateTime.UtcNow.AddHours(2),
                Status = ReportStatus.Resolved
            };
            await database.SeedReportAsync(testIssueReport);
            var validIssues = await testIssueReportService.GetPublicAsync();
            Assert.Single(validIssues);
            var validIssue = validIssues.First();
            Assert.Equal(ReportStatus.Resolved, validIssue.Status);
        }


        [Fact]
        public async Task GetPublicAsync_ReturnsReportsOrderedByNewest()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            await database.SeedReportAsync(testIssueReport);
            testIssueReport = new IssueReport
            {
                Title = "Tree Blocks Road",
                Description = "A tree fell down and is blocking half of the road",
                Latitude = 43.6977,
                Longitude = 23.3339,
                CreatedAt = DateTime.UtcNow.AddHours(2),
                Status = ReportStatus.Resolved
            };
            await database.SeedReportAsync(testIssueReport);
            var validIssues = await testIssueReportService.GetPublicAsync();
            Assert.Equal(2, validIssues.Count());
            validIssues.Should().BeInDescendingOrder(x => x.CreatedAt);
        }


        [Fact]
        public async Task ResolveAsync_ApprovedReportReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            await database.SeedReportAsync(testIssueReport);
            var resolvedIssue = await testIssueReportService.ResolveAsync(1);
            Assert.Single(database.Context.IssueReports);
            Assert.True(resolvedIssue);
            var existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Resolved, existingIssue.Status);
        }

        [Fact]
        public async Task ResolveAsync_PendingRejectedAndResolvedReportReturnsFailure()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Pending
            };
            await database.SeedReportAsync(testIssueReport);
            var resolvedIssue = await testIssueReportService.ResolveAsync(1);
            Assert.Single(database.Context.IssueReports);
            Assert.False(resolvedIssue);

            var existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Pending, existingIssue.Status);
            existingIssue.Status = ReportStatus.Resolved;
            await database.Context.SaveChangesAsync();
            resolvedIssue = await testIssueReportService.ResolveAsync(1);
            Assert.Single(database.Context.IssueReports);
            Assert.False(resolvedIssue);

            existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Resolved, existingIssue.Status);
            existingIssue.Status = ReportStatus.Rejected;
            await database.Context.SaveChangesAsync();
            resolvedIssue = await testIssueReportService.ResolveAsync(1);
            Assert.Single(database.Context.IssueReports);
            Assert.False(resolvedIssue);
            Assert.Equal(ReportStatus.Rejected, existingIssue.Status);
        }



        [Fact]
        public async Task RejectAsync_PendingReportReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Pending
            };
            await database.SeedReportAsync(testIssueReport);
            var rejectedIssue = await testIssueReportService.RejectAsync(1 , "This is a test");
            Assert.Single(database.Context.IssueReports);
            Assert.True(rejectedIssue);
            var existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Rejected, existingIssue.Status);
            Assert.Equal("This is a test", existingIssue.RejectionReason);
        }

        [Fact]
        public async Task RejectAsync_ResolvedRejectedAndAppovedReportReturnsFailure()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Resolved
            };
            await database.SeedReportAsync(testIssueReport);
            var rejectedIssue = await testIssueReportService.RejectAsync(1, "This is a test");
            Assert.Single(database.Context.IssueReports);
            Assert.False(rejectedIssue);

            var existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Resolved, existingIssue.Status);
            Assert.Null(existingIssue.RejectionReason);
            existingIssue.Status = ReportStatus.Rejected;
            await database.Context.SaveChangesAsync();
            rejectedIssue = await testIssueReportService.RejectAsync(1, "This is a test");
            Assert.Single(database.Context.IssueReports);
            Assert.False(rejectedIssue);

            existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Rejected, existingIssue.Status);
            Assert.Null(existingIssue.RejectionReason);
            existingIssue.Status = ReportStatus.Approved;
            await database.Context.SaveChangesAsync();
            rejectedIssue = await testIssueReportService.RejectAsync(1, "This is a test");
            Assert.Single(database.Context.IssueReports);
            Assert.False(rejectedIssue);
            Assert.Equal(ReportStatus.Approved, existingIssue.Status);
            Assert.Null(existingIssue.RejectionReason);
        }


        [Fact]
        public async Task ApproveAsync_PendingReportReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            var notifications =
                new Mock<IReportNotificationService>();
            IssueReportService testIssueReportService = new IssueReportService(database.Context,notifications.Object,null, NullLogger<IssueReportService>.Instance);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Pending
            };
            await database.SeedReportAsync(testIssueReport);
            var approvedIssue = await testIssueReportService.ApproveAsync(1);
            Assert.Single(database.Context.IssueReports);
            var existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Approved, existingIssue.Status);
            Assert.NotNull(existingIssue.ReviewedAt);
            Assert.True(approvedIssue.Approved);
        }

        public async Task ApproveAsync_ApprovedRejectedAndResolvedReportReturnsFailure()
        {
            await using var database = await TestDatabase.CreateAsync();
            var notifications =
                new Mock<IReportNotificationService>();
            IssueReportService testIssueReportService = new IssueReportService(database.Context, notifications.Object, null, NullLogger<IssueReportService>.Instance);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            await database.SeedReportAsync(testIssueReport);
            var approvedIssue = await testIssueReportService.ApproveAsync(1);
            Assert.Single(database.Context.IssueReports);
            var existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Approved, existingIssue.Status);
            Assert.Null(existingIssue.ReviewedAt);
            Assert.False(approvedIssue.Approved);
            existingIssue.Status = ReportStatus.Rejected;
            await database.Context.SaveChangesAsync();

            approvedIssue = await testIssueReportService.ApproveAsync(1);
            Assert.Single(database.Context.IssueReports);
            existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Rejected, existingIssue.Status);
            Assert.Null(existingIssue.ReviewedAt);
            Assert.False(approvedIssue.Approved);
            existingIssue.Status = ReportStatus.Resolved;
            await database.Context.SaveChangesAsync();

            approvedIssue = await testIssueReportService.ApproveAsync(1);
            Assert.Single(database.Context.IssueReports);
            existingIssue = database.Context.IssueReports.First();
            Assert.Equal(ReportStatus.Resolved, existingIssue.Status);
            Assert.Null(existingIssue.ReviewedAt);
            Assert.False(approvedIssue.Approved);
        }



        [Fact]
        public async Task VolunteerEvents_GetUpcomingAsyncReturnsEventsInAscendingOrderAndIncludesTodaysEvents()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            VolunteerEventService testVolunteerEventService = new VolunteerEventService(database.Context);
            VolunteerEvent testVolunteerEvent = new VolunteerEvent
            {
                Title = "Fill the hole!",
                Description = "Fill the pothole so the road is safer",
                EventDate = DateTime.UtcNow.AddDays(3),
                MaxParticipants = 4,
                IssueReportId = 1,
                IssueReport = testIssueReport
            };
            await database.SeedEventAsync(testVolunteerEvent);

            testIssueReport = new IssueReport
            {
                Title = "Tree Blocks Road",
                Description = "A tree fell down and is blocking half of the road",
                Latitude = 43.6977,
                Longitude = 23.3339,
                CreatedAt = DateTime.UtcNow.AddHours(2),
                Status = ReportStatus.Approved
            };
            testVolunteerEvent = new VolunteerEvent
            {
                Title = "Lift the tree!",
                Description = "Move the tree somewhere else so the road is safer",
                EventDate = DateTime.UtcNow.AddMinutes(2),
                MaxParticipants = 10,
                IssueReportId = 1,
                IssueReport = testIssueReport
            };
            await database.SeedEventAsync(testVolunteerEvent);


            var testVolunteerEvents = await testVolunteerEventService.GetUpcomingAsync();
            Assert.Equal(2, testVolunteerEvents.Count());
            testVolunteerEvents.Should().BeInAscendingOrder(x => x.EventDate);

        }

        [Fact]
        public async Task VolunteerEvents_GetUpcomingAsyncOnlyReturnsNewerEvents()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            VolunteerEventService testVolunteerEventService = new VolunteerEventService(database.Context);
            VolunteerEvent testVolunteerEvent = new VolunteerEvent
            {
                Title = "Fill the hole!",
                Description = "Fill the pothole so the road is safer",
                EventDate = DateTime.UtcNow.AddDays(-3),
                MaxParticipants = 4,
                IssueReportId = 1,
                IssueReport = testIssueReport
            };
            await database.SeedEventAsync(testVolunteerEvent);

            testIssueReport = new IssueReport
            {
                Title = "Tree Blocks Road",
                Description = "A tree fell down and is blocking half of the road",
                Latitude = 43.6977,
                Longitude = 23.3339,
                CreatedAt = DateTime.UtcNow.AddHours(2),
                Status = ReportStatus.Approved
            };
            testVolunteerEvent = new VolunteerEvent
            {
                Title = "Lift the tree!",
                Description = "Move the tree somewhere else so the road is safer",
                EventDate = DateTime.UtcNow.AddDays(7),
                MaxParticipants = 10,
                IssueReportId = 1,
                IssueReport = testIssueReport
            };
            await database.SeedEventAsync(testVolunteerEvent);
            var testVolunteerEvents = await testVolunteerEventService.GetUpcomingAsync();
            Assert.Single(testVolunteerEvents);
            var onlyVolunteerEvent = testVolunteerEvents.Single();
            Assert.True(onlyVolunteerEvent.EventDate > DateTime.UtcNow);
        }


        [Fact]
        public async Task VolunteerEvents_GetUpcomingAsyncReturnsEmptyListWhenNoNewerEventsExist()
        {
            await using var database = await TestDatabase.CreateAsync();
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved
            };
            VolunteerEventService testVolunteerEventService = new VolunteerEventService(database.Context);
            VolunteerEvent testVolunteerEvent = new VolunteerEvent
            {
                Title = "Fill the hole!",
                Description = "Fill the pothole so the road is safer",
                EventDate = DateTime.UtcNow.AddDays(-3),
                MaxParticipants = 4,
                IssueReportId = 1,
                IssueReport = testIssueReport
            };
            await database.SeedEventAsync(testVolunteerEvent);
            var testVolunteerEvents = await testVolunteerEventService.GetUpcomingAsync();
            Assert.Empty(testVolunteerEvents);
        }

        [Fact]
        public async Task GetByUserAsync_ReturnsIssuesFromGivenUsersDependingOnHowManyUserHasMade()
        {
            IdentityUser testUser = new IdentityUser
            {
                Id = "private-author-id-12345",
                Email = "private-author@example.com",
                UserName = "PrivateAuthorUsername"
            };
            await using var database = await TestDatabase.CreateAsync();
            IssueReportService testIssueReportService = new IssueReportService(database.Context);
            await database.SeedUserAsync(testUser);
            testUser = new IdentityUser
            {
                Id = "private-author-id-12325",
                Email = "private-autho1@example.com",
                UserName = "PrivateAuthorUsername1"
            };
            await database.SeedUserAsync(testUser);
            testUser = new IdentityUser
            {
                Id = "private-author-id-12225",
                Email = "private-author22@example.com",
                UserName = "PrivateAuthorUsernam22e"
            };
            await database.SeedUserAsync(testUser);
            IssueReport testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow,
                Status = ReportStatus.Approved,
                ReportedById = "private-author-id-12345"

            };
            await database.SeedReportAsync(testIssueReport);

            testIssueReport = new IssueReport
            {
                Title = "Tree Blocks Rpad",
                Description = "A tree fell down and is blocking half of the road",
                Latitude = 43.6977,
                Longitude = 23.3339,
                CreatedAt = DateTime.UtcNow.AddHours(2),
                Status = ReportStatus.Rejected,
                ReportedById = "private-author-id-12345"

            };
            await database.SeedReportAsync(testIssueReport);
            testIssueReport = new IssueReport
            {
                Title = "Damaged road",
                Description = "A large pothole requires repair.",
                Latitude = 42.6977,
                Longitude = 23.3219,
                CreatedAt = DateTime.UtcNow.AddHours(1),
                Status = ReportStatus.Rejected,
                ReportedById = "private-author-id-12325"

            };
            await database.SeedReportAsync(testIssueReport);
            var returnedIssue = database.Context.IssueReports;

            var returnedUserReports = await testIssueReportService.GetByUserAsync("private-author-id-12325");
            Assert.Single(returnedUserReports);
            returnedUserReports = await testIssueReportService.GetByUserAsync("private-author-id-12345");
            Assert.Equal(2,returnedUserReports.Count);
            returnedUserReports.Should().BeInDescendingOrder(x => x.CreatedAt);
            returnedUserReports = await testIssueReportService.GetByUserAsync("private-author-id-12225");
            Assert.Empty(returnedUserReports);

        }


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

            public async Task SeedReportAsync(IssueReport report)
            {
                Context.IssueReports.Add(report);

                await Context.SaveChangesAsync();

                Context.ChangeTracker.Clear();
            }

            public async Task SeedEventAsync(VolunteerEvent volunteerEvent)
            {
                Context.VolunteerEvents.Add(volunteerEvent);

                await Context.SaveChangesAsync();

                Context.ChangeTracker.Clear();
            }

            public async Task SeedRandomCategoryAsync(int categoryAmount)
            {  Random djl = new Random();
                for (int i = 1; i <= categoryAmount; i++)
                {
                    var institution = new Institution
                    {
                        Name = $"Institution {i}",
                        Abbreviation = $"INST{i}",
                        ContactEmail = $"institution{i}@example.com",
                        Phone = "0000000000"
                    };

                    Context.Categories.Add(new Category
                    {
                        Title = $"{Convert.ToChar(djl.Next(0, 26) + 65)}{Convert.ToChar(djl.Next(0, 26) + 65)}",
                        Description = $"Description {i}",
                        MarkedHexColor = "#123456",
                        Institution = institution
                    });
                }

                await Context.SaveChangesAsync();

                Context.ChangeTracker.Clear();
            }


            public async Task SeedUserAsync(IdentityUser user)
            {
                Context.Users.Add(user);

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
