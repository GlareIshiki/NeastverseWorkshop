using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Input;
using NeastCatalogEditor.Views.Pages;

namespace NeastCatalogEditor.Views.Dialogs;

public partial class SpellTimelineWindow : Window
{
    private readonly SpellTimelineViewerPage _page;

    public SpellTimelineWindow(string filePath, JsonObject data)
    {
        InitializeComponent();

        _page = new SpellTimelineViewerPage(filePath, data);
        _page.BackRequested += Close;
        ContentFrame.Navigate(_page);

        KeyDown += OnKeyDown;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete)
        {
            _page.DeleteSelectedController();
            e.Handled = true;
            return;
        }

        if (e.KeyboardDevice.Modifiers != ModifierKeys.Control) return;

        if (e.Key == Key.Z) { _page.Undo(); e.Handled = true; }
        else if (e.Key == Key.Y) { _page.Redo(); e.Handled = true; }
    }
}
