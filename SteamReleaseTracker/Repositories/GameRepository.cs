using MongoDB.Driver;
using SteamReleaseTracker.Models;

namespace SteamReleaseTracker.Repositories;

public interface IGameRepository
{
    Task<List<Game>> GetAllAsync();
    Task<List<Game>> GetByMonthAsync(int year, int month);
    Task<(List<Game> Games, long TotalCount)> GetByFilterAsync(
        string? month = null, 
        string? platform = null, 
        string? tag = null,
        int page = 1, 
        int pageSize = 50);
    Task<Game?> GetBySteamAppIdAsync(string steamAppId);
    Task CreateAsync(Game game);
    Task UpdateAsync(Game game);
    Task<bool> ExistsAsync(string steamAppId);
    Task<long> GetCountAsync(FilterDefinition<Game>? filter = null);
}

public class GameRepository : IGameRepository
{
    private readonly IMongoCollection<Game> _collection;

    public GameRepository(IMongoClient mongoClient)
    {
        var database = mongoClient.GetDatabase("SteamReleases");
        _collection = database.GetCollection<Game>("Games");
        
        // Создание индексов для оптимизации запросов
        CreateIndexes();
    }
    private void CreateIndexes()
    {
        try
        {
            // Индекс для фильтрации по дате релиза
            var releaseDateIndex = Builders<Game>.IndexKeys.Ascending(g => g.ReleaseDate);
            _collection.Indexes.CreateOne(new CreateIndexModel<Game>(releaseDateIndex));

            // Индекс для фильтрации по платформам
            var platformsIndex = Builders<Game>.IndexKeys.Ascending(g => g.Platforms);
            _collection.Indexes.CreateOne(new CreateIndexModel<Game>(platformsIndex));

            // Индекс для фильтрации по тегам
            var tagsIndex = Builders<Game>.IndexKeys.Ascending(g => g.Tags);
            _collection.Indexes.CreateOne(new CreateIndexModel<Game>(tagsIndex));

            // отдельные составные индексы
            var datePlatformsIndex = Builders<Game>.IndexKeys
                .Ascending(g => g.ReleaseDate)
                .Ascending(g => g.Platforms);
            _collection.Indexes.CreateOne(new CreateIndexModel<Game>(datePlatformsIndex));

            var dateTagsIndex = Builders<Game>.IndexKeys
                .Ascending(g => g.ReleaseDate)
                .Ascending(g => g.Tags);
            _collection.Indexes.CreateOne(new CreateIndexModel<Game>(dateTagsIndex));
        }
        catch (Exception ex)
        {
            // Лог ошибки, но не падаем
            Console.WriteLine($"Warning: Failed to create some indexes: {ex.Message}");
        }
    }

    public async Task<List<Game>> GetAllAsync() =>
        await _collection.Find(_ => true).ToListAsync();

    public async Task<List<Game>> GetByMonthAsync(int year, int month)
    {
        var startDate = new DateTime(year, month, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);
        
        return await _collection
            .Find(g => g.ReleaseDate >= startDate && g.ReleaseDate <= endDate)
            .ToListAsync();
    }

    public async Task<(List<Game> Games, long TotalCount)> GetByFilterAsync(
        string? month = null, 
        string? platform = null, 
        string? tag = null,
        int page = 1, 
        int pageSize = 50)
    {
        var filterBuilder = Builders<Game>.Filter;
        var filter = filterBuilder.Empty;
        
        // Фильтрация по месяцу
        if (!string.IsNullOrEmpty(month) && DateTime.TryParse(month + "-01", out var monthDate))
        {
            var startDate = new DateTime(monthDate.Year, monthDate.Month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);
            filter &= filterBuilder.Gte(g => g.ReleaseDate, startDate) & 
                     filterBuilder.Lte(g => g.ReleaseDate, endDate);
        }
        
        // Фильтрация по платформе
        if (!string.IsNullOrEmpty(platform))
            filter &= filterBuilder.AnyEq(g => g.Platforms, platform);
        
        // Фильтрация по тегу
        if (!string.IsNullOrEmpty(tag))
            filter &= filterBuilder.AnyEq(g => g.Tags, tag);

        // общее количество для пагинации
        var totalCount = await _collection.CountDocumentsAsync(filter);
        
        // пагинация на уровне базы данных
        var games = await _collection
            .Find(filter)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();

        return (games, totalCount);
    }

    public async Task<Game?> GetBySteamAppIdAsync(string steamAppId) =>
        await _collection.Find(g => g.SteamAppId == steamAppId).FirstOrDefaultAsync();

    public async Task CreateAsync(Game game) =>
        await _collection.InsertOneAsync(game);

    public async Task UpdateAsync(Game game) =>
        await _collection.ReplaceOneAsync(g => g.Id == game.Id, game);

    public async Task<bool> ExistsAsync(string steamAppId) =>
        await _collection.Find(g => g.SteamAppId == steamAppId).AnyAsync();

    public async Task<long> GetCountAsync(FilterDefinition<Game>? filter = null)
    {
        filter ??= Builders<Game>.Filter.Empty;
        return await _collection.CountDocumentsAsync(filter);
    }
}