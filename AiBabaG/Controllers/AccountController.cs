using System.Security.Claims;
using AiBabaG.Data;
using AiBabaG.Models;
using AiBabaG.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Controllers;

[Authorize]
[Route("[controller]/[action]")]
public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly IGooglePeopleService _people;
    private readonly AuthFlags _flags;
    private readonly ILogger<AccountController> _logger;

    public AccountController(AppDbContext db, IGooglePeopleService people, AuthFlags flags, ILogger<AccountController> logger)
    {
        _db = db;
        _people = people;
        _flags = flags;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (!_flags.GoogleConfigured)
            return View("LoginSetup");

        var props = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(Callback), new { returnUrl }) ?? "/",
            IsPersistent = true,
            AllowRefresh = true
        };
        return Challenge(props, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Callback(string? returnUrl = null, CancellationToken ct = default)
    {
        var auth = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);
        if (!auth.Succeeded || auth.Principal is null)
            return RedirectToAction(nameof(Login));

        var googleId = auth.Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var email    = auth.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        var name     = auth.Principal.FindFirstValue(ClaimTypes.Name) ?? auth.Principal.Identity?.Name ?? "Friend";
        var picture  = auth.Principal.FindFirstValue("urn:google:picture")
                    ?? auth.Principal.FindFirstValue("picture");
        var locale   = auth.Principal.FindFirstValue("urn:google:locale")
                    ?? auth.Principal.FindFirstValue("locale");

        if (string.IsNullOrWhiteSpace(googleId) || string.IsNullOrWhiteSpace(email))
            return RedirectToAction(nameof(Login));

        var user = await _db.UserProfiles.FirstOrDefaultAsync(u => u.GoogleId == googleId, ct);
        if (user is null)
        {
            user = new UserProfile
            {
                GoogleId = googleId,
                Email = email,
                Name = name,
                AvatarUrl = picture,
                Locale = locale,
                CreatedAt = DateTime.UtcNow,
                LastVisitAt = DateTime.UtcNow,
                VisitStreak = 1
            };
            _db.UserProfiles.Add(user);
        }
        else
        {
            user.Email = email;
            user.Name = name;
            user.AvatarUrl = picture ?? user.AvatarUrl;
            user.Locale = locale ?? user.Locale;
        }

        if (user.BirthDate is null)
        {
            var accessToken = auth.Properties?.GetTokenValue("access_token");
            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                var info = await _people.FetchAsync(accessToken!, ct);
                if (info.Birthday is not null) user.BirthDate = info.Birthday;
                if (string.IsNullOrEmpty(user.Gender) && !string.IsNullOrEmpty(info.Gender))
                    user.Gender = info.Gender;
                if (string.IsNullOrEmpty(user.Locale) && !string.IsNullOrEmpty(info.Locale))
                    user.Locale = info.Locale;
                if (string.IsNullOrEmpty(user.BirthPlace) && !string.IsNullOrEmpty(info.Country))
                    user.BirthPlace = info.Country;
            }
        }

        await _db.SaveChangesAsync(ct);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new("aibaba.googleId", user.GoogleId)
        };
        if (!string.IsNullOrEmpty(user.AvatarUrl))
            claims.Add(new Claim("aibaba.avatar", user.AvatarUrl));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(60) });

        await HttpContext.SignOutAsync(GoogleDefaults.AuthenticationScheme);

        if (user.BirthDate is null)
            return RedirectToAction(nameof(Birthday));

        return Redirect(IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Dashboard", "Home")!);
    }

    [HttpGet]
    public IActionResult Birthday()
    {
        return View(new BirthdayInputVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Birthday(BirthdayInputVm vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(vm);

        var dob = vm.BirthDate.Date;
        if (dob > DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(nameof(vm.BirthDate), "Beta, you can't be born in the future. Stars checked.");
            return View(vm);
        }
        if (dob.Year < 1900)
        {
            ModelState.AddModelError(nameof(vm.BirthDate), "Baba's database starts from 1900 onwards.");
            return View(vm);
        }

        var userId = User.GetAiBabaUserId();
        if (userId is null) return RedirectToAction(nameof(Login));

        var user = await _db.UserProfiles.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return RedirectToAction(nameof(Login));

        user.BirthDate = dob;
        user.BirthTime = vm.BirthTime;
        user.BirthPlace = vm.BirthPlace?.Trim() ?? user.BirthPlace;
        await _db.SaveChangesAsync(ct);

        return RedirectToAction("Dashboard", "Home");
    }

    [HttpGet]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Development-only stand-in for Google sign-in. Lets you test the full flow
    /// without configuring Google OAuth. Will return 404 in any non-Development env.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> DevLogin([FromServices] IWebHostEnvironment env,
        string? email = null, string? name = null, string? dob = null, CancellationToken ct = default)
    {
        if (!env.IsDevelopment()) return NotFound();

        email ??= "dev@aibabag.com";
        name ??= "Dev Tester";

        var googleId = $"dev-{email}";
        var user = await _db.UserProfiles.FirstOrDefaultAsync(u => u.GoogleId == googleId, ct);
        if (user is null)
        {
            user = new UserProfile
            {
                GoogleId = googleId,
                Email = email,
                Name = name,
                AvatarUrl = null,
                Locale = "en-IN",
                CreatedAt = DateTime.UtcNow,
                LastVisitAt = DateTime.UtcNow,
                VisitStreak = 1
            };
            _db.UserProfiles.Add(user);
        }
        if (DateTime.TryParse(dob, out var dobDate))
            user.BirthDate = dobDate.Date;
        await _db.SaveChangesAsync(ct);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new("aibaba.googleId", user.GoogleId)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        return user.BirthDate is null
            ? RedirectToAction(nameof(Birthday))
            : RedirectToAction("Dashboard", "Home");
    }

    private bool IsLocalUrl(string? url) => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url);
}

public static class ClaimsPrincipalExtensions
{
    public static int? GetAiBabaUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : null;
    }
}
