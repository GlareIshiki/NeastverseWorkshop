using System.Collections.Concurrent;
using System.Text;

namespace NeastCatalogEditor.Services;

/// <summary>
/// テキストファイルベースのアプリケーションロガー。
/// %LOCALAPPDATA%/NeastCatalogEditor/Logs/ にデイリーログを出力。
/// </summary>
public sealed class AppLogger : IDisposable
{
    private static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NeastCatalogEditor", "Logs");

    private readonly ConcurrentQueue<string> _queue = new();
    private readonly Timer _flushTimer;
    private readonly object _writeLock = new();
    private bool _disposed;

    public AppLogger()
    {
        Directory.CreateDirectory(LogDir);
        _flushTimer = new Timer(_ => Flush(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));
    }

    public void Info(string category, string message) => Enqueue("INFO", category, message);
    public void Warning(string category, string message) => Enqueue("WARN", category, message);
    public void Error(string category, string message) => Enqueue("ERROR", category, message);
    public void Error(string category, string message, Exception ex) =>
        Enqueue("ERROR", category, $"{message}\n  {ex.GetType().Name}: {ex.Message}\n  {ex.StackTrace}");
    public void Debug(string category, string message) => Enqueue("DEBUG", category, message);

    private void Enqueue(string level, string category, string message)
    {
        var ts = DateTime.Now.ToString("HH:mm:ss.fff");
        _queue.Enqueue($"[{ts}] [{level,-5}] [{category}] {message}");
    }

    public void Flush()
    {
        if (_queue.IsEmpty) return;

        var lines = new List<string>();
        while (_queue.TryDequeue(out var line))
            lines.Add(line);

        if (lines.Count == 0) return;

        lock (_writeLock)
        {
            try
            {
                var logFile = Path.Combine(LogDir, $"editor_{DateTime.Now:yyyy-MM-dd}.log");
                File.AppendAllLines(logFile, lines, Encoding.UTF8);
            }
            catch
            {
                // ログ書き込み失敗は無視（無限ループ防止）
            }
        }
    }

    /// <summary>古いログファイルを削除（7日以上前）</summary>
    public void CleanOldLogs(int keepDays = 7)
    {
        try
        {
            var cutoff = DateTime.Now.AddDays(-keepDays);
            foreach (var file in Directory.GetFiles(LogDir, "editor_*.log"))
            {
                if (File.GetLastWriteTime(file) < cutoff)
                    File.Delete(file);
            }
        }
        catch
        {
            // 削除失敗は無視
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _flushTimer.Dispose();
        Flush();
    }
}
