using Microsoft.EntityFrameworkCore;
using SmartCrop.Domain.Entities;

namespace SmartCrop.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<StudentPhoto> StudentPhotos => Set<StudentPhoto>();
    public DbSet<ProcessingLog> ProcessingLogs => Set<ProcessingLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(255).IsRequired();
            e.Property(x => x.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<StudentPhoto>(e =>
        {
            e.HasKey(x => x.Id);
            
            e.HasOne(x => x.User)
             .WithMany(u => u.Photos)
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.StudentId).HasMaxLength(50);
            e.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.OutputFileName).HasMaxLength(255);
            e.Property(x => x.DetectionStatus).HasConversion<string>().HasMaxLength(50);

            e.HasMany(x => x.Logs)
             .WithOne(x => x.Photo)
             .HasForeignKey(x => x.PhotoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProcessingLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Step).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired();
            e.Property(x => x.Message).HasMaxLength(500);
        });
    }
}
