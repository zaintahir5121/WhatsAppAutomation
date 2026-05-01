using System.ComponentModel.DataAnnotations;

namespace AiBabaG.Models;

public class UserProfile
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateTime BirthDate { get; set; }

    public TimeSpan? BirthTime { get; set; }

    [StringLength(80)]
    public string? BirthPlace { get; set; }

    [StringLength(10)]
    public string? Gender { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime LastVisitAt { get; set; } = DateTime.UtcNow;

    public int VisitStreak { get; set; } = 1;

    public int TotalChats { get; set; }

    public List<ChatMessage> Messages { get; set; } = new();
}
