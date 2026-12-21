using System.Text.Json;

namespace TopBar.Infrastructure;

public static class LocalLog
{
    // Bound error storage and avoid file paths, exception messages, and personal data.
    public static void Error(string operation, Exception exception)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "TopBar");
            Directory.CreateDirectory(directory);
            var file = new FileInfo(Path.Combine(directory, "errors.jsonl"));
            if (file.Exists && file.Length > 128 * 1024)
                file.MoveTo(Path.Combine(directory, "previous.jsonl"), overwrite: true);

            var entry = JsonSerializer.Serialize(new
            {
                utc = DateTimeOffset.UtcNow,
                operation,
                error = exception.GetType().FullName,
                exception.HResult
            });
            File.AppendAllText(Path.Combine(directory, "errors.jsonl"), entry + Environment.NewLine);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Reporting an error must not prevent application exit.
        }
    }
}
