using System.Text.Json;
using AiBabaG.Data;
using AiBabaG.Models;
using AiBabaG.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly IAstroEngine _astro;
    private readonly IInsightGenerator _insights;
    private readonly IFamousPeopleService _famousPeople;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        AppDbContext db,
        IAstroEngine astro,
        IInsightGenerator insights,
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
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(Dashboard));
        return View();
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var userId = User.GetAiBabaUserId();
        if (userId is null) return RedirectToAction("Login", "Account");

        var user = await _db.UserProfiles
            .Include(u => u.Messages.OrderByDescending(m => m.CreatedAt).Take(20))
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null) return RedirectToAction("Login", "Account");

        if (user.BirthDate is null)
            return RedirectToAction("Birthday", "Account");

        UpdateStreak(user);
        await _db.SaveChangesAsync(ct);

        var astro = _astro.Build(user.BirthDate.Value);

        IReadOnlyList<FamousPerson> twins;
        try
        {
            twins = await _famousPeople.GetForBirthdayAsync(
                user.BirthDate.Value.Month, user.BirthDate.Value.Day, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Famous-people lookup failed");
            twins = Array.Empty<FamousPerson>();
        }

        var dayKey = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var cached = await _db.DailyReadings
            .FirstOrDefaultAsync(r => r.UserProfileId == user.Id && r.DayKey == dayKey, ct);

        InsightReport report;
        string source;

        if (cached is not null && !string.IsNullOrEmpty(cached.Json))
        {
            try
            {
                report = JsonSerializer.Deserialize<InsightReport>(cached.Json) ?? new InsightReport();
                report.Astro = astro;
                report.FamousTwins = twins.Take(12).ToList();
                source = cached.Source;
            }
            catch
            {
                (report, source) = await _insights.GenerateAsync(user, astro, twins, ct);
                await UpsertCacheAsync(cached, user.Id, dayKey, report, source, ct);
            }
        }
        else
        {
            (report, source) = await _insights.GenerateAsync(user, astro, twins, ct);
            await UpsertCacheAsync(cached, user.Id, dayKey, report, source, ct);
        }

        var vm = new DashboardVm
        {
            User = user,
            Report = report,
            RecentMessages = user.Messages.OrderBy(m => m.CreatedAt).ToList(),
            ReadingSource = source
        };

        return View(vm);
    }

    [HttpPost("/Home/RegenerateReading")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateReading(CancellationToken ct)
    {
        var userId = User.GetAiBabaUserId();
        if (userId is null) return Unauthorized();

        var dayKey = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var existing = await _db.DailyReadings
            .FirstOrDefaultAsync(r => r.UserProfileId == userId && r.DayKey == dayKey, ct);
        if (existing is not null)
        {
            _db.DailyReadings.Remove(existing);
            await _db.SaveChangesAsync(ct);
        }
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [HttpGet]
    [AllowAnonymous]
    public IActionResult About() => View();

    [HttpGet("/health")]
    [AllowAnonymous]
    public IActionResult HealthCheck() => Content("OK", "text/plain");

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    private async Task UpsertCacheAsync(
        DailyReadingCache? existing, int userId, string dayKey, InsightReport report, string source, CancellationToken ct)
    {
        // Avoid serialising twins / astro into the cache — they vary or are computed on read.
        var slim = new InsightReport
        {
            DailyRoast = report.DailyRoast,
            DailyAdvice = report.DailyAdvice,
            DailyMantra = report.DailyMantra,
            FunFacts = report.FunFacts,
            Career = report.Career,
            Health = report.Health,
            Wealth = report.Wealth,
            Education = report.Education,
            Relationships = report.Relationships,
            Growth = report.Growth,
            Travel = report.Travel,
            Family = report.Family
        };
        var json = JsonSerializer.Serialize(slim);

        if (existing is null)
        {
            _db.DailyReadings.Add(new DailyReadingCache
            {
                UserProfileId = userId,
                DayKey = dayKey,
                Json = json,
                Source = source,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.Json = json;
            existing.Source = source;
            existing.CreatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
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
