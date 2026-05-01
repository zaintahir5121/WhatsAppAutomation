using AIBabaG.Web.Models;
using AIBabaG.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIBabaG.Web.Controllers;

public class HomeController : Controller
{
    private readonly ICosmicProfileService _cosmicProfileService;

    public HomeController(ICosmicProfileService cosmicProfileService)
    {
        _cosmicProfileService = cosmicProfileService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] string? mood, [FromQuery] bool camera = false, [FromQuery] string? dob = null, CancellationToken cancellationToken = default)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            ViewData["EnableGuestLogin"] = true;
            return View(model: null);
        }

        DateTime? parsedDob = null;
        if (!string.IsNullOrWhiteSpace(dob) && DateTime.TryParse(dob, out var d))
        {
            parsedDob = d.Date;
        }

        var vm = await _cosmicProfileService.BuildExperienceAsync(User, HttpContext, mood, camera, parsedDob, cancellationToken);
        return View(vm);
    }

    [Authorize]
    [HttpPost("home/refresh")]
    [ValidateAntiForgeryToken]
    public IActionResult Refresh([FromForm] string? mood, [FromForm] bool cameraEnabled, [FromForm] string? dob)
    {
        var query = new Dictionary<string, string?>
        {
            ["mood"] = mood,
            ["camera"] = cameraEnabled.ToString().ToLowerInvariant(),
            ["dob"] = dob
        };

        var qs = string.Join("&", query.Where(kv => !string.IsNullOrWhiteSpace(kv.Value)).Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value!)}"));
        return Redirect($"/{(string.IsNullOrEmpty(qs) ? string.Empty : "?" + qs)}");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
    }
}
