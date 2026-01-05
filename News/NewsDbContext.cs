using Microsoft.EntityFrameworkCore;

namespace Lua_Redis_Scripting_Example.News;

public class NewsDbContext : DbContext
{
    public NewsDbContext(DbContextOptions<NewsDbContext> options) : base(options)
    {
    }

    public DbSet<NewsEntity> News => Set<NewsEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NewsEntity>(entity =>
        {
            entity.ToTable("news");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(500).IsRequired();
            entity.Property(e => e.Content).HasColumnName("content").IsRequired();
            entity.Property(e => e.ImageUrl).HasColumnName("image_url").HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        });

        // Seed some sample data
        modelBuilder.Entity<NewsEntity>().HasData(
            new NewsEntity
            {
                Id = 1,
                Title = "Breaking: New Technology Revolutionizes Industry",
                Content = "A groundbreaking new technology has emerged that promises to transform the way we interact with digital systems. Experts predict widespread adoption within the next few years.",
                ImageUrl = "https://example.com/images/tech-news.jpg",
                CreatedAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)
            },
            new NewsEntity
            {
                Id = 2,
                Title = "Global Summit Addresses Climate Change",
                Content = "World leaders gathered this week to discuss urgent climate action measures. The summit resulted in new commitments to reduce carbon emissions by 50% before 2030.",
                ImageUrl = "https://example.com/images/climate-summit.jpg",
                CreatedAt = new DateTime(2026, 1, 2, 14, 30, 0, DateTimeKind.Utc)
            },
            new NewsEntity
            {
                Id = 3,
                Title = "Sports Championship Finals Set New Records",
                Content = "This year's championship finals attracted record-breaking viewership, with millions tuning in worldwide. The thrilling match ended in a historic victory for the underdog team.",
                ImageUrl = "https://example.com/images/sports-finals.jpg",
                CreatedAt = new DateTime(2026, 1, 3, 18, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}

