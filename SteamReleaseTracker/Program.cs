using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using SteamReleaseTracker.Repositories;
using SteamReleaseTracker.Services;
using SteamReleaseTracker.Clients;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// MongoDB
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("MongoDB") ?? "mongodb://localhost:27017";
    var client = new MongoClient(connectionString);
    
    // Проверка подключения
    try
    {
        var database = client.GetDatabase("admin");
        database.RunCommand<BsonDocument>(new BsonDocument("ping", 1));
        Console.WriteLine("MongoDB connection successful");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"MongoDB connection failed: {ex.Message}");
    }
    
    return client;
});

builder.Services.AddScoped<IGameRepository, GameRepository>();
builder.Services.AddScoped<IGameSnapshotRepository, GameSnapshotRepository>();

// ClickHouse
builder.Services.AddScoped<IAnalyticsRepository, ClickHouseAnalyticsRepository>();

// Business Services
builder.Services.AddScoped<IGameService, GameService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

// HTTP Client for SteamParser
builder.Services.AddHttpClient<ISteamParserClient, SteamParserClient>(client =>
{
    var baseUrl = builder.Configuration["SteamParser:BaseUrl"] ?? "http://steam-parser:8081";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.MapGet("/health", async (IGameRepository gameRepo, IAnalyticsRepository analyticsRepo) =>
{
    try
    {
        var games = await gameRepo.GetAllAsync();
        var analyticsAvailable = await analyticsRepo.TestConnectionAsync();
        
        return Results.Ok(new
        {
            status = "Healthy",
            gamesCount = games.Count,
            analyticsAvailable = analyticsAvailable,
            timestamp = DateTime.UtcNow
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Unhealthy: {ex.Message}");
    }
});

app.MapControllers();
app.Run();