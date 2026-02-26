using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NeastCatalogEditor.Helpers;

namespace NeastCatalogEditor.Views.Dialogs;

public partial class NewControllerDialog : Window
{
    private readonly List<string> _allTypes;

    public string? SelectedType { get; private set; }

    public NewControllerDialog()
    {
        InitializeComponent();
        _allTypes = SpellControllerDefaults.AllTypes.ToList();
        RefreshList("");
    }

    private void RefreshList(string filter)
    {
        TypeList.Items.Clear();
        foreach (var type in _allTypes)
        {
            if (!string.IsNullOrEmpty(filter) &&
                !type.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;
            TypeList.Items.Add(type);
        }
        if (TypeList.Items.Count > 0)
            TypeList.SelectedIndex = 0;
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        RefreshList(SearchBox.Text);
    }

    private void OnListDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (TypeList.SelectedItem is string type)
        {
            SelectedType = type;
            DialogResult = true;
            Close();
        }
    }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        if (TypeList.SelectedItem is string type)
        {
            SelectedType = type;
            DialogResult = true;
            Close();
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
