using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UrbanHazardMap.Controllers;
using UrbanHazardMap.Data;
using UrbanHazardMap.Tests.Infrastructure;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Tasks 20 and 21: the Admin role and the protection of the admin panel.
    [Collection("database")]
    public class AdminRoleTests
    {
        private readonly TestDatabase _database;

        public AdminRoleTests(TestDatabase database) => _database = database;

        private async Task SeedAsync(string email)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(_database.ConnectionString));
            services.AddIdentityCore<IdentityUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            await using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            await IdentitySeeder.SeedRolesAsync(
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
                scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(),
                email,
                "Test-pass-1!");
        }

        private async Task<int> CountAdminsAsync(string email)
        {
            await using var context = _database.CreateContext();
            return await (
                from user in context.Users
                join userRole in context.UserRoles on user.Id equals userRole.UserId
                join role in context.Roles on userRole.RoleId equals role.Id
                where user.Email == email && role.Name == RoleNames.Admin
                select user).CountAsync();
        }

        [Fact]
        public async Task Seeder_RunTwice_CreatesOneAdmin()
        {
            var email = $"{Guid.NewGuid():N}@test.local";

            await SeedAsync(email);
            await SeedAsync(email);

            Assert.Equal(1, await CountAdminsAsync(email));
        }

        [Theory]
        [InlineData(typeof(AdminReportController))]
        [InlineData(typeof(AdminCategoryController))]
        [InlineData(typeof(AdminInstitutionController))]
        public void AdminControllers_AllowOnlyTheAdminRole(Type controller)
        {
            var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

            Assert.Equal(RoleNames.Admin, authorize?.Roles);
        }

        [Theory]
        [InlineData(nameof(AdminReportController.Approve))]
        [InlineData(nameof(AdminReportController.Reject))]
        public void StatusChanges_ArePostWithAntiForgeryToken(string action)
        {
            var method = typeof(AdminReportController).GetMethod(action)!;

            Assert.NotNull(method.GetCustomAttribute<HttpPostAttribute>());
            Assert.NotNull(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        }
    }
}
