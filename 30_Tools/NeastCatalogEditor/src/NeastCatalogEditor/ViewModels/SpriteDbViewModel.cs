using System.Collections.ObjectModel;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Models;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class SpriteDbViewModel : ObservableObject
{
    private readonly SaeFileService _saeFileService;
    private string _characterId = "";

    [ObservableProperty]
    private ObservableCollection<SpriteGroupNode> _groups = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    private SpriteEntry? _selectedSprite;

    [ObservableProperty]
    private BitmapImage? _previewImage;

    [ObservableProperty]
    private double _pivotX = 0.5;

    [ObservableProperty]
    private double _pivotY = 0.0;

    [ObservableProperty]
    private string _memo = "";

    [ObservableProperty]
    private string _imageSizeText = "";

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _hasUnsavedChanges;

    public bool HasSelection => SelectedSprite is not null;

    private List<SpriteEntry> _sprites = new();

    public SpriteDbViewModel(SaeFileService saeFileService)
    {
        _saeFileService = saeFileService;
    }

    public void Load(string characterId)
    {
        _characterId = characterId;
        _sprites = _saeFileService.LoadSprites(characterId);
        RebuildTree();
        StatusText = $"{_sprites.Count}件のスプライト";
        HasUnsavedChanges = false;
    }

    partial void OnSelectedSpriteChanged(SpriteEntry? value)
    {
        if (value is null)
        {
            PreviewImage = null;
            PivotX = 0.5;
            PivotY = 0.0;
            Memo = "";
            ImageSizeText = "";
            return;
        }

        PivotX = value.PivotX;
        PivotY = value.PivotY;
        Memo = value.Memo;

        var absPath = _saeFileService.ResolveImagePath(value.FilePath);
        PreviewImage = SpriteImageHelper.LoadImage(absPath);

        if (PreviewImage is not null)
            ImageSizeText = $"{PreviewImage.PixelWidth} x {PreviewImage.PixelHeight}";
        else
            ImageSizeText = File.Exists(absPath) ? "読込失敗" : "ファイル未検出";
    }

    partial void OnPivotXChanged(double value)
    {
        if (SelectedSprite is not null && Math.Abs(SelectedSprite.PivotX - value) > 0.001)
        {
            SelectedSprite.PivotX = value;
            HasUnsavedChanges = true;
        }
    }

    partial void OnPivotYChanged(double value)
    {
        if (SelectedSprite is not null && Math.Abs(SelectedSprite.PivotY - value) > 0.001)
        {
            SelectedSprite.PivotY = value;
            HasUnsavedChanges = true;
        }
    }

    partial void OnMemoChanged(string value)
    {
        if (SelectedSprite is not null && SelectedSprite.Memo != value)
        {
            SelectedSprite.Memo = value;
            HasUnsavedChanges = true;
        }
    }

    [RelayCommand]
    private void AddGroup()
    {
        var maxGroup = _sprites.Count > 0 ? _sprites.Max(s => s.Group) : -1;
        var newGroup = maxGroup + 1;
        var entry = new SpriteEntry { Group = newGroup, Index = 0 };
        _sprites.Add(entry);
        RebuildTree();
        SelectedSprite = entry;
        HasUnsavedChanges = true;
    }

    /// <summary>
    /// Add sprite images via file dialog. Called from code-behind.
    /// </summary>
    public void AddSprites(string[] absolutePaths)
    {
        if (absolutePaths.Length == 0) return;

        var group = SelectedSprite?.Group ?? (_sprites.Count > 0 ? _sprites.Max(s => s.Group) : 0);
        var maxIndex = _sprites.Where(s => s.Group == group).Select(s => s.Index).DefaultIfEmpty(-1).Max();

        foreach (var absPath in absolutePaths)
        {
            maxIndex++;
            var relPath = _saeFileService.ToRelativeImagePath(absPath);
            _sprites.Add(new SpriteEntry
            {
                Group = group,
                Index = maxIndex,
                FilePath = relPath,
                PivotX = 0.5,
                PivotY = 0.0,
            });
        }

        RebuildTree();
        HasUnsavedChanges = true;
        StatusText = $"{_sprites.Count}件のスプライト (未保存)";
    }

    [RelayCommand]
    private void DeleteSprite()
    {
        if (SelectedSprite is null) return;

        _sprites.Remove(SelectedSprite);
        SelectedSprite = null;
        RebuildTree();
        HasUnsavedChanges = true;
        StatusText = $"{_sprites.Count}件のスプライト (未保存)";
    }

    [RelayCommand]
    private void Save()
    {
        _saeFileService.SaveSprites(_characterId, _sprites);
        HasUnsavedChanges = false;
        StatusText = $"{_sprites.Count}件のスプライト (保存済み)";
    }

    /// <summary>
    /// Get all sprites (for animation tab to resolve Group,Index → image).
    /// </summary>
    public List<SpriteEntry> GetAllSprites() => _sprites;

    private void RebuildTree()
    {
        var groupNodes = _sprites
            .GroupBy(s => s.Group)
            .OrderBy(g => g.Key)
            .Select(g => new SpriteGroupNode
            {
                GroupId = g.Key,
                Sprites = new ObservableCollection<SpriteEntry>(g.OrderBy(s => s.Index)),
            })
            .ToList();

        Groups = new ObservableCollection<SpriteGroupNode>(groupNodes);
    }
}

public class SpriteGroupNode
{
    public int GroupId { get; init; }
    public ObservableCollection<SpriteEntry> Sprites { get; set; } = new();
    public string DisplayLabel => $"Group {GroupId}";
}
