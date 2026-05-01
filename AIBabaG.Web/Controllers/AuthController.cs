using System.Security.Claims;
using AIBabaG.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AIBabaG.Web.Controllers;

[Route("auth")]
public class AuthController : Controller
{
    private readonly GoogleAuthOptions _googleOptions;
    private readonly DevModeOptions _devModeOptions;

    public AuthController(IOptions<GoogleAuthOptions> googleOptions, IOptions<DevModeOptions> devModeOptions)
    {
        _googleOptions = googleOptions.Value;
        _devModeOptions = devModeOptions.Value;
    }

    [HttpGet("login")]
    public IActionResult Login() => RedirectToAction("Index", "Home");

    [HttpGet("google")]
    public async Task<IActionResult> GoogleLogin(string? returnUrl = "/")
    {
        if (!_googleOptions.EnableGoogleAuth ||
            string.IsNullOrWhiteSpace(_googleOptions.ClientId) ||
            string.IsNullOrWhiteSpace(_googleOptions.ClientSecret))
        {
            TempData["AuthError"] = "Google login is disabled. Use guest mode in local debug or configure Google credentials.";
            return Redirect(returnUrl ?? "/");
        }

        var schemeProvider = HttpContext.RequestServices.GetRequiredService<IAuthenticationSchemeProvider>();
        var scheme = await schemeProvider.GetSchemeAsync(GoogleDefaults.AuthenticationScheme);
        if (scheme is null)
        {
            TempData["AuthError"] = "Google auth handler is not registered. Check appsettings and restart the app.";
            return Redirect(returnUrl ?? "/");
        }

        var props = new AuthenticationProperties { RedirectUri = returnUrl ?? "/" };
        return Challenge(props, GoogleDefaults.AuthenticationScheme);
    }

    [HttpPost("guest")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuestLogin([FromForm] string? name, [FromForm] string? dob, string? returnUrl = "/")
    {
        if (!_devModeOptions.EnableGuestLogin)
        {
            TempData["AuthError"] = "Guest mode is disabled.";
            return Redirect(returnUrl ?? "/");
        }

        var displayName = string.IsNullOrWhiteSpace(name) ? "Guest Explorer" : name.Trim();
        var externalId = $"guest-{Guid.NewGuid():N}";

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, externalId),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, $"{externalId}@local"),
            new("auth_mode", "guest"),
            new("picture", "/images/avatar-default.svg")
        };

        if (!string.IsNullOrWhiteSpace(dob) && DateTime.TryParse(dob, out var parsedDob))
        {
            claims.Add(new Claim("dob", parsedDob.ToString("yyyy-MM-dd")));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        return Redirect(returnUrl ?? "/");
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}
