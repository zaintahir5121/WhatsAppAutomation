namespace AiBabaG.Models;

/// <summary>
/// One row per user per day. Holds the JSON-serialised InsightReport so we don't
/// re-call the LLM on every page load. The "real / dynamic" content is generated
/// once a day per user — never shared between users, never hardcoded.
/// </summary>
public class DailyReadingCache
{
    public int Id { get; set; }

    public int UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }

    /// <summary>YYYY-MM-DD in UTC.</summary>
    public string DayKey { get; set; } = string.Empty;

    /// <summary>JSON-serialised InsightReport.</summary>
    public string Json { get; set; } = string.Empty;

    /// <summary>"llm" or "template" — provenance for debugging and UI badges.</summary>
    public string Source { get; set; } = "template";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
