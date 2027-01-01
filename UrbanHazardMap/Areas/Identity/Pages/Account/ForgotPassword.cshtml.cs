using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using UrbanHazardMap.Services;

namespace UrbanHazardMap.Areas.Identity.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(
            UserManager<IdentityUser> userManager,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<ForgotPasswordModel> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(Input.Email);

            // Same answer for unknown emails, so nobody can check who has an account
            if (user != null)
            {
                await SendResetLinkAsync(user);
            }

            return RedirectToPage("./ForgotPasswordConfirmation");
        }

        private async Task SendResetLinkAsync(IdentityUser user)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            // App:PublicUrl should be set on a real server, so the link does not depend on the request
            var baseUrl = _configuration["App:PublicUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            }

            var link = $"{baseUrl.TrimEnd('/')}/Identity/Account/ResetPassword?code={code}";
            var body =
                "<p>You asked to reset your UrbanHazardMap password.</p>" +
                $"<p><a href=\"{HtmlEncoder.Default.Encode(link)}\">Choose a new password</a></p>" +
                "<p>The link works for one hour. If you did not ask for it, ignore this email.</p>";

            try
            {
                await _emailService.SendAsync(user.Email!, user.Email!, "Reset your UrbanHazardMap password", body);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The password reset email could not be sent.");
            }
        }
    }
}
