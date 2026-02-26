using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Models;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Controls;

public partial class AnimationDbTab : UserControl
{
    private string _characterId = "";
    private SaeFileService? _saeFileService;
    private SpriteDbViewModel? _spriteVm;
    private List<AnimationAction> _actions = new();
    private AnimationAction? _selectedAction;
    private List<SpriteEntry> _sprites = new();

    // Playback state
    private readonly DispatcherTimer _timer;
    private int _currentFrameIndex;
    private int _remainingTicks;
    private bool _isPlaying;

    public bool HasUnsavedChanges { get; private set; }

    public AnimationDbTab()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16.67) };
        _timer.Tick += OnTimerTick;
        AnimPreviewCanvas.SizeChanged += (_, _) => LayoutPreviewImage();
    }

    public void Initialize(string characterId, SaeFileService saeFileService, SpriteDbViewModel spriteVm)
    {
        _characterId = characterId;
        _saeFileService = saeFileService;
        _spriteVm = spriteVm;

        _actions = saeFileService.LoadAnimations(characterId);
        _sprites = spriteVm.GetAllSprites();

        ActionList.ItemsSource = _actions;
        StatusBar.Text = $"{_actions.Count}件のアクション";
    }

    // ─── Action selection ─────────────────────────────────────

    private void OnActionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        StopPlayback();
        _selectedAction = ActionList.SelectedItem as AnimationAction;
        if (_selectedAction is not null)
        {
            FrameGrid.ItemsSource = new ObservableCollection<AnimationFrame>(_selectedAction.Frames);
            if (_selectedAction.Frames.Count > 0)
            {
                _currentFrameIndex = 0;
                ShowFrame(0);
            }
            LoopCheck.IsChecked = _selectedAction.Loop;
        }
        else
        {
            FrameGrid.ItemsSource = null;
        }
    }

    // ─── Playback ─────────────────────────────────────────────

    private void OnPlayStop(object sender, RoutedEventArgs e)
    {
        if (_isPlaying)
            StopPlayback();
        else
            StartPlayback();
    }

    private void StartPlayback()
    {
        if (_selectedAction is null || _selectedAction.Frames.Count == 0) return;

        _isPlaying = true;
        _currentFrameIndex = 0;
        _remainingTicks = _selectedAction.Frames[0].Ticks;
        ShowFrame(0);
        PlayButton.Content = "■ 停止";
        _timer.Start();
    }

    private void StopPlayback()
    {
        _isPlaying = false;
        _timer.Stop();
        PlayButton.Content = "▶ 再生";
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_selectedAction is null || _selectedAction.Frames.Count == 0)
        {
            StopPlayback();
            return;
        }

        _remainingTicks--;
        if (_remainingTicks <= 0)
        {
            _currentFrameIndex++;
            if (_currentFrameIndex >= _selectedAction.Frames.Count)
            {
                if (LoopCheck.IsChecked == true)
                    _currentFrameIndex = 0;
                else
                {
                    StopPlayback();
                    return;
                }
            }

            ShowFrame(_currentFrameIndex);
            _remainingTicks = _selectedAction.Frames[_currentFrameIndex].Ticks;
        }
    }

    private void OnStepForward(object sender, RoutedEventArgs e)
    {
        StopPlayback();
        if (_selectedAction is null || _selectedAction.Frames.Count == 0) return;
        _currentFrameIndex = (_currentFrameIndex + 1) % _selectedAction.Frames.Count;
        ShowFrame(_currentFrameIndex);
    }

    private void OnStepBackward(object sender, RoutedEventArgs e)
    {
        StopPlayback();
        if (_selectedAction is null || _selectedAction.Frames.Count == 0) return;
        _currentFrameIndex = (_currentFrameIndex - 1 + _selectedAction.Frames.Count) % _selectedAction.Frames.Count;
        ShowFrame(_currentFrameIndex);
    }

    private void ShowFrame(int index)
    {
        if (_selectedAction is null || index < 0 || index >= _selectedAction.Frames.Count) return;

        var frame = _selectedAction.Frames[index];
        var sprite = _sprites.FirstOrDefault(s => s.Group == frame.Group && s.Index == frame.Index);

        if (sprite is not null && _saeFileService is not null)
        {
            var absPath = _saeFileService.ResolveImagePath(sprite.FilePath);
            AnimPreviewImage.Source = SpriteImageHelper.LoadImage(absPath);
        }
        else
        {
            AnimPreviewImage.Source = null;
        }

        LayoutPreviewImage();
        FrameInfoText.Text = $"Frame {index + 1}/{_selectedAction.Frames.Count}  Ticks: {frame.Ticks}";

        // Select corresponding row in grid
        if (FrameGrid.Items.Count > index)
            FrameGrid.SelectedIndex = index;
    }

    private void LayoutPreviewImage()
    {
        var canvasW = AnimPreviewCanvas.ActualWidth;
        var canvasH = AnimPreviewCanvas.ActualHeight;
        if (canvasW <= 0 || canvasH <= 0) return;

        if (AnimPreviewImage.Source is BitmapImage bmp)
        {
            var imgW = (double)bmp.PixelWidth;
            var imgH = (double)bmp.PixelHeight;
            if (imgW <= 0 || imgH <= 0) return;

            var scale = Math.Min(canvasW / imgW, canvasH / imgH);
            scale = Math.Min(scale, 1.0);

            var displayW = imgW * scale;
            var displayH = imgH * scale;
            AnimPreviewImage.Width = displayW;
            AnimPreviewImage.Height = displayH;
            Canvas.SetLeft(AnimPreviewImage, (canvasW - displayW) / 2);
            Canvas.SetTop(AnimPreviewImage, (canvasH - displayH) / 2);
        }
    }

    // ─── Frame editing ────────────────────────────────────────

    private void OnFrameSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isPlaying && FrameGrid.SelectedIndex >= 0)
        {
            _currentFrameIndex = FrameGrid.SelectedIndex;
            ShowFrame(_currentFrameIndex);
        }
    }

    private void OnFrameCellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        HasUnsavedChanges = true;
        StatusBar.Text = $"{_actions.Count}件のアクション (未保存)";
    }

    // ─── Commands ─────────────────────────────────────────────

    private void OnAddAction(object sender, RoutedEventArgs e)
    {
        var maxId = _actions.Count > 0 ? _actions.Max(a => a.ActionId) : -1;
        var newAction = new AnimationAction
        {
            ActionId = maxId + 1,
            ActionName = $"action_{maxId + 1}",
            Loop = false,
        };
        _actions.Add(newAction);
        ActionList.ItemsSource = null;
        ActionList.ItemsSource = _actions;
        ActionList.SelectedItem = newAction;
        HasUnsavedChanges = true;
        StatusBar.Text = $"{_actions.Count}件のアクション (未保存)";
    }

    private void OnAddFrame(object sender, RoutedEventArgs e)
    {
        if (_selectedAction is null) return;

        var frame = new AnimationFrame { Ticks = 8 };
        _selectedAction.Frames.Add(frame);
        FrameGrid.ItemsSource = new ObservableCollection<AnimationFrame>(_selectedAction.Frames);
        HasUnsavedChanges = true;
        StatusBar.Text = $"{_actions.Count}件のアクション (未保存)";
    }

    private void OnDeleteFrame(object sender, RoutedEventArgs e)
    {
        if (_selectedAction is null || FrameGrid.SelectedItem is not AnimationFrame frame) return;

        _selectedAction.Frames.Remove(frame);
        FrameGrid.ItemsSource = new ObservableCollection<AnimationFrame>(_selectedAction.Frames);
        HasUnsavedChanges = true;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (_saeFileService is null) return;

        // Sync frames from grid back to action (in case of inline edits)
        if (_selectedAction is not null && FrameGrid.ItemsSource is ObservableCollection<AnimationFrame> frames)
        {
            _selectedAction.Frames = frames.ToList();
        }

        _saeFileService.SaveAnimations(_characterId, _actions);
        HasUnsavedChanges = false;
        StatusBar.Text = $"{_actions.Count}件のアクション (保存済み)";
    }
}
