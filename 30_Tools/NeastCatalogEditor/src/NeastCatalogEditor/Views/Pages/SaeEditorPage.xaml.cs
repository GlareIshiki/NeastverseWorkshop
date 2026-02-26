using System.Windows;
using System.Windows.Controls;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class SaeEditorPage : Page
{
    private readonly string _characterId;

    public event Action? BackRequested;

    public SaeEditorPage(string characterId)
    {
        _characterId = characterId;
        InitializeComponent();
        CharacterIdText.Text = characterId;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var saeFileService = App.GetService<SaeFileService>();

        // Load Sprite tab
        var spriteVm = new SpriteDbViewModel(saeFileService);
        spriteVm.Load(_characterId);
        SpriteTab.Initialize(spriteVm);

        // Animation and Sound tabs will be initialized when switching tabs
        // or loaded here with placeholder VMs
        AnimationTab.Initialize(_characterId, saeFileService, spriteVm);
        SoundTab.Initialize(_characterId, saeFileService);
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke();
    }
}
