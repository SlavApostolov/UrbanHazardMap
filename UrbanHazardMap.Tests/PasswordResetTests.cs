using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UrbanHazardMap.Areas.Identity.Pages.Account;
using UrbanHazardMap.Data;
using UrbanHazardMap.Services;
using UrbanHazardMap.Tests.Infrastructure;
using Xunit;

namespace UrbanHazardMap.Tests
{
    // Forgotten password: email with a link, then a new password
    [Collection("database")]
    public class PasswordResetTests : IDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        private readonly UserManager<IdentityUser> _users;
        private readonly List<string> _sentEmails = new();

        public PasswordResetTests(TestDatabase database)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(database.ConnectionString));
            services.AddIdentityCore<IdentityUser>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
            _users = _scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }

        private async Task<IdentityUser> AddUserAsync()
        {
            var email = $"{Guid.NewGuid():N}@test.local";
            var user = new IdentityUser { UserName = email, Email = email };
            Assert.True((await _users.CreateAsync(user, "Old-pass-1!")).Succeeded);
            return user;
        }

        private async Task<IActionResult> AskForLinkAsync(string email)
        {
            var emailService = new Mock<IEmailService>();
            emailService
                .Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), null))
                .Callback<string, string, string, string, EmailAttachment?>((_, _, _, body, _) => _sentEmails.Add(body));

            var http = new DefaultHttpContext();
            http.Request.Scheme = "https";
            http.Request.Host = new HostString("hazardmap.test");

            var page = new ForgotPasswordModel(_users, emailService.Object,
                new ConfigurationBuilder().Build(), NullLogger<ForgotPasswordModel>.Instance)
            {
                PageContext = new PageContext { HttpContext = http }
            };
            page.Input.Email = email;
            return await page.OnPostAsync();
        }

        private string CodeFromEmail() =>
            Regex.Match(_sentEmails.Single(), @"code=([A-Za-z0-9_\-]+)").Groups[1].Value;

        private Task<IActionResult> ResetAsync(string email, string code, string password)
        {
            var page = new ResetPasswordModel(_users);
            page.Input.Email = email;
            page.Input.Code = code;
            page.Input.Password = password;
            page.Input.ConfirmPassword = password;
            return page.OnPostAsync();
        }

        [Fact]
        public async Task UnknownEmail_GetsTheSameAnswer_ButNoEmail()
        {
            var result = await AskForLinkAsync("nobody@test.local");

            Assert.IsType<RedirectToPageResult>(result);
            Assert.Empty(_sentEmails);
        }

        [Fact]
        public async Task Link_SetsANewPassword_OnlyOnce()
        {
            var user = await AddUserAsync();
            await AskForLinkAsync(user.Email!);
            var code = CodeFromEmail();

            Assert.IsType<RedirectToPageResult>(await ResetAsync(user.Email!, code, "New-pass-1!"));
            Assert.True(await _users.CheckPasswordAsync(user, "New-pass-1!"));
            Assert.False(await _users.CheckPasswordAsync(user, "Old-pass-1!"));

            Assert.IsType<PageResult>(await ResetAsync(user.Email!, code, "Third-pass-1!"));
            Assert.True(await _users.CheckPasswordAsync(user, "New-pass-1!"));
        }

        [Fact]
        public async Task Link_DoesNotWorkForAnotherAccount()
        {
            var owner = await AddUserAsync();
            var other = await AddUserAsync();
            await AskForLinkAsync(owner.Email!);

            var result = await ResetAsync(other.Email!, CodeFromEmail(), "New-pass-1!");

            Assert.IsType<PageResult>(result);
            Assert.True(await _users.CheckPasswordAsync(other, "Old-pass-1!"));
        }
    }
}
