using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UrbanHazardMap.Controllers;
using UrbanHazardMap.Data;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Task 21: the protection of the admin panel.
    public class AdminControllerTests
    {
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
