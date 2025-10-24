using MongoDB.Driver;
using SteamReleaseTracker.Models;

namespace SteamReleaseTracker.Repositories;

public interface IGameSnapshotRepository
{
    Task CreateAsync(GameSnapshot snapshot);
    Task<List<GameSnapshot>> GetByDateRangeAsync(DateTime start, DateTime end);
    Task<List<GameSnapshot>> GetByGameIdAsync(string gameId);
    Task<bool> ExistsForDateAsync(DateTime date);
}

public class GameSnapshotRepository : IGameSnapshotRepository
{
    private readonly IMongoCollection<GameSnapshot> _collection;

    public GameSnapshotRepository(IMongoClient mongoClient)
    {
        var database = mongoClient.GetDatabase("SteamReleases");
        _collection = database.GetCollection<GameSnapshot>("Snapshots");
    }

    public async Task CreateAsync(GameSnapshot snapshot) =>
        await _collection.InsertOneAsync(snapshot);

    public async Task<List<GameSnapshot>> GetByDateRangeAsync(DateTime start, DateTime end) =>
        await _collection.Find(s => s.SnapshotDate >= start && s.SnapshotDate <= end).ToListAsync();

    public async Task<List<GameSnapshot>> GetByGameIdAsync(string gameId) =>
        await _collection.Find(s => s.GameId == gameId).ToListAsync();

    public async Task<bool> ExistsForDateAsync(DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        return await _collection.Find(s => s.SnapshotDate >= start && s.SnapshotDate < end).AnyAsync();
    }
}