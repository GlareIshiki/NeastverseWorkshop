using System.Windows;
using System.Windows.Controls;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class SettingsPage : Page
{
    private readonly SettingsViewModel _viewModel;
    private readonly ThemeService _themeService;
    private bool _suppressThemeChange;

    public event Action? SettingsChanged;

    public SettingsPage()
    {
        _viewModel = App.GetService<SettingsViewModel>();
        _themeService = App.GetService<ThemeService>();
        DataContext = _viewModel;
        InitializeComponent();

        _viewModel.OnSettingsChanged += () => SettingsChanged?.Invoke();
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(_viewModel.StatusMessage))
                StatusText.Text = _viewModel.StatusMessage;
        };

        PopulateThemeComboBox();
    }

    private void PopulateThemeComboBox()
    {
        _suppressThemeChange = true;

        foreach (var theme in ThemeService.AvailableThemes)
        {
            var displayName = ThemeService.ThemeDisplayNames.GetValueOrDefault(theme, theme);
            ThemeComboBox.Items.Add(new ComboBoxItem
            {
                Content = displayName,
                Tag = theme,
            });
        }

        // Select current theme
        var current = _themeService.CurrentTheme;
        for (int i = 0; i < ThemeComboBox.Items.Count; i++)
        {
            if (ThemeComboBox.Items[i] is ComboBoxItem item && (string)item.Tag == current)
            {
                ThemeComboBox.SelectedIndex = i;
                break;
            }
        }

        _suppressThemeChange = false;
    }

    private void OnThemeSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressThemeChange) return;

        if (ThemeComboBox.SelectedItem is ComboBoxItem item && item.Tag is string themeName)
        {
            _themeService.ApplyTheme(themeName);
            StatusText.Text = $"テーマを変更しました: {ThemeService.ThemeDisplayNames.GetValueOrDefault(themeName, themeName)}";
        }
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        _viewModel.BrowseCatalogPathCommand.Execute(null);
    }

    private void OnAutoDetectClick(object sender, RoutedEventArgs e)
    {
        _viewModel.AutoDetectPathCommand.Execute(null);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        _viewModel.SaveSettingsCommand.Execute(null);
    }
}
