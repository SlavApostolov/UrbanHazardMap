using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using UrbanHazardMap.Areas.Identity.Pages.Account;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Tests.Infrastructure;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Tasks 36 and 37: consent, data export and account deletion.
    [Collection("database")]
    public class PersonalDataServiceTests
    {
        private readonly TestDatabase _database;

        public PersonalDataServiceTests(TestDatabase database) => _database = database;

        // One user with a report, a confirmation, a sign-up and an organised event.
        private async Task<(string UserId, int ReportId, int EventId)> AddActiveUserAsync()
        {
            var userId = await _database.AddUserAsync();
            var reportId = await _database.AddReportAsync(ReportStatus.Approved, userId);
            var eventId = await _database.AddEventAsync(null, organiserId: userId);
            var otherReportId = await _database.AddReportAsync(ReportStatus.Approved);

            await using var context = _database.CreateContext();
            context.ReportConfirmations.Add(new ReportConfirmation { IssueReportId = otherReportId, UserId = userId });
            context.EventParticipants.Add(new EventParticipant { VolunteerEventId = eventId, UserId = userId });
            await context.SaveChangesAsync();

            return (userId, reportId, eventId);
        }

        [Fact]
        public async Task Export_ContainsOnlyTheUsersOwnData()
        {
            var me = await AddActiveUserAsync();
            await AddActiveUserAsync();

            await using var context = _database.CreateContext();
            var export = await new PersonalDataService(context).GetAsync(me.UserId);

            Assert.Single(export.Reports);
            Assert.Single(export.Confirmations);
            Assert.Single(export.EventSignUps);
            Assert.Single(export.OrganisedEvents);
        }

        [Fact]
        public async Task DeletingTheAccount_AnonymisesPublicContentAndRemovesPersonalRows()
        {
            var me = await AddActiveUserAsync();

            await using (var context = _database.CreateContext())
            {
                context.Users.Remove(await context.Users.SingleAsync(u => u.Id == me.UserId));
                await context.SaveChangesAsync();
            }

            await using var check = _database.CreateContext();
            Assert.Null((await check.IssueReports.SingleAsync(r => r.Id == me.ReportId)).ReportedById);
            Assert.Null((await check.VolunteerEvents.SingleAsync(e => e.Id == me.EventId)).CreatedById);
            Assert.False(await check.ReportConfirmations.AnyAsync(c => c.UserId == me.UserId));
            Assert.False(await check.EventParticipants.AnyAsync(p => p.UserId == me.UserId));
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public void Registration_RequiresAcceptingThePrivacyNotice(bool accepted, bool expectedValid)
        {
            var input = new RegisterModel.InputModel
            {
                Email = "someone@test.local",
                Password = "Test-pass-1!",
                ConfirmPassword = "Test-pass-1!",
                AcceptPrivacy = accepted
            };

            var valid = Validator.TryValidateObject(
                input, new ValidationContext(input), new List<ValidationResult>(), validateAllProperties: true);

            Assert.Equal(expectedValid, valid);
        }
    }
}
