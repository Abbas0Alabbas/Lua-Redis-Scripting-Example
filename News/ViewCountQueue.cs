using System.Threading.Channels;

namespace Lua_Redis_Scripting_Example.News;

public interface IViewCountQueue
{
    ValueTask QueueViewIncrementAsync(int newsId);
    ValueTask<int> DequeueAsync(CancellationToken cancellationToken);
}

public class ViewCountQueue : IViewCountQueue
{
    private readonly Channel<int> _channel;

    public ViewCountQueue()
    {
        var options = new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        };
        _channel = Channel.CreateBounded<int>(options);
    }

    public async ValueTask QueueViewIncrementAsync(int newsId)
    {
        await _channel.Writer.WriteAsync(newsId);
    }

    public async ValueTask<int> DequeueAsync(CancellationToken cancellationToken)
    {
        return await _channel.Reader.ReadAsync(cancellationToken);
    }
}

