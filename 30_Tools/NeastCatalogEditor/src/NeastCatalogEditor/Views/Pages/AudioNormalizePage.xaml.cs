using System.Windows;
using System.Windows.Controls;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class AudioNormalizePage : Page
{
    private readonly AudioNormalizeViewModel _viewModel;

    public AudioNormalizePage()
    {
        _viewModel = App.GetService<AudioNormalizeViewModel>();
        DataContext = _viewModel;
        InitializeComponent();

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(_viewModel.IsRunning))
            {
                RunButton.IsEnabled = !_viewModel.IsRunning;
                CancelButton.IsEnabled = _viewModel.IsRunning;
            }
            else if (e.PropertyName == nameof(_viewModel.OutputLog))
            {
                LogScrollViewer.ScrollToEnd();
            }
        };
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        _viewModel.BrowseInputCommand.Execute(null);
    }

    private async void OnRunClick(object sender, RoutedEventArgs e)
    {
        await _viewModel.RunCommand.ExecuteAsync(null);
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        _viewModel.CancelCommand.Execute(null);
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        _viewModel.ResetDefaultsCommand.Execute(null);
    }
}
