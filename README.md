# News API with Redis Lua Scripting

A .NET 10 Web API demonstrating **Redis Lua scripting for atomic operations** and the **Producer-Consumer pattern** using `System.Threading.Channels`.

## What This Project Demonstrates

### 1. Redis Lua Scripting for Atomic Operations

Redis Lua scripts execute atomically - no other Redis commands can run while a script is executing. This is crucial for operations that require read-modify-write semantics.

**The Problem:**
```
Thread A: GET views → 100
Thread B: GET views → 100
Thread A: SET views → 101
Thread B: SET views → 101  ❌ Lost update!
```

**The Solution - Lua Script:**
```lua
local current = redis.call('GET', @key)
local newCount = 0
if current == false then
    newCount = 1
else
    newCount = tonumber(current) + 1
end
redis.call('SET', @key, newCount)
return newCount
```

This script runs atomically in Redis, ensuring no race conditions occur when incrementing view counts.

### 2. Producer-Consumer Pattern

The API uses a **producer-consumer pattern** to decouple the HTTP request handling from the view count processing:

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────────────┐
│   API Request   │────▶│  Channel Queue  │────▶│  Background Service     │
│   (Producer)    │     │  (Buffer)       │     │  (Consumer)             │
└─────────────────┘     └─────────────────┘     └─────────────────────────┘
     HTTP GET                Bounded              Processes items and
     /api/news/1             Channel              executes Lua script
```

**Benefits:**
- **Non-blocking API responses** - The API doesn't wait for Redis operations
- **Backpressure handling** - Bounded channel prevents memory exhaustion
- **Resilience** - Failures in view counting don't affect API responses
- **Scalability** - Easy to scale consumers independently

## Architecture

```
┌────────────────────────────────────────────────────────────────┐
│                        ASP.NET Core API                        │
├────────────────────────────────────────────────────────────────┤
│                                                                │
│  ┌──────────────────┐    ┌──────────────────────────────────┐ │
│  │  NewsEndpoints   │    │     ViewCountUpdateService       │ │
│  │                  │    │     (BackgroundService)          │ │
│  │  GET /api/news   │    │                                  │ │
│  │  GET /api/news/1 │───▶│  Consumes from Channel           │ │
│  │                  │    │  Executes Lua Script in Redis    │ │
│  └────────┬─────────┘    └──────────────┬───────────────────┘ │
│           │                             │                      │
│           ▼                             ▼                      │
│  ┌──────────────────┐           ┌──────────────────┐          │
│  │   PostgreSQL     │           │      Redis       │          │
│  │   (News Data)    │           │   (View Counts)  │          │
│  └──────────────────┘           └──────────────────┘          │
│                                                                │
└────────────────────────────────────────────────────────────────┘
```

## Project Structure

```
├── News/
│   ├── NewsEntity.cs           # Entity and DTO definitions
│   ├── NewsDbContext.cs        # EF Core DbContext for PostgreSQL
│   ├── NewsEndpoints.cs        # Minimal API endpoints
│   ├── ViewCountQueue.cs       # Channel-based producer-consumer queue
│   └── ViewCountUpdateService.cs # Background service with Lua script
├── Program.cs                  # Application configuration
├── appsettings.json            # Connection strings
├── Dockerfile                  # Container build
└── docker-compose.yml          # Full stack orchestration
```

## Getting Started

### Prerequisites

- .NET 10 SDK
- Docker & Docker Compose (for dependencies)

### Run with Docker Compose

```bash
# Start PostgreSQL, Redis, and the API
docker-compose up -d

# API available at http://localhost:5000
```

### Run Locally (with Docker dependencies)

```bash
# Start only PostgreSQL and Redis
docker-compose up -d postgres redis

# Run the API with hot reload
dotnet watch run
```

### API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/news` | Get all news with view counts |
| GET | `/api/news/{id}` | Get news by ID (increments view count) |
| GET | `/swagger` | Swagger UI documentation |
| GET | `/scalar/v1` | Scalar API documentation |

## Key Code Snippets

### ViewCountQueue (Producer-Consumer Channel)

```csharp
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
        => await _channel.Writer.WriteAsync(newsId);

    public async ValueTask<int> DequeueAsync(CancellationToken ct)
        => await _channel.Reader.ReadAsync(ct);
}
```

### Lua Script Execution

```csharp
private const string IncrementViewCountScript = @"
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

// Execute atomically
var result = await db.ScriptEvaluateAsync(
    _preparedScript, 
    new { key = (RedisKey)key }
);
```

## Why Lua Scripts in Redis?

| Approach | Atomic? | Network Roundtrips | Race Condition Safe? |
|----------|---------|-------------------|---------------------|
| GET + SET | ❌ No | 2 | ❌ No |
| INCR | ✅ Yes | 1 | ✅ Yes |
| Lua Script | ✅ Yes | 1 | ✅ Yes |

Lua scripts allow **complex atomic operations** that single commands like `INCR` cannot achieve (e.g., conditional logic, multiple keys, custom business rules).

## Technologies

- **.NET 10** - Web API framework
- **PostgreSQL** - News article storage
- **Redis** - View count storage with Lua scripting
- **StackExchange.Redis** - Redis client for .NET
- **EF Core** - ORM for PostgreSQL
- **System.Threading.Channels** - Producer-consumer pattern

