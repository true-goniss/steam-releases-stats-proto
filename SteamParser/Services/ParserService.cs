using Microsoft.Extensions.Options;
using SteamParser.Models;
using System.Text.Json;
using System.IO;
using System.Threading.Tasks;

using static AppInfoMgr;
using static GameReleaseInfoMgr;

namespace SteamParser.Services;

public interface IParserService
{
    Task<ParseResult> ParseGamesAsync(ParseRequest request);
    Task<ParseResult> ParseGamesByMonthAsync(int year, int month, string? platform = null, string? tag = null);
    
    Task<SyncResult> StartSyncAsync();
    Task<SyncResult> StopSyncAsync();
    SyncStatus GetSyncStatus();
}

public class ParserService : IParserService
{
    private readonly ILogger<ParserService> _logger;
    private readonly SteamParserConfig _config;
    private readonly string _cacheFolderPath;


    // Sync
    private CancellationTokenSource _syncCts;
    private Task _syncTask;
    private bool _isSyncing = false;

    public ParserService(
        IOptions<SteamParserConfig> config, 
        ILogger<ParserService> logger
    )
    {
        _logger = logger;
        _config = config.Value;

        _cacheFolderPath = Path.Combine(Directory.GetCurrentDirectory(), "cache");
    }

    public async Task<SyncResult> StartSyncAsync()
    {
        if (_isSyncing)
        {
            return new SyncResult { Success = false, Message = "Sync is already running" };
        }

        _isSyncing = true;
        _syncCts = new CancellationTokenSource();

        _syncTask = Task.Run(async () => await SyncProcess(_syncCts.Token));

        return new SyncResult { Success = true, Message = "Sync started successfully" };
    }

    public async Task<SyncResult> StopSyncAsync()
    {
        if (!_isSyncing)
        {
            return new SyncResult { Success = false, Message = "Sync is not running" };
        }

        _logger.LogInformation("Stopping sync process...");
        
        // Отмена операции
        _syncCts.Cancel();
        
        try
        {
            // Ожидание завершения с таймаутом
            await _syncTask.WaitAsync(TimeSpan.FromSeconds(30));
            _logger.LogInformation("Sync stopped successfully");
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Sync was cancelled as requested");
        }
        catch (TimeoutException)
        {
            _logger.LogWarning("Sync stop timed out - process may still be running");
            return new SyncResult { Success = false, Message = "Sync stop timed out" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while stopping sync");
            return new SyncResult { Success = false, Message = $"Error stopping sync: {ex.Message}" };
        }
        finally
        {
            _isSyncing = false;
            _syncCts?.Dispose();
            _syncCts = null;
        }

        return new SyncResult { Success = true, Message = "Sync stopped successfully" };
    }

    public SyncStatus GetSyncStatus()
    {
        return new SyncStatus { IsRunning = _isSyncing };
    }

    private async Task SyncProcess(CancellationToken cancellationToken)
    {
        var steamDbReleases = GetSteamDbData(
            System.IO.Path.Combine(_cacheFolderPath, "steamdb_2025/"),
            new SteamDbInfoParser(), 
            2025
        );

        SteamAppInfoParser parser = new SteamAppInfoParser();
        int total = steamDbReleases.Count;
        int processed = 0;
        int successCount = 0;
        int errorCount = 0;

        _logger.LogInformation("Starting sync for {Total} games", total);

        foreach (var relInfo in steamDbReleases)
        {
            // Проверка отмены в начале каждой итерации
            cancellationToken.ThrowIfCancellationRequested();

            string appid = relInfo.AppId;

            try
            {
                // Передаем cancellationToken в UpdateSteamInfo
                bool updateSuccess = await AppInfoMgr.UpdateSteamInfo(parser, _cacheFolderPath, appid, cancellationToken);
                
                // Проверка отмены после долгой операции
                cancellationToken.ThrowIfCancellationRequested();

                if (updateSuccess)
                {
                    successCount++;
                    _logger.LogDebug("Successfully updated appid {AppId}", appid);
                }
                else
                {
                    errorCount++;
                    _logger.LogWarning("Failed to update appid {AppId}", appid);
                }

                processed++;
                
                if (processed % 10 == 0)
                {
                    _logger.LogInformation("Sync progress: {Processed}/{Total}, Success: {SuccessCount}, Errors: {ErrorCount}", 
                        processed, total, successCount, errorCount);
                }

                // Задержка с проверкой отмены
                await Task.Delay(5200, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Sync operation cancelled during appid {AppId}", appid);
                break;
            }
            catch (Exception ex)
            {
                errorCount++;
                _logger.LogError(ex, "Error updating appid {AppId}", appid);
                
                // Проверка отмены после ошибки
                if (cancellationToken.IsCancellationRequested)
                    break;
            }
        }

        _isSyncing = false;
        _logger.LogInformation("Sync completed. Processed: {Processed}, Success: {SuccessCount}, Errors: {ErrorCount}", 
            processed, successCount, errorCount);
    }

    public async Task<ParseResult> ParseGamesAsync(ParseRequest request)
    {
        // var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_config.TimeoutSeconds));
        //         if (cts.Token.IsCancellationRequested) break;
        //         await Task.Delay(_config.DelayBetweenRequestsMs, cts.Token);

        int year = 2025; // yes, hardcoded
        int month = 1;
        
        DateTime startTime = new DateTime(year, month, 1);

        List<GameReleaseInfo> steamDbReleases = GetSteamDbData(
            System.IO.Path.Combine(_cacheFolderPath, "steamdb_2025/"),
            new SteamDbInfoParser(), 
            2025
        );

        SteamAppInfoParser parser = new SteamAppInfoParser();
        List<GameData> games = new List<GameData>();
        int totalProcessed = 0;
        int successCount = 0;
        int errorCount = 0;

        foreach (GameReleaseInfo relInfo in steamDbReleases)
        {
            string appid = relInfo.AppId;

            string detailsCachePath = System.IO.Path.Combine(_cacheFolderPath, "appdetails", appid + ".json");

            (bool Success, SteamAppInfo info) = await GetSteamAppInfo(parser, detailsCachePath, appid);
            

            if (Success)
            {
                Console.WriteLine($"[Parser] Got appinfo={info.Name} Success={Success} file={detailsCachePath}");

                GameData gameData = new GameData
                {
                    SteamAppId = appid,
                    Name = info.Name,
                    ReleaseDate = info.ReleaseDate,
                    StoreUrl = info.StoreUrl,
                    ImageUrl = info.ImageUrl,
                    ShortDescription = info.ShortDescription,
                    FollowersCount = relInfo.Followers,
                    DataCollectedAt = info.DataCollectedAt,
                    Tags = info.Tags,
                    Platforms = info.Platforms,
                    Source = DataSource.Cache
                };

                games.Add(gameData);
                successCount++;
            }
            else {
                Console.WriteLine($"[Parser] Success={Success} file={appid}");
                errorCount++;
            }

            totalProcessed++;
        }

        ParseResult res = new ParseResult
        {
            Games = games,
            TotalProcessed = totalProcessed,
            SuccessCount = successCount,
            ErrorCount = errorCount,
            Duration = DateTime.UtcNow - startTime
        };

        Console.WriteLine($"[Parser] ParseResult: games.Count()={games.Count()} SuccessCount={successCount}");

        return res;
    }

    public async Task<ParseResult> ParseGamesByMonthAsync(int year, int month, string? platform = null, string? tag = null)
    {
        if(year != 2025){
            return new ParseResult();
        }

        DateTime startTime = new DateTime(year, month, 1);

        List<GameReleaseInfo> steamDbReleases = GetSteamDbData(
            System.IO.Path.Combine(_cacheFolderPath, "steamdb_2025/"),
            new SteamDbInfoParser(), 
            year
        );

        // Фильтрация по месяцу
        steamDbReleases = steamDbReleases.Where(r => 
            r.ReleaseDate.HasValue && 
            r.ReleaseDate.Value.Year == year && 
            r.ReleaseDate.Value.Month == month
        ).ToList();

        SteamAppInfoParser parser = new SteamAppInfoParser();
        List<GameData> games = new List<GameData>();
        int totalProcessed = 0;
        int successCount = 0;
        int errorCount = 0;

        var dateNow = DateTime.UtcNow;
        var startDate = dateNow.AddMonths(-1).AddDays(-1);
        var endDate = dateNow.AddMonths(1).AddDays(-1);

        foreach (GameReleaseInfo relInfo in steamDbReleases)
        {
            string appid = relInfo.AppId;

            string detailsCachePath = System.IO.Path.Combine(_cacheFolderPath, "appdetails", appid + ".json");

            (bool Success, SteamAppInfo info) = await GetSteamAppInfo(parser, detailsCachePath, appid);

            if (Success)
            {
                GameData gameData = new GameData
                {
                    SteamAppId = appid,
                    Name = info.Name,
                    ReleaseDate = info.ReleaseDate,
                    StoreUrl = info.StoreUrl,
                    ImageUrl = info.ImageUrl,
                    ShortDescription = info.ShortDescription,
                    FollowersCount = relInfo.Followers,
                    DataCollectedAt = info.DataCollectedAt,
                    Tags = info.Tags,
                    Platforms = info.Platforms,
                    Source = DataSource.Cache
                };

                games.Add(gameData);
                successCount++;
            }
            else {
                errorCount++;
            }

            totalProcessed++;
        }

        // Фильтрация по платформе (если указана)
        if (!string.IsNullOrWhiteSpace(platform))
        {
            string platformFilter = platform.Trim();
            games = games.Where(g => 
                g.Platforms != null && 
                g.Platforms.Any(p => 
                    !string.IsNullOrEmpty(p) && 
                    p.Trim().Equals(platformFilter, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }

        // Фильтрация по тегу (если указан)
        if (!string.IsNullOrWhiteSpace(tag))
        {
            string tagFilter = tag.Trim();
            games = games.Where(g => 
                g.Tags != null && 
                g.Tags.Any(t => 
                    !string.IsNullOrEmpty(t) && 
                    t.Trim().Equals(tagFilter, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }

        return new ParseResult
        {
            Games = games,
            TotalProcessed = totalProcessed,
            SuccessCount = successCount,
            ErrorCount = errorCount,
            Duration = endDate - startTime
        };
    }
}