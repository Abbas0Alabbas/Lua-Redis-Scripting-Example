using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace Lua_Redis_Scripting_Example.News;

public static class NewsEndpoints
{
    public static IEndpointRouteBuilder MapNewsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/news")
            .WithTags("News");

        group.MapGet("/", GetAllNews)
            .WithName("GetAllNews")
            .WithDescription("Get all news articles with view counts");

        group.MapGet("/{id:int}", GetNewsById)
            .WithName("GetNewsById")
            .WithDescription("Get a news article by ID with view count (also increments the view count)");

        return app;
    }

    private static async Task<IResult> GetAllNews(
        NewsDbContext dbContext,
        IConnectionMultiplexer redis)
    {
        var newsEntities = await dbContext.News
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        var db = redis.GetDatabase();

        var result = new List<NewsDetailsDto>();
        foreach (var news in newsEntities)
        {
            var viewCount = await GetViewCountAsync(db, news.Id);
            result.Add(new NewsDetailsDto
            {
                Id = news.Id,
                Title = news.Title,
                Content = news.Content,
                ImageUrl = news.ImageUrl,
                CreatedAt = news.CreatedAt,
                ViewsCount = viewCount
            });
        }

        return Results.Ok(result);
    }

    private static async Task<IResult> GetNewsById(
        int id,
        NewsDbContext dbContext,
        IConnectionMultiplexer redis,
        IViewCountQueue viewCountQueue)
    {
        var news = await dbContext.News.FindAsync(id);

        if (news is null)
        {
            return Results.NotFound(new { message = $"News with ID {id} not found" });
        }

        // Queue the view count increment to be processed by the hosted service
        await viewCountQueue.QueueViewIncrementAsync(id);

        var db = redis.GetDatabase();
        var viewCount = await GetViewCountAsync(db, id);

        var result = new NewsDetailsDto
        {
            Id = news.Id,
            Title = news.Title,
            Content = news.Content,
            ImageUrl = news.ImageUrl,
            CreatedAt = news.CreatedAt,
            ViewsCount = viewCount
        };

        return Results.Ok(result);
    }

    private static async Task<long> GetViewCountAsync(IDatabase db, int newsId)
    {
        var key = ViewCountUpdateService.GetViewCountKey(newsId);
        var value = await db.StringGetAsync(key);
        return value.HasValue ? (long)value : 0;
    }
}

