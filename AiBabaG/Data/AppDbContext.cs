using AiBabaG.Models;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<FamousPerson> FamousPeople => Set<FamousPerson>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<UserProfile>(e =>
        {
            e.HasIndex(x => x.BirthDate);
            e.HasMany(x => x.Messages)
             .WithOne(x => x.UserProfile!)
             .HasForeignKey(x => x.UserProfileId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ChatMessage>(e =>
        {
            e.HasIndex(x => new { x.UserProfileId, x.CreatedAt });
        });

        b.Entity<FamousPerson>(e =>
        {
            e.HasIndex(x => new { x.BirthMonth, x.BirthDay });
        });
    }
}
