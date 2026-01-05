using StackExchange.Redis;

namespace Lua_Redis_Scripting_Example.News;

public class ViewCountUpdateService : BackgroundService
{
    private readonly IViewCountQueue _viewCountQueue;
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<ViewCountUpdateService> _logger;

    // Lua script to atomically increment the view count for a news article
    // This script:
    // 1. Gets the current view count (or 0 if not exists)
    // 2. Increments it by 1
    // 3. Returns the new count
    // Using @key syntax for StackExchange.Redis prepared scripts
    // @key gets replaced with KEYS[1] when the script is executed
    private const string IncrementViewCountScript =
        @"
        local current = redis.call('GET', @key)
        local newCount = 0
        if current == false then
            newCount = 1
        else
            newCount = tonumber(current) + 1
        end
        redis.call('SET', @key, newCount)
        return newCount
    ";

    private readonly LuaScript _preparedScript;

    public ViewCountUpdateService(
        IViewCountQueue viewCountQueue,
        IConnectionMultiplexer redis,
        ILogger<ViewCountUpdateService> logger
    )
    {
        _viewCountQueue = viewCountQueue;
        _redis = redis;
        _logger = logger;
        _preparedScript = LuaScript.Prepare(IncrementViewCountScript);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ViewCountUpdateService is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var newsId = await _viewCountQueue.DequeueAsync(stoppingToken);
                await IncrementViewCountAsync(newsId);
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing view count update");
            }
        }

        _logger.LogInformation("ViewCountUpdateService is stopping.");
    }

    private async Task IncrementViewCountAsync(int newsId)
    {
        try
        {
            var db = _redis.GetDatabase();
            var key = GetViewCountKey(newsId);

            // Execute the Lua script atomically
            var result = await db.ScriptEvaluateAsync(_preparedScript, new { key = (RedisKey)key });

            var newCount = (long)result;
            _logger.LogDebug(
                "Incremented view count for news {NewsId} to {Count}",
                newsId,
                newCount
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to increment view count for news {NewsId}", newsId);
        }
    }

    public static string GetViewCountKey(int newsId) => $"news:views:{newsId}";
}
