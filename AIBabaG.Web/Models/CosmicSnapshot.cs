namespace AIBabaG.Web.Models;

public class CosmicSnapshot
{
    public int Id { get; set; }
    public int UserProfileId { get; set; }
    public string EnergyMode { get; set; } = string.Empty;
    public string EnergyLine { get; set; } = string.Empty;
    public string SpiritAnimal { get; set; } = string.Empty;
    public string SpiritLine { get; set; } = string.Empty;
    public string LocationCity { get; set; } = "Unknown";
    public string LocationCountry { get; set; } = "Unknown";
    public string HoroscopeSummary { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public UserProfile? UserProfile { get; set; }
}
