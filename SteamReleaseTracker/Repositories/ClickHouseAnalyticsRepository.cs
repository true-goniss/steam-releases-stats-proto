using ClickHouse.Client.ADO;
using ClickHouse.Client.Copy;
using SteamReleaseTracker.Models.DTOs;
using System.Data.Common;
using System.Data;

namespace SteamReleaseTracker.Repositories;

public interface IAnalyticsRepository
{
    Task<bool> TestConnectionAsync();
    Task StoreGenreAnalyticsAsync(List<GenreAnalytics> analytics, DateTime snapshotDate);
    Task StoreDynamicsAsync(List<DynamicsResponse> dynamics, DateTime snapshotDate);
    Task<List<GenreAnalytics>> GetHistoricalGenreAnalyticsAsync(DateTime date);
    Task<List<DynamicsResponse>> GetHistoricalDynamicsAsync(int months);
}

public class ClickHouseAnalyticsRepository : IAnalyticsRepository
{
    private readonly string _connectionString;
    private readonly ILogger<ClickHouseAnalyticsRepository> _logger;

    public ClickHouseAnalyticsRepository(IConfiguration configuration, ILogger<ClickHouseAnalyticsRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("ClickHouse") 
            ?? "Host=clickhouse;Port=8123;Database=SteamAnalytics;Username=default;Password=";
        _logger = logger;
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            using var connection = new ClickHouseConnection(_connectionString);
            await connection.OpenAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ClickHouse connection test failed");
            return false;
        }
    }

    public async Task StoreGenreAnalyticsAsync(List<GenreAnalytics> analytics, DateTime snapshotDate)
    {
        if (!analytics.Any())
        {
            _logger.LogWarning("No genre analytics data to store");
            return;
        }

        try
        {
            using var connection = new ClickHouseConnection(_connectionString);
            await connection.OpenAsync();

            await CreateGenreAnalyticsTableAsync(connection);

            // bulk copy для эффективной вставки
            using var bulkCopy = new ClickHouseBulkCopy(connection)
            {
                DestinationTableName = "genre_analytics",
                BatchSize = 100
            };

            var data = analytics.Select(a => new object[]
            {
                snapshotDate.Date,  // ← Исправлено: передаем DateTime, а не строку
                a.Genre,
                a.Games,
                a.AvgFollowers
            }).ToList();

            await bulkCopy.WriteToServerAsync(data);
            
            _logger.LogInformation("Stored {Count} genre analytics records", analytics.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store genre analytics in ClickHouse");
            throw;
        }
    }

    public async Task StoreDynamicsAsync(List<DynamicsResponse> dynamics, DateTime snapshotDate)
    {
        if (!dynamics.Any())
        {
            _logger.LogWarning("No dynamics data to store");
            return;
        }

        try
        {
            using var connection = new ClickHouseConnection(_connectionString);
            await connection.OpenAsync();

            await CreateGenreDynamicsTableAsync(connection);

            var data = new List<object[]>();
            foreach (var monthData in dynamics)
            {
                foreach (var genre in monthData.Genres)
                {
                    data.Add(new object[]
                    {
                        snapshotDate.Date,
                        monthData.Month,
                        genre.Genre,
                        genre.Games,
                        genre.AvgFollowers
                    });
                }
            }

            if (data.Any())
            {
                using var bulkCopy = new ClickHouseBulkCopy(connection)
                {
                    DestinationTableName = "genre_dynamics",
                    BatchSize = 100
                };

                await bulkCopy.WriteToServerAsync(data);
                _logger.LogInformation("Stored dynamics records for {Count} months", dynamics.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store genre dynamics in ClickHouse");
            throw;
        }
    }

    public async Task<List<GenreAnalytics>> GetHistoricalGenreAnalyticsAsync(DateTime date)
    {
        try
        {
            using var connection = new ClickHouseConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"
                SELECT genre, games, avg_followers
                FROM genre_analytics
                WHERE snapshot_date = @date
                ORDER BY games DESC";

            using var command = connection.CreateCommand();
            command.CommandText = query;
            
            var dateParam = command.CreateParameter();
            dateParam.ParameterName = "date";
            dateParam.DbType = DbType.Date;
            dateParam.Value = date.Date;
            command.Parameters.Add(dateParam);

            using var reader = await command.ExecuteReaderAsync();
            var result = new List<GenreAnalytics>();
            
            while (await reader.ReadAsync())
            {
                result.Add(new GenreAnalytics
                {
                    Genre = reader.GetString(0),
                    Games = reader.GetInt32(1),
                    AvgFollowers = reader.GetDouble(2)
                });
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get historical genre analytics for date {Date}", date);
            return new List<GenreAnalytics>();
        }
    }

    public async Task<List<DynamicsResponse>> GetHistoricalDynamicsAsync(int months)
    {
        try
        {
            using var connection = new ClickHouseConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"
                SELECT month, genre, games, avg_followers
                FROM genre_dynamics 
                WHERE snapshot_date >= today() - INTERVAL @months MONTH
                ORDER BY month, games DESC";

            using var command = connection.CreateCommand();
            command.CommandText = query;
            
            var monthsParam = command.CreateParameter();
            monthsParam.ParameterName = "months";
            monthsParam.Value = months;
            command.Parameters.Add(monthsParam);

            using var reader = await command.ExecuteReaderAsync();
            
            var dynamicsDict = new Dictionary<string, DynamicsResponse>();
            while (await reader.ReadAsync())
            {
                var month = reader.GetString(0);
                var genre = reader.GetString(1);
                var games = reader.GetInt32(2);
                var avgFollowers = reader.GetDouble(3);

                if (!dynamicsDict.ContainsKey(month))
                {
                    dynamicsDict[month] = new DynamicsResponse
                    {
                        Month = month,
                        Genres = new List<GenreAnalytics>()
                    };
                }

                dynamicsDict[month].Genres.Add(new GenreAnalytics
                {
                    Genre = genre,
                    Games = games,
                    AvgFollowers = avgFollowers
                });
            }

            return dynamicsDict.Values.OrderBy(x => x.Month).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get historical dynamics for last {Months} months", months);
            return new List<DynamicsResponse>();
        }
    }

    private async Task CreateGenreAnalyticsTableAsync(ClickHouseConnection connection)
    {
        try
        {
            var createTableQuery = @"
                CREATE TABLE IF NOT EXISTS genre_analytics
                (
                    snapshot_date Date,
                    genre String,
                    games Int32,
                    avg_followers Float64
                )
                ENGINE = MergeTree()
                PARTITION BY toYYYYMM(snapshot_date)
                ORDER BY (snapshot_date, genre)";

            using var command = connection.CreateCommand();
            command.CommandText = createTableQuery;
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create genre analytics table in ClickHouse");
        }
    }

    private async Task CreateGenreDynamicsTableAsync(ClickHouseConnection connection)
    {
        try
        {
            var createTableQuery = @"
                CREATE TABLE IF NOT EXISTS genre_dynamics
                (
                    snapshot_date Date,
                    month String,
                    genre String,
                    games Int32,
                    avg_followers Float64
                )
                ENGINE = MergeTree()
                PARTITION BY toYYYYMM(snapshot_date)
                ORDER BY (snapshot_date, month, genre)";

            using var command = connection.CreateCommand();
            command.CommandText = createTableQuery;
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create genre dynamics table in ClickHouse");
        }
    }
}