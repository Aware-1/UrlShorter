using Microsoft.EntityFrameworkCore;

namespace ShorterUrl.Api.Infrastructure.Persistence;

public sealed class ShortUrlDbContext(DbContextOptions<ShortUrlDbContext> options) : DbContext(options)
{
    public DbSet<ShortUrlEntity> ShortUrls => Set<ShortUrlEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShortUrlEntity>(entity =>
        {
            entity.Property(e => e.Code)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(e => e.OriginalUrl)
                .IsRequired()
                .HasMaxLength(2048);

            entity.Property(e => e.CreatedAt)
                .IsRequired();
        });
    }
}
