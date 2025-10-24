using SteamParser.Middleware;
using SteamParser.Models;
using SteamParser.Services;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Logging.AddConsole();

// Config
builder.Services.Configure<SteamParserConfig>(builder.Configuration.GetSection("SteamParser"));

// Dependency Injection
builder.Services.AddScoped<IParserService, ParserService>();
//builder.Services.Configure<SteamOptions>(builder.Configuration.GetSection("SteamOptions"));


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

app.Urls.Add("http://*:8081");

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.MapControllers();

app.Run();