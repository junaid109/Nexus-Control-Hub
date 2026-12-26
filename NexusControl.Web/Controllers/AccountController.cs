using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NexusControl.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IConfiguration configuration, ILogger<AccountController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            var expectedUser = _configuration["Admin:Username"];
            var expectedPassword = _configuration["Admin:Password"];

            if (string.IsNullOrEmpty(expectedUser) || string.IsNullOrEmpty(expectedPassword))
            {
                _logger.LogError("Admin credentials are not configured. Set Admin:Username and Admin:Password via user-secrets or environment variables.");
                ModelState.AddModelError(string.Empty, "Admin login is not configured on this server.");
                return View();
            }

            if (!FixedTimeEquals(username ?? string.Empty, expectedUser) |
                !FixedTimeEquals(password ?? string.Empty, expectedPassword))
            {
                _logger.LogWarning("Failed admin login attempt for user {User}", username);
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View();
            }

            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, expectedUser), new Claim(ClaimTypes.Role, "Admin") },
                CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            // Hash both sides first so the comparison length doesn't leak the secret's length.
            var ha = SHA256.HashData(Encoding.UTF8.GetBytes(a));
            var hb = SHA256.HashData(Encoding.UTF8.GetBytes(b));
            return CryptographicOperations.FixedTimeEquals(ha, hb);
        }
    }
}
