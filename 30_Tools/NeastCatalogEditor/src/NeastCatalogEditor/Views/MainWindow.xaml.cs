using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using Wpf.Ui.Controls;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;
using NeastCatalogEditor.Views.Pages;
using NeastCatalogEditor.Views.Dialogs;
using Button = System.Windows.Controls.Button;

namespace NeastCatalogEditor.Views;

public partial class MainWindow : FluentWindow
{
    private readonly MainWindowViewModel _viewModel;
    private Button? _activeNavButton;

    public MainWindow(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
        ContentFrame.Navigated += OnContentNavigated;

        // Listen for theme changes to rebuild decorations
        var themeService = App.GetService<ThemeService>();
        themeService.ThemeChanged += OnThemeChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateStatusThemeText();

        if (_viewModel.IsCatalogPathSet)
            NavigateToDashboard();
        else
            NavigateToSettings();
    }

    private void OnThemeChanged()
    {
        DecoHost.Rebuild();
        UpdateStatusThemeText();
    }

    private void UpdateStatusThemeText()
    {
        var themeService = App.GetService<ThemeService>();
        if (ThemeService.ThemeDisplayNames.TryGetValue(themeService.CurrentTheme, out var displayName))
            StatusThemeText.Text = displayName;
        else
            StatusThemeText.Text = themeService.CurrentTheme;
    }

    /// <summary>
    /// FadeSlide animation on page navigation (opacity 0→1 + translateY 8→0).
    /// </summary>
    private void OnContentNavigated(object sender, NavigationEventArgs e)
    {
        if (e.Content is not FrameworkElement page) return;

        var translate = new TranslateTransform(0, 8);
        page.RenderTransform = translate;
        page.Opacity = 0;

        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        var slideUp = new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(250))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        page.BeginAnimation(OpacityProperty, fadeIn);
        translate.BeginAnimation(TranslateTransform.YProperty, slideUp);
    }

    private void OnNavClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        var tag = button.Tag?.ToString();
        if (string.IsNullOrEmpty(tag)) return;

        SetActiveButton(button);

        switch (tag)
        {
            case "Dashboard":
                NavigateToDashboard();
                break;
            case "Settings":
                NavigateToSettings();
                break;
            case "Scenarios":
                NavigateToScenarioList();
                break;
            case "Spells":
                NavigateToSpellList();
                break;
            case "SAE":
                NavigateToSaeCharacterSelect();
                break;
            case "AudioNormalize":
                NavigateToAudioNormalize();
                break;
            default:
                NavigateToCatalogList(tag);
                break;
        }
    }

    private void SetActiveButton(Button button)
    {
        // Reset previous active button
        if (_activeNavButton is not null)
        {
            _activeNavButton.Style = (Style)FindResource("NeastNavButtonStyle");
            _activeNavButton.Foreground = (Brush)FindResource("TextFillColorPrimaryBrush");
            if (_activeNavButton.Template?.FindName("AccentBar", _activeNavButton) is Border prevBar)
            {
                prevBar.Background = Brushes.Transparent;
                prevBar.Opacity = 1.0;
            }
            if (_activeNavButton.Template?.FindName("Bg", _activeNavButton) is Border prevBg)
                prevBg.Background = Brushes.Transparent;
        }

        _activeNavButton = button;

        // Apply active state via template parts
        button.ApplyTemplate();
        if (button.Template?.FindName("AccentBar", button) is Border bar)
        {
            bar.Background = (Brush)FindResource("NeastNavActiveBar");
            bar.Opacity = 1.0;
        }
        if (button.Template?.FindName("Bg", button) is Border bg)
            bg.Background = (Brush)FindResource("NeastNavActiveBgStrong");
        button.Foreground = (Brush)FindResource("NeastAccent");
    }

    private void NavigateToDashboard()
    {
        var page = new DashboardPage();
        ContentFrame.Navigate(page);
    }

    private void NavigateToSettings()
    {
        var page = new SettingsPage();
        page.SettingsChanged += () =>
        {
            _viewModel.IsCatalogPathSet = true;
            NavigateToDashboard();
        };
        ContentFrame.Navigate(page);
    }

    public void NavigateToCatalogList(string categoryName)
    {
        var page = new CatalogListPage(categoryName);
        page.EditRequested += (item) => NavigateToCatalogEditor(categoryName, item.FilePath, item.Data);
        page.CreateRequested += () =>
        {
            var schema = App.GetService<Schemas.SchemaRegistry>().Get(categoryName);
            if (schema is null) return;

            var dialog = new NewItemDialog(schema) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.CreatedId is not null)
            {
                NavigateToCatalogEditorNew(categoryName);
            }
        };
        ContentFrame.Navigate(page);
    }

    public void NavigateToCatalogEditor(string categoryName, string filePath, System.Text.Json.Nodes.JsonObject data)
    {
        var schema = App.GetService<Schemas.SchemaRegistry>().Get(categoryName);
        if (schema is null) return;

        var page = new CatalogEditorPage(schema, filePath, data);
        page.BackRequested += () => NavigateToCatalogList(categoryName);
        ContentFrame.Navigate(page);
    }

    public void NavigateToCatalogEditorNew(string categoryName)
    {
        var schema = App.GetService<Schemas.SchemaRegistry>().Get(categoryName);
        if (schema is null) return;

        var page = new CatalogEditorPage(schema);
        page.BackRequested += () => NavigateToCatalogList(categoryName);
        ContentFrame.Navigate(page);
    }

    private void NavigateToSaeCharacterSelect()
    {
        var page = new SaeCharacterSelectPage();
        page.CharacterSelected += (characterId) => NavigateToSaeEditor(characterId);
        ContentFrame.Navigate(page);
    }

    private void NavigateToSaeEditor(string characterId)
    {
        var page = new SaeEditorPage(characterId);
        page.BackRequested += NavigateToSaeCharacterSelect;
        ContentFrame.Navigate(page);
    }

    private void NavigateToAudioNormalize()
    {
        var page = new AudioNormalizePage();
        ContentFrame.Navigate(page);
    }

    private void NavigateToScenarioList()
    {
        var page = new CatalogListPage("Scenarios");
        page.EditRequested += (item) =>
        {
            var viewerPage = new ScenarioViewerPage(item.FilePath, item.Data);
            viewerPage.BackRequested += NavigateToScenarioList;
            ContentFrame.Navigate(viewerPage);
        };
        ContentFrame.Navigate(page);
    }

    private void NavigateToSpellList()
    {
        var page = new CatalogListPage("Spells");
        page.EditRequested += (item) =>
        {
            var window = new SpellTimelineWindow(item.FilePath, item.Data);
            window.Owner = this;
            window.Show();
        };
        page.CreateRequested += () =>
        {
            var schema = App.GetService<Schemas.SchemaRegistry>().Get("Spells");
            if (schema is null) return;
            var catalogDir = App.GetService<Services.CatalogFileService>().GetCatalogDirectory(schema);
            var dialog = new NewSpellDialog(catalogDir) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.CreatedFilePath is not null && dialog.CreatedData is not null)
            {
                var window = new SpellTimelineWindow(dialog.CreatedFilePath, dialog.CreatedData);
                window.Owner = this;
                window.Show();
            }
        };
        ContentFrame.Navigate(page);
    }
}
