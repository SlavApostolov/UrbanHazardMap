using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using UrbanHazardMap.Data;
using UrbanHazardMap.Data.Models;
using Xunit;

namespace UrbanHazardMap.Tests.Infrastructure
{
    // A real PostgreSQL database that exists only while the tests run.
    // The services rely on transactions, unique indexes and PostgreSQL error codes,
    // which the EF in-memory provider does not have.
    //
    // The server and login come from UHM_TEST_CONNECTION or, if it is not set,
    // from the web project's user-secrets. The database name is always replaced,
    // so the development database is never touched.
    public sealed class TestDatabase : IAsyncLifetime
    {
        private DbContextOptions<ApplicationDbContext> _options = null!;

        public string ConnectionString { get; private set; } = "";

        public async Task InitializeAsync()
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets(typeof(Program).Assembly)
                .Build();

            var connectionString = Environment.GetEnvironmentVariable("UHM_TEST_CONNECTION")
                ?? configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Set UHM_TEST_CONNECTION or the DefaultConnection user-secret to run the database tests.");

            var builder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Database = $"uhm_test_{Guid.NewGuid():N}"
            };

            _options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(builder.ConnectionString)
                .Options;
            ConnectionString = builder.ConnectionString;

            await using var context = CreateContext();
            await context.Database.MigrateAsync();
        }

        public async Task DisposeAsync()
        {
            await using var context = CreateContext();
            await context.Database.EnsureDeletedAsync();
        }

        // Every "request" gets its own context, as in the web application.
        public ApplicationDbContext CreateContext() => new(_options);

        public async Task<string> AddUserAsync()
        {
            var name = $"{Guid.NewGuid():N}@test.local";
            var user = new IdentityUser { UserName = name, Email = name };

            await using var context = CreateContext();
            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user.Id;
        }

        public async Task<Category> AddCategoryAsync()
        {
            var unique = Guid.NewGuid().ToString("N");
            var category = new Category
            {
                Title = $"Category {unique}",
                MarkedHexColor = "#336699",
                Institution = new Institution
                {
                    Name = $"Institution {unique}",
                    Abbreviation = "TST",
                    ContactEmail = $"{unique}@institution.local",
                    Phone = "02 000 0000"
                }
            };

            await using var context = CreateContext();
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            return category;
        }

        public async Task<int> AddReportAsync(
            ReportStatus status,
            string? authorId = null,
            params Category[] categories)
        {
            if (categories.Length == 0)
            {
                categories = new[] { await AddCategoryAsync() };
            }

            await using var context = CreateContext();
            var ids = categories.Select(c => c.Id).ToList();

            var report = new IssueReport
            {
                Title = "Broken street light",
                Description = "The lamp does not work.",
                Latitude = 42.69,
                Longitude = 23.32,
                ReportedById = authorId,
                Status = status,
                Categories = await context.Categories.Where(c => ids.Contains(c.Id)).ToListAsync()
            };

            context.IssueReports.Add(report);
            await context.SaveChangesAsync();
            return report.Id;
        }

        public async Task<int> AddEventAsync(int? maxParticipants, DateTime? date = null, string? organiserId = null)
        {
            var reportId = await AddReportAsync(ReportStatus.Approved);

            await using var context = CreateContext();
            var volunteerEvent = new VolunteerEvent
            {
                IssueReportId = reportId,
                Title = "Clean up",
                Description = "Bring gloves.",
                EventDate = date ?? DateTime.UtcNow.AddDays(7),
                MaxParticipants = maxParticipants,
                CreatedById = organiserId
            };

            context.VolunteerEvents.Add(volunteerEvent);
            await context.SaveChangesAsync();
            return volunteerEvent.Id;
        }
    }

    [CollectionDefinition("database")]
    public sealed class DatabaseCollection : ICollectionFixture<TestDatabase>
    {
    }
}
