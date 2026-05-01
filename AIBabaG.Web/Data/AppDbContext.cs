using AIBabaG.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AIBabaG.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<CosmicSnapshot> CosmicSnapshots => Set<CosmicSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Email).HasMaxLength(256);
            entity.Property(u => u.Name).HasMaxLength(128);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<CosmicSnapshot>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.EnergyMode).HasMaxLength(64);
            entity.Property(c => c.SpiritAnimal).HasMaxLength(64);
            entity.HasOne(c => c.UserProfile)
                  .WithMany(u => u.Snapshots)
                  .HasForeignKey(c => c.UserProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
