using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class AudioNormalizeViewModel : ObservableObject
{
    private readonly AudioNormalizeService _service;
    private readonly AppSettingsService _settingsService;
    private readonly StringBuilder _logBuffer = new();

    [ObservableProperty]
    private string _inputDir = "";

    [ObservableProperty]
    private double _bgmLufs = -18.0;

    [ObservableProperty]
    private double _seLufs = -14.0;

    [ObservableProperty]
    private double _defaultLufs = -16.0;

    [ObservableProperty]
    private double _truePeak = -1.0;

    [ObservableProperty]
    private double _loudnessRange = 11.0;

    [ObservableProperty]
    private int _workers = 4;

    [ObservableProperty]
    private string _outputExt = ".ogg";

    [ObservableProperty]
    private string _outputSuffix = "_norm";

    [ObservableProperty]
    private string _outputLog = "";

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private string _statusMessage = "";

    public string[] OutputExtOptions { get; } = [".ogg", ".mp3", ".wav"];

    public AudioNormalizeViewModel(AudioNormalizeService service, AppSettingsService settingsService)
    {
        _service = service;
        _settingsService = settingsService;

        // デフォルト入力パス
        var basePath = settingsService.CatalogBasePath;
        if (!string.IsNullOrEmpty(basePath))
        {
            InputDir = Path.Combine(basePath, "Assets", "_Content", "Audio");
        }

        _service.OutputReceived += OnOutputReceived;
        _service.Completed += OnCompleted;
    }

    [RelayCommand]
    private void BrowseInput()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "音声ファイルのフォルダを選択",
            InitialDirectory = Directory.Exists(InputDir) ? InputDir : "",
        };

        if (dialog.ShowDialog() == true)
        {
            InputDir = dialog.FolderName;
        }
    }

    [RelayCommand]
    private async Task RunAsync()
    {
        if (IsRunning) return;

        if (string.IsNullOrWhiteSpace(InputDir) || !Directory.Exists(InputDir))
        {
            StatusMessage = "入力フォルダが存在しません。";
            return;
        }

        var (ok, error) = _service.CheckDependencies();
        if (!ok)
        {
            StatusMessage = error;
            return;
        }

        _logBuffer.Clear();
        OutputLog = "";
        IsRunning = true;
        StatusMessage = "実行中...";

        var options = new AudioNormalizeOptions
        {
            InputDir = InputDir,
            BgmLufs = BgmLufs,
            SeLufs = SeLufs,
            DefaultLufs = DefaultLufs,
            TruePeak = TruePeak,
            LoudnessRange = LoudnessRange,
            Workers = Workers,
            OutputExt = OutputExt,
            OutputSuffix = OutputSuffix,
        };

        await _service.RunAsync(options, CancellationToken.None);
    }

    [RelayCommand]
    private void Cancel()
    {
        if (!IsRunning) return;
        _service.Cancel();
        StatusMessage = "キャンセル中...";
    }

    [RelayCommand]
    private void ResetDefaults()
    {
        BgmLufs = -18.0;
        SeLufs = -14.0;
        DefaultLufs = -16.0;
        TruePeak = -1.0;
        LoudnessRange = 11.0;
        Workers = 4;
        OutputExt = ".ogg";
        OutputSuffix = "_norm";
        StatusMessage = "デフォルト値に戻しました。";
    }

    private void OnOutputReceived(string line)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            _logBuffer.AppendLine(line);
            OutputLog = _logBuffer.ToString();
        });
    }

    private void OnCompleted(bool success, string message)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            IsRunning = false;
            StatusMessage = message;
        });
    }
}
