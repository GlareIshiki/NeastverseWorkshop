using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class SaeCharacterSelectPage : Page
{
    private readonly SaeCharacterSelectViewModel _viewModel;

    public event Action<string>? CharacterSelected;

    public SaeCharacterSelectPage()
    {
        _viewModel = new SaeCharacterSelectViewModel(App.GetService<Services.SaeFileService>());
        DataContext = _viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.Load();
        CharacterGrid.ItemsSource = _viewModel.Characters;
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        _viewModel.SearchText = SearchBox.Text;
        CharacterGrid.ItemsSource = _viewModel.Characters;
    }

    private void OnCharacterDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CharacterGrid.SelectedItem is CharacterListItem item)
        {
            CharacterSelected?.Invoke(item.CharacterId);
        }
    }
}
