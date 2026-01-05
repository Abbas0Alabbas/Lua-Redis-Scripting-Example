using Lua_Redis_Scripting_Example.News;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new Microsoft.OpenApi.OpenApiInfo
        {
            Title = "News API",
            Version = "v1",
            Description =
                "API for managing news articles with view count tracking using Redis Lua scripting",
        }
    );
});

// Add PostgreSQL DbContext
builder.Services.AddDbContext<NewsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSQL"))
);

// Add Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!)
);

// Add ViewCount Queue (singleton for communication between API and hosted service)
builder.Services.AddSingleton<IViewCountQueue, ViewCountQueue>();

// Add Hosted Service for processing view count updates
builder.Services.AddHostedService<ViewCountUpdateService>();

var app = builder.Build();

// Ensure database is created and migrations applied
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<NewsDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "News API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

// Map News endpoints from the News folder
app.MapNewsEndpoints();

app.Run();
