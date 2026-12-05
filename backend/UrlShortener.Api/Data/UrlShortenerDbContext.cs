using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Data;

public sealed class UrlShortenerDbContext(DbContextOptions<UrlShortenerDbContext> options) : DbContext(options)
{
    public DbSet<UrlMapping> UrlMappings => Set<UrlMapping>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var mapping = modelBuilder.Entity<UrlMapping>();
        mapping.ToTable("url_mappings");
        mapping.HasKey(row => row.Id);
        mapping.Property(row => row.Id).HasColumnName("id").ValueGeneratedOnAdd().HasAnnotation("Sqlite:Autoincrement", true);
        mapping.Property(row => row.LongUrl).HasColumnName("long_url").HasMaxLength(2048).IsRequired();
        mapping.Property(row => row.ShortCode).HasColumnName("short_code").HasMaxLength(10).IsRequired();
        mapping.HasIndex(row => row.ShortCode).IsUnique();
        mapping.Property(row => row.CreatedAt).HasColumnName("created_at").IsRequired();
        mapping.Property(row => row.ExpiresAt).HasColumnName("expires_at").IsRequired();
    }
}
