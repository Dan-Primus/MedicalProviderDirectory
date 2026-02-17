using Microsoft.EntityFrameworkCore;
using MedicalProviderDirectory.Core.Models;

namespace MedicalProviderDirectory.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<ImagePrompt> ImagePrompts => Set<ImagePrompt>();
    public DbSet<ProviderImage> ProviderImages => Set<ProviderImage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- User ---
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        // --- Provider ---
        modelBuilder.Entity<Provider>(e =>
        {
            e.HasIndex(p => p.Npi).IsUnique();
            e.HasIndex(p => p.SpecialtyGroup);
            e.HasIndex(p => p.State);
            e.HasIndex(p => p.City);
            e.HasIndex(p => p.Status);

            // Full-text search index is created via raw SQL migration
        });

        // --- Specialty ---
        modelBuilder.Entity<Specialty>(e =>
        {
            e.HasIndex(s => s.Key).IsUnique();
        });

        // --- ImagePrompt ---
        modelBuilder.Entity<ImagePrompt>(e =>
        {
            e.HasIndex(ip => ip.Npi);
            e.HasIndex(ip => ip.Status);

            e.HasOne(ip => ip.Provider)
                .WithMany(p => p.ImagePrompts)
                .HasForeignKey(ip => ip.Npi)
                .HasPrincipalKey(p => p.Npi)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ip => ip.Reviewer)
                .WithMany()
                .HasForeignKey(ip => ip.ReviewedBy)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // --- ProviderImage ---
        modelBuilder.Entity<ProviderImage>(e =>
        {
            e.HasIndex(pi => pi.Npi);
            e.HasIndex(pi => pi.Status);

            e.HasOne(pi => pi.Provider)
                .WithMany(p => p.ProviderImages)
                .HasForeignKey(pi => pi.Npi)
                .HasPrincipalKey(p => p.Npi)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(pi => pi.Reviewer)
                .WithMany()
                .HasForeignKey(pi => pi.ReviewedBy)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // --- AuditLog ---
        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasIndex(a => a.UserId);
            e.HasIndex(a => a.Action);

            e.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // --- Setting ---
        modelBuilder.Entity<Setting>(e =>
        {
            e.HasKey(s => s.Key);
        });
    }

    /// <summary>
    /// Auto-update UpdatedAt on save.
    /// </summary>
    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.Entity is Provider p) p.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is User u) u.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is ImagePrompt ip) ip.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is ProviderImage pi) pi.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is Setting s) s.UpdatedAt = DateTime.UtcNow;
        }
    }
}
