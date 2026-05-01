using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using AiBabaG.Data;
using AiBabaG.Models;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Services;

public interface IFamousPeopleService
{
    /// <summary>
    /// Get cached or freshly-fetched famous people born on the same month/day as the user.
    /// </summary>
    Task<IReadOnlyList<FamousPerson>> GetForBirthdayAsync(int month, int day, CancellationToken ct = default);
}

public class WikipediaFamousPeopleService : IFamousPeopleService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromDays(30);
    private static readonly ConcurrentDictionary<(int m, int d), SemaphoreSlim> Locks = new();

    private readonly IHttpClientFactory _httpFactory;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WikipediaFamousPeopleService> _logger;

    public WikipediaFamousPeopleService(
        IHttpClientFactory httpFactory,
        IServiceScopeFactory scopeFactory,
        ILogger<WikipediaFamousPeopleService> logger)
    {
        _httpFactory = httpFactory;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FamousPerson>> GetForBirthdayAsync(int month, int day, CancellationToken ct = default)
    {
        if (month is < 1 or > 12 || day is < 1 or > 31) return Array.Empty<FamousPerson>();

        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var cached = await db.FamousPeople
                .Where(p => p.BirthMonth == month && p.BirthDay == day)
                .ToListAsync(ct);

            if (cached.Count > 0 && cached.Max(p => p.FetchedAt) > DateTime.UtcNow - CacheTtl)
                return cached.OrderByDescending(p => p.BirthYear).ToList();
        }

        var gate = Locks.GetOrAdd((month, day), _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var cached = await db.FamousPeople
                .Where(p => p.BirthMonth == month && p.BirthDay == day)
                .ToListAsync(ct);

            if (cached.Count > 0 && cached.Max(p => p.FetchedAt) > DateTime.UtcNow - CacheTtl)
                return cached.OrderByDescending(p => p.BirthYear).ToList();

            List<FamousPerson> fetched;
            try
            {
                fetched = await FetchFromWikipediaAsync(month, day, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Wikipedia fetch failed for {M}/{D}; returning stale cache if any.", month, day);
                return cached.OrderByDescending(p => p.BirthYear).ToList();
            }

            if (fetched.Count == 0)
                return cached.OrderByDescending(p => p.BirthYear).ToList();

            db.FamousPeople.RemoveRange(cached);
            await db.FamousPeople.AddRangeAsync(fetched, ct);
            await db.SaveChangesAsync(ct);

            return fetched.OrderByDescending(p => p.BirthYear).ToList();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<List<FamousPerson>> FetchFromWikipediaAsync(int month, int day, CancellationToken ct)
    {
        var http = _httpFactory.CreateClient(nameof(WikipediaFamousPeopleService));
        if (http.BaseAddress is null)
            http.BaseAddress = new Uri("https://en.wikipedia.org/");

        if (!http.DefaultRequestHeaders.Contains("User-Agent"))
            http.DefaultRequestHeaders.Add("User-Agent", "AiBabaG/1.0 (+https://aibabag.com; cosmic.fun) dotnet/8");
        if (!http.DefaultRequestHeaders.Contains("Accept"))
            http.DefaultRequestHeaders.Add("Accept", "application/json");

        var url = $"api/rest_v1/feed/onthisday/births/{month:00}/{day:00}";
        using var resp = await http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (!doc.RootElement.TryGetProperty("births", out var births) || births.ValueKind != JsonValueKind.Array)
            return new List<FamousPerson>();

        var list = new List<FamousPerson>();

        foreach (var entry in births.EnumerateArray())
        {
            int year = entry.TryGetProperty("year", out var y) && y.ValueKind == JsonValueKind.Number
                ? y.GetInt32()
                : 0;

            string description = entry.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "";

            if (!entry.TryGetProperty("pages", out var pages) || pages.ValueKind != JsonValueKind.Array) continue;
            if (pages.GetArrayLength() == 0) continue;

            var page = pages[0];

            string name = page.TryGetProperty("normalizedtitle", out var nt)
                ? nt.GetString() ?? ""
                : page.TryGetProperty("titles", out var titles) && titles.TryGetProperty("normalized", out var n2)
                    ? n2.GetString() ?? ""
                    : "";

            if (string.IsNullOrWhiteSpace(name)) continue;

            string? thumb = null;
            if (page.TryGetProperty("thumbnail", out var th) && th.TryGetProperty("source", out var src))
                thumb = src.GetString();

            string? wikiUrl = null;
            if (page.TryGetProperty("content_urls", out var urls)
                && urls.TryGetProperty("desktop", out var desk)
                && desk.TryGetProperty("page", out var pageUrl))
            {
                wikiUrl = pageUrl.GetString();
            }

            if (string.IsNullOrWhiteSpace(description)
                && page.TryGetProperty("description", out var pd))
            {
                description = pd.GetString() ?? "";
            }

            list.Add(new FamousPerson
            {
                BirthMonth = month,
                BirthDay = day,
                BirthYear = year,
                Name = name,
                Description = Trim(description, 240),
                ImageUrl = thumb,
                WikipediaUrl = wikiUrl,
                FetchedAt = DateTime.UtcNow
            });
        }

        var ranked = list
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(p => !string.IsNullOrEmpty(p.ImageUrl))
            .ThenByDescending(p => p.BirthYear)
            .Take(24)
            .ToList();

        return ranked;
    }

    private static string Trim(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Length <= max ? s : s[..max].TrimEnd() + "…";
    }
}
