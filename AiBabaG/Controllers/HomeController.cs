using AiBabaG.Data;
using AiBabaG.Models;
using AiBabaG.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Controllers;

public class HomeController : Controller
{
    private const string UserCookie = "aibaba_user_id";

    private readonly AppDbContext _db;
    private readonly IAstroEngine _astro;
    private readonly IInsightEngine _insights;
    private readonly IFamousPeopleService _famousPeople;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        AppDbContext db,
        IAstroEngine astro,
        IInsightEngine insights,
        IFamousPeopleService famousPeople,
        ILogger<HomeController> logger)
    {
        _db = db;
        _astro = astro;
        _insights = insights;
        _famousPeople = famousPeople;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new CrystalBallInputVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CrystalBallInputVm vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(vm);

        var dob = vm.BirthDate.Date;
        if (dob > DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(nameof(vm.BirthDate), "Beta, you can't be born in the future. Stars checked. ⏳");
            return View(vm);
        }
        if (dob.Year < 1900)
        {
            ModelState.AddModelError(nameof(vm.BirthDate), "Baba's database starts from 1900 onwards. 📜");
            return View(vm);
        }

        var user = new UserProfile
        {
            Name = vm.Name.Trim(),
            BirthDate = dob,
            BirthTime = vm.BirthTime,
            BirthPlace = vm.BirthPlace?.Trim(),
            Gender = vm.Gender?.Trim(),
            CreatedAt = DateTime.UtcNow,
            LastVisitAt = DateTime.UtcNow,
            VisitStreak = 1
        };

        _db.UserProfiles.Add(user);
        await _db.SaveChangesAsync(ct);

        Response.Cookies.Append(UserCookie, user.Id.ToString(), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax
        });

        return RedirectToAction(nameof(Dashboard), new { id = user.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard(int id, CancellationToken ct)
    {
        var user = await _db.UserProfiles
            .Include(u => u.Messages.OrderByDescending(m => m.CreatedAt).Take(20))
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        if (user is null) return RedirectToAction(nameof(Index));

        UpdateStreak(user);
        await _db.SaveChangesAsync(ct);

        var astro = _astro.Build(user.BirthDate);

        IReadOnlyList<FamousPerson> twins;
        try
        {
            twins = await _famousPeople.GetForBirthdayAsync(user.BirthDate.Month, user.BirthDate.Day, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Famous-people lookup failed; continuing without twins.");
            twins = Array.Empty<FamousPerson>();
        }

        var report = _insights.Build(user, astro, twins);

        var vm = new DashboardVm
        {
            User = user,
            Report = report,
            RecentMessages = user.Messages.OrderBy(m => m.CreatedAt).ToList()
        };

        Response.Cookies.Append(UserCookie, user.Id.ToString(), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax
        });

        return View(vm);
    }

    [HttpGet]
    public IActionResult Reset()
    {
        Response.Cookies.Delete(UserCookie);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Privacy() => View();

    [HttpGet]
    public IActionResult About() => View();

    [HttpGet("/health")]
    public IActionResult HealthCheck() => Content("OK", "text/plain");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    private static void UpdateStreak(UserProfile user)
    {
        var today = DateTime.UtcNow.Date;
        var last = user.LastVisitAt.Date;
        if (last == today) return;
        if (last == today.AddDays(-1)) user.VisitStreak += 1;
        else user.VisitStreak = 1;
        user.LastVisitAt = DateTime.UtcNow;
    }
}
