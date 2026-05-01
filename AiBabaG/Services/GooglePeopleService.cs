using System.Net.Http.Headers;
using System.Text.Json;

namespace AiBabaG.Services;

public interface IGooglePeopleService
{
    Task<GooglePersonInfo> FetchAsync(string accessToken, CancellationToken ct = default);
}

public record GooglePersonInfo(
    DateTime? Birthday,
    string? Gender,
    string? Locale,
    string? Country);

/// <summary>
/// Calls Google People API to retrieve birthday + gender + locale for the signed-in user.
/// Requires the OAuth scope "https://www.googleapis.com/auth/user.birthday.read"
/// (and optionally "user.gender.read" / "user.addresses.read" for extras).
/// </summary>
public class GooglePeopleService : IGooglePeopleService
{
    private const string Endpoint =
        "https://people.googleapis.com/v1/people/me?personFields=birthdays,genders,locales,addresses";

    private readonly IHttpClientFactory _http;
    private readonly ILogger<GooglePeopleService> _logger;

    public GooglePeopleService(IHttpClientFactory http, ILogger<GooglePeopleService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<GooglePersonInfo> FetchAsync(string accessToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            return new GooglePersonInfo(null, null, null, null);

        try
        {
            using var http = _http.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            using var req = new HttpRequestMessage(HttpMethod.Get, Endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var resp = await http.SendAsync(req, ct);
            resp.EnsureSuccessStatusCode();
            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            var root = doc.RootElement;

            DateTime? birthday = null;
            if (root.TryGetProperty("birthdays", out var bds) && bds.ValueKind == JsonValueKind.Array)
            {
                foreach (var b in bds.EnumerateArray())
                {
                    if (!b.TryGetProperty("date", out var d)) continue;
                    int year = d.TryGetProperty("year", out var yEl) ? yEl.GetInt32() : 0;
                    int month = d.TryGetProperty("month", out var mEl) ? mEl.GetInt32() : 0;
                    int day = d.TryGetProperty("day", out var dEl) ? dEl.GetInt32() : 0;
                    if (year > 1900 && month is >= 1 and <= 12 && day is >= 1 and <= 31)
                    {
                        try { birthday = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc); }
                        catch { /* ignore invalid */ }
                        if (birthday is not null) break;
                    }
                }
            }

            string? gender = null;
            if (root.TryGetProperty("genders", out var gs) && gs.ValueKind == JsonValueKind.Array && gs.GetArrayLength() > 0)
            {
                var g = gs[0];
                if (g.TryGetProperty("formattedValue", out var gv)) gender = gv.GetString();
                else if (g.TryGetProperty("value", out var gv2)) gender = gv2.GetString();
            }

            string? locale = null;
            if (root.TryGetProperty("locales", out var ls) && ls.ValueKind == JsonValueKind.Array && ls.GetArrayLength() > 0)
            {
                var l = ls[0];
                if (l.TryGetProperty("value", out var lv)) locale = lv.GetString();
            }

            string? country = null;
            if (root.TryGetProperty("addresses", out var ads) && ads.ValueKind == JsonValueKind.Array && ads.GetArrayLength() > 0)
            {
                var a = ads[0];
                if (a.TryGetProperty("country", out var c)) country = c.GetString();
            }

            return new GooglePersonInfo(birthday, gender, locale, country);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Google People API call failed");
            return new GooglePersonInfo(null, null, null, null);
        }
    }
}
