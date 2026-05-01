namespace AIBabaG.Web.Models;

public class UserProfile
{
    public int Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = "Cosmic Explorer";
    public DateTime? DateOfBirth { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CosmicSnapshot> Snapshots { get; set; } = new List<CosmicSnapshot>();
}
