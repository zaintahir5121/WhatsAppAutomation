namespace AiBabaG.Models;

public class FamousPerson
{
    public int Id { get; set; }

    public int BirthMonth { get; set; }
    public int BirthDay { get; set; }
    public int BirthYear { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public string? WikipediaUrl { get; set; }

    /// <summary>UTC time this entry was cached from Wikipedia.</summary>
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
}
