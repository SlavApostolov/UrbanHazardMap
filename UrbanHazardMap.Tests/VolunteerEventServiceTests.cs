using Microsoft.EntityFrameworkCore;
using UrbanHazardMap.Data.Models;
using UrbanHazardMap.Services;
using UrbanHazardMap.Tests.Infrastructure;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Joining events
    [Collection("database")]
    public class VolunteerEventServiceTests
    {
        private readonly TestDatabase _database;

        public VolunteerEventServiceTests(TestDatabase database) => _database = database;

        private async Task<JoinResult> JoinAsync(int eventId, string userId)
        {
            await using var context = _database.CreateContext();
            return await new VolunteerEventService(context).JoinAsync(eventId, userId);
        }

        private async Task<List<string>> AddUsersAsync(int count)
        {
            var users = new List<string>();
            for (var i = 0; i < count; i++)
            {
                users.Add(await _database.AddUserAsync());
            }

            return users;
        }

        private async Task<int> CountParticipantsAsync(int eventId)
        {
            await using var context = _database.CreateContext();
            return await context.EventParticipants.CountAsync(p => p.VolunteerEventId == eventId);
        }

        [Fact]
        public async Task Join_TwentyPeopleAtOnce_AllJoinAboveTheMinimum()
        {
            var users = await AddUsersAsync(20);
            var eventId = await _database.AddEventAsync(minParticipants: 3);

            var results = await Task.WhenAll(users.Select(user => JoinAsync(eventId, user)));

            Assert.All(results, result => Assert.Equal(JoinResult.Joined, result));
            Assert.Equal(20, await CountParticipantsAsync(eventId));
        }

        [Fact]
        public async Task Create_SavesTheMinimumNumberOfParticipants()
        {
            var reportId = await _database.AddReportAsync(ReportStatus.Approved);
            await using var context = _database.CreateContext();
            var service = new VolunteerEventService(context);

            var eventId = await service.CreateAsync(
                reportId, "Clean up", "Bring gloves.", DateTime.UtcNow.AddDays(7), 8, null);

            var saved = await service.GetByIdAsync(eventId);
            Assert.Equal(8, saved!.MinParticipants);
        }

        [Fact]
        public async Task Join_SameUserTenTimesAtOnce_IsSignedUpOnce()
        {
            var userId = await _database.AddUserAsync();
            var eventId = await _database.AddEventAsync(minParticipants: 5);

            var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => JoinAsync(eventId, userId)));

            Assert.Equal(1, await CountParticipantsAsync(eventId));
            Assert.Single(results, r => r == JoinResult.Joined);
        }

        [Fact]
        public async Task Join_PastOrMissingEvent_IsRefused()
        {
            var userId = await _database.AddUserAsync();
            var pastEvent = await _database.AddEventAsync(1, DateTime.UtcNow.AddMinutes(-1));

            Assert.Equal(JoinResult.EventPassed, await JoinAsync(pastEvent, userId));
            Assert.Equal(JoinResult.NotFound, await JoinAsync(int.MaxValue, userId));
        }

        [Fact]
        public async Task Leave_RemovesTheSignUp()
        {
            var first = await _database.AddUserAsync();
            var eventId = await _database.AddEventAsync();

            Assert.Equal(JoinResult.Joined, await JoinAsync(eventId, first));

            await using (var context = _database.CreateContext())
            {
                var service = new VolunteerEventService(context);
                Assert.True(await service.LeaveAsync(eventId, first));
                Assert.False(await service.LeaveAsync(eventId, first));
            }
        }
    }
}
