namespace AiBabaG.Models;

public enum ChatRole
{
    User = 0,
    Baba = 1,
    System = 2
}

public class ChatMessage
{
    public int Id { get; set; }

    public int UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }

    public ChatRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? Intent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
