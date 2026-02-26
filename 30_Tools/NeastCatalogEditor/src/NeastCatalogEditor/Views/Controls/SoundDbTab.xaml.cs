using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Models;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.Views.Controls;

public partial class SoundDbTab : UserControl
{
    private string _characterId = "";
    private SaeFileService? _saeFileService;
    private List<SoundEntry> _sounds = new();
    private SoundEntry? _selectedSound;
    private AudioPlaybackHelper? _player;
    private bool _suppressEvents;

    public bool HasUnsavedChanges { get; private set; }

    public SoundDbTab()
    {
        InitializeComponent();
        Unloaded += (_, _) => _player?.Dispose();
    }

    public void Initialize(string characterId, SaeFileService saeFileService)
    {
        _characterId = characterId;
        _saeFileService = saeFileService;
        _player = new AudioPlaybackHelper();

        _sounds = saeFileService.LoadSounds(characterId);
        RebuildTree();
        StatusBar.Text = $"{_sounds.Count}件のサウンド";
    }

    // ─── Tree ────────────────────────────────────────────────

    private void RebuildTree()
    {
        SoundTree.Items.Clear();
        var groups = _sounds.GroupBy(s => s.Group).OrderBy(g => g.Key);

        foreach (var group in groups)
        {
            var groupItem = new TreeViewItem
            {
                Header = $"Group {group.Key}",
                IsExpanded = true,
                Foreground = (System.Windows.Media.Brush)FindResource("TextFillColorPrimaryBrush"),
            };

            foreach (var sound in group.OrderBy(s => s.Index))
            {
                var soundItem = new TreeViewItem
                {
                    Header = sound.DisplayLabel,
                    Tag = sound,
                    Foreground = (System.Windows.Media.Brush)FindResource("TextFillColorSecondaryBrush"),
                };
                groupItem.Items.Add(soundItem);
            }

            SoundTree.Items.Add(groupItem);
        }
    }

    private void OnTreeSelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        _player?.Stop();

        if (SoundTree.SelectedItem is TreeViewItem tvi && tvi.Tag is SoundEntry entry)
        {
            _selectedSound = entry;
            _suppressEvents = true;
            VolumeSlider.Value = entry.Volume;
            VolumeText.Text = entry.Volume.ToString("F2");
            MemoBox.Text = entry.Memo;
            FileInfoText.Text = $"ファイル: {entry.FilePath}";
            _suppressEvents = false;
        }
        else
        {
            _selectedSound = null;
            FileInfoText.Text = "";
        }
    }

    // ─── Playback ────────────────────────────────────────────

    private void OnPlay(object sender, RoutedEventArgs e)
    {
        if (_selectedSound is null || _saeFileService is null || _player is null) return;

        var absPath = _saeFileService.ResolveAudioPath(_selectedSound.FilePath);
        try
        {
            _player.Play(absPath, (float)_selectedSound.Volume);
        }
        catch (Exception ex)
        {
            FileInfoText.Text = $"再生エラー: {ex.Message}";
        }
    }

    private void OnStop(object sender, RoutedEventArgs e)
    {
        _player?.Stop();
    }

    // ─── Properties ──────────────────────────────────────────

    private void OnVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_selectedSound is null || _suppressEvents) return;
        _selectedSound.Volume = VolumeSlider.Value;
        VolumeText.Text = VolumeSlider.Value.ToString("F2");
        HasUnsavedChanges = true;
    }

    private void OnMemoChanged(object sender, TextChangedEventArgs e)
    {
        if (_selectedSound is null || _suppressEvents) return;
        _selectedSound.Memo = MemoBox.Text;
        HasUnsavedChanges = true;
    }

    // ─── Commands ────────────────────────────────────────────

    private void OnAddGroup(object sender, RoutedEventArgs e)
    {
        var maxGroup = _sounds.Count > 0 ? _sounds.Max(s => s.Group) : -1;
        var entry = new SoundEntry { Group = maxGroup + 1, Index = 0 };
        _sounds.Add(entry);
        RebuildTree();
        HasUnsavedChanges = true;
        StatusBar.Text = $"{_sounds.Count}件のサウンド (未保存)";
    }

    private void OnAddSound(object sender, RoutedEventArgs e)
    {
        if (_saeFileService is null) return;

        var dialog = new OpenFileDialog
        {
            Title = "サウンドファイルを選択",
            Filter = "音声ファイル|*.ogg;*.wav;*.mp3|すべてのファイル|*.*",
            Multiselect = true,
        };

        if (dialog.ShowDialog() != true) return;

        var group = _selectedSound?.Group ?? (_sounds.Count > 0 ? _sounds.Max(s => s.Group) : 0);
        var maxIndex = _sounds.Where(s => s.Group == group).Select(s => s.Index).DefaultIfEmpty(-1).Max();

        foreach (var file in dialog.FileNames)
        {
            maxIndex++;
            _sounds.Add(new SoundEntry
            {
                Group = group,
                Index = maxIndex,
                FilePath = _saeFileService.ToRelativeAudioPath(file),
                Volume = 1.0,
            });
        }

        RebuildTree();
        HasUnsavedChanges = true;
        StatusBar.Text = $"{_sounds.Count}件のサウンド (未保存)";
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (_selectedSound is null) return;
        _sounds.Remove(_selectedSound);
        _selectedSound = null;
        RebuildTree();
        HasUnsavedChanges = true;
        StatusBar.Text = $"{_sounds.Count}件のサウンド (未保存)";
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        _saeFileService?.SaveSounds(_characterId, _sounds);
        HasUnsavedChanges = false;
        StatusBar.Text = $"{_sounds.Count}件のサウンド (保存済み)";
    }
}
