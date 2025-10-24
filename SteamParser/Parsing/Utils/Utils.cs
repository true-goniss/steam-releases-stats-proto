using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

public static class Utils
{
    private static readonly Random random = new Random();
    private static readonly HttpClient httpClient = new HttpClient();

    public static async Task<(bool Success, T Result)> ExecuteWithRetry<T>(Func<Task<T>> action, int maxRetries, int minDelay, int maxDelay)
    {
        int count = 0;
        T result = default;

        do
        {
            try
            {
                result = await action();
                return (true, result);
            }
            catch (Exception e)
            { }

            count++;

            int delay = random.Next(minDelay, maxDelay);
            await Task.Delay(delay);

        } while (count < maxRetries);

        return (false, default);
    }

    public static async Task<(bool Success, byte[] Data, string ErrorMessage)> SafeReadFileAllBytesWithRetry(
        string filePath,
        int maxRetries = 3,
        int minDelay = 100,
        int maxDelay = 1000
    )
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return (false, null, "Путь к файлу не может быть пустым");

        if (!File.Exists(filePath))
            return (false, null, $"Файл не найден: {filePath}");

        try
        {
            var result = await ExecuteWithRetry<byte[]>(async () =>
            {
                try
                {
                    using (var fs = new FileStream(
                        filePath,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read,
                        bufferSize: 4096,
                        useAsync: true))
                    using (var ms = new MemoryStream())
                    {
                        await fs.CopyToAsync(ms);
                        return ms.ToArray();
                    }
                }
                catch (Exception ex) when (IsTransientError(ex))
                {
                    // Пробрасываем только временные ошибки для повторных попыток
                    throw;
                }
            }, maxRetries, minDelay, maxDelay);

            return (result.Success, result.Result, "");
        }
        catch (Exception ex)
        {
            return (false, null, $"Ошибка чтения файла: {GetErrorMessage(ex)}");
        }
    }


    public static async Task<(bool Success, string Content)> getHttpPage(
        string url, 
        int maxRetries = 3,
        int minDelay = 1000,
        int maxDelay = 5000,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("getHttpPage: Ошибка: url не может быть пустым");

            // SendAsync вместо GetStringAsync для поддержки cancellation
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
                return (false, $"HTTP error: {response.StatusCode}");

            string text = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("getHttpPage: Ошибка: ответ сервера не может быть пустым");

            return (true, text);
        }
        catch (OperationCanceledException)
        {
            return (false, "Operation was cancelled");
        }
        catch (Exception ex)
        {
            return (false, $"getHttpPage: Ошибка: {GetErrorMessage(ex)}");
        }
    }

    private static bool IsTransientError(Exception ex)
    {
        // временные ошибки (при которых стоит повторять попытку)
        return ex is IOException
            || ex is UnauthorizedAccessException
            || ex is NotSupportedException
            || ex is TimeoutException;
    }

    private static string GetErrorMessage(Exception ex)
    {
        switch (ex)
        {
            case ArgumentException _:
                return "Некорректный путь к файлу";
            case FileNotFoundException _:
                return "Файл не существует";
            case DirectoryNotFoundException _:
                return "Директория не найдена";
            case PathTooLongException _:
                return "Слишком длинный путь";
            case UnauthorizedAccessException _:
                return "Нет прав доступа";
            case NotSupportedException _:
                return "Неподдерживаемый формат пути";
            case IOException _:
                return $"Ошибка ввода/вывода: {ex.Message}";
            default:
                return $"Неизвестная ошибка: {ex.Message}";
        }
    }
}