using AiBabaG.Models;

namespace AiBabaG.Services;

public interface IInsightGenerator
{
    /// <summary>
    /// Generates a fully personalized insight report for this user for today.
    /// Implementations MUST return user/day-specific content (no shared static text).
    /// </summary>
    Task<(InsightReport report, string source)> GenerateAsync(
        UserProfile user,
        AstroProfile astro,
        IReadOnlyList<FamousPerson> twins,
        CancellationToken ct = default);
}
