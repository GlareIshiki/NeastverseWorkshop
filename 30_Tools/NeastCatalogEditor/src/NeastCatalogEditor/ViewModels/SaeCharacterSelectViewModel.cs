using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class SaeCharacterSelectViewModel : ObservableObject
{
    private readonly SaeFileService _saeFileService;

    [ObservableProperty]
    private ObservableCollection<CharacterListItem> _characters = new();

    [ObservableProperty]
    private CharacterListItem? _selectedCharacter;

    [ObservableProperty]
    private string _searchText = "";

    private List<CharacterListItem> _allCharacters = new();

    public SaeCharacterSelectViewModel(SaeFileService saeFileService)
    {
        _saeFileService = saeFileService;
    }

    public void Load()
    {
        var ids = _saeFileService.GetCharacterIds();
        _allCharacters = ids.Select(id => new CharacterListItem
        {
            CharacterId = id,
            HasSaeData = _saeFileService.HasSaeData(id),
        }).ToList();

        ApplyFilter();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filtered = string.IsNullOrWhiteSpace(SearchText)
            ? _allCharacters
            : _allCharacters.Where(c =>
                c.CharacterId.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();

        Characters = new ObservableCollection<CharacterListItem>(filtered);
    }
}

public class CharacterListItem
{
    public string CharacterId { get; init; } = "";
    public bool HasSaeData { get; init; }
    public string StatusText => HasSaeData ? "SAEデータあり" : "未作成";
}
