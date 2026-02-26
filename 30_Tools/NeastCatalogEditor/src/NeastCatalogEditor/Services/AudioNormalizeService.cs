using System.Diagnostics;
using System.Text;

namespace NeastCatalogEditor.Services;

public class AudioNormalizeOptions
{
    public string InputDir { get; set; } = "";
    public double BgmLufs { get; set; } = -18.0;
    public double SeLufs { get; set; } = -14.0;
    public double DefaultLufs { get; set; } = -16.0;
    public double TruePeak { get; set; } = -1.0;
    public double LoudnessRange { get; set; } = 11.0;
    public int Workers { get; set; } = 4;
    public string OutputExt { get; set; } = ".ogg";
    public string OutputSuffix { get; set; } = "_norm";
}

public class AudioNormalizeService
{
    private readonly AppLogger _logger;
    private Process? _runningProcess;
    private CancellationTokenSource? _cts;

    public event Action<string>? OutputReceived;
    public event Action<bool, string>? Completed;
    public bool IsRunning => _runningProcess is { HasExited: false };

    public AudioNormalizeService(AppLogger logger)
    {
        _logger = logger;
    }

    public (bool ok, string error) CheckDependencies()
    {
        var scriptPath = GetScriptPath();
        if (!File.Exists(scriptPath))
            return (false, $"スクリプトが見つかりません: {scriptPath}");

        // Check python
        try
        {
            var psi = new ProcessStartInfo("python", "--version")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(5000);
            if (proc is null || proc.ExitCode != 0)
                return (false, "Pythonが見つかりません。PATHにPythonを追加してください。");
        }
        catch
        {
            return (false, "Pythonが見つかりません。PATHにPythonを追加してください。");
        }

        // Check ffmpeg
        try
        {
            var psi = new ProcessStartInfo("ffmpeg", "-version")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(5000);
            if (proc is null || proc.ExitCode != 0)
                return (false, "ffmpegが見つかりません。PATHにffmpegを追加してください。");
        }
        catch
        {
            return (false, "ffmpegが見つかりません。PATHにffmpegを追加してください。");
        }

        return (true, "");
    }

    public async Task RunAsync(AudioNormalizeOptions options, CancellationToken ct)
    {
        if (IsRunning)
            throw new InvalidOperationException("既に実行中です。");

        var scriptPath = GetScriptPath();
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        var args = new StringBuilder();
        args.Append($"\"{scriptPath}\"");
        args.Append($" --input \"{options.InputDir}\"");
        args.Append($" --bgm {options.BgmLufs}");
        args.Append($" --se {options.SeLufs}");
        args.Append($" --default {options.DefaultLufs}");
        args.Append($" --tp {options.TruePeak}");
        args.Append($" --lra {options.LoudnessRange}");
        args.Append($" --workers {options.Workers}");
        args.Append($" --output-ext {options.OutputExt}");
        args.Append($" --output-suffix {options.OutputSuffix}");

        var psi = new ProcessStartInfo("python", args.ToString())
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? "",
        };

        _logger.Info("AudioNormalize", $"Starting: python {args}");
        OnOutput($"実行開始: python {args}");
        OnOutput("");

        try
        {
            _runningProcess = Process.Start(psi);
            if (_runningProcess is null)
            {
                OnCompleted(false, "プロセスの起動に失敗しました。");
                return;
            }

            var stdoutTask = ReadStreamAsync(_runningProcess.StandardOutput, _cts.Token);
            var stderrTask = ReadStreamAsync(_runningProcess.StandardError, _cts.Token);

            using var reg = _cts.Token.Register(() =>
            {
                try { if (!_runningProcess.HasExited) _runningProcess.Kill(true); }
                catch { /* ignore */ }
            });

            await _runningProcess.WaitForExitAsync(_cts.Token);
            await Task.WhenAll(stdoutTask, stderrTask);

            var exitCode = _runningProcess.ExitCode;
            var success = exitCode == 0;
            var message = success ? "正常に完了しました。" : $"エラーで終了しました (exit code: {exitCode})";

            _logger.Info("AudioNormalize", $"Finished with exit code {exitCode}");
            OnOutput("");
            OnOutput(message);
            OnCompleted(success, message);
        }
        catch (OperationCanceledException)
        {
            _logger.Info("AudioNormalize", "Cancelled by user");
            OnOutput("");
            OnOutput("ユーザーによりキャンセルされました。");
            OnCompleted(false, "キャンセルされました。");
        }
        catch (Exception ex)
        {
            _logger.Error("AudioNormalize", "Process execution failed", ex);
            OnOutput($"エラー: {ex.Message}");
            OnCompleted(false, ex.Message);
        }
        finally
        {
            _runningProcess?.Dispose();
            _runningProcess = null;
            _cts?.Dispose();
            _cts = null;
        }
    }

    public void Cancel()
    {
        _cts?.Cancel();
    }

    private async Task ReadStreamAsync(StreamReader reader, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (line is null) break;
                OnOutput(line);
            }
        }
        catch (OperationCanceledException) { }
    }

    private void OnOutput(string line) => OutputReceived?.Invoke(line);
    private void OnCompleted(bool success, string message) => Completed?.Invoke(success, message);

    private static string GetScriptPath() =>
        Path.Combine(AppContext.BaseDirectory, "scripts", "normalize_audio.py");
}
