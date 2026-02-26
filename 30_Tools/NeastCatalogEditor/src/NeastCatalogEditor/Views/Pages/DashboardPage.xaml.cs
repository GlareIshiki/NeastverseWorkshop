using System.Windows;
using System.Windows.Controls;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class DashboardPage : Page
{
    private readonly DashboardViewModel _viewModel;

    public DashboardPage()
    {
        _viewModel = App.GetService<DashboardViewModel>();
        DataContext = _viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await _viewModel.RefreshAsync();
    }

    private void OnSearchClick(object sender, RoutedEventArgs e)
    {
        _viewModel.SearchCommand.Execute(null);
    }
}
