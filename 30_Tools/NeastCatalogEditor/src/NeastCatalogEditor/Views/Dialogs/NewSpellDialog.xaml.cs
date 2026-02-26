using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.Views.Dialogs;

public partial class NewSpellDialog : Window
{
    private readonly string _catalogDir;

    /// <summary>The file path where the new spell was saved.</summary>
    public string? CreatedFilePath { get; private set; }

    /// <summary>The new spell's JSON data.</summary>
    public JsonObject? CreatedData { get; private set; }

    public NewSpellDialog(string catalogDir)
    {
        _catalogDir = catalogDir;
        InitializeComponent();
        PopulateFileCombo();
    }

    private void PopulateFileCombo()
    {
        if (!Directory.Exists(_catalogDir)) return;

        foreach (var file in Directory.GetFiles(_catalogDir, "*.json"))
        {
            FileCombo.Items.Add(Path.GetFileNameWithoutExtension(file));
        }

        // Default to "custom" for new files
        FileCombo.Text = "custom";
    }

    private void OnCreate(object sender, RoutedEventArgs e)
    {
        var spellId = SpellIdBox.Text.Trim();
        if (string.IsNullOrEmpty(spellId))
        {
            MessageBox.Show("スペルIDを入力してください。", "入力エラー",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var fileName = FileCombo.Text.Trim();
        if (string.IsNullOrEmpty(fileName))
        {
            MessageBox.Show("保存先ファイル名を入力してください。", "入力エラー",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(MpCostBox.Text.Trim(), out var mpCost)) mpCost = 0;
        if (!int.TryParse(TierBox.Text.Trim(), out var tier)) tier = 1;
        var targetType = (TargetCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "SingleEnemy";

        // Build new spell JSON
        var spell = new JsonObject
        {
            ["spellId"] = spellId,
            ["name"] = SpellNameBox.Text.Trim(),
            ["mpCost"] = mpCost,
            ["tier"] = tier,
            ["targetType"] = targetType,
            ["states"] = new JsonArray
            {
                new JsonObject
                {
                    ["name"] = "main",
                    ["duration"] = 0.0,
                    ["controllers"] = new JsonArray(),
                }
            },
        };

        // Save to file
        var filePath = Path.Combine(_catalogDir, $"{fileName}.json");
        try
        {
            JsonObject root;
            if (File.Exists(filePath))
            {
                // Append to existing array wrapper
                var existing = JsonHelper.ParseFile(filePath);
                root = existing as JsonObject ?? new JsonObject { ["spells"] = new JsonArray() };
            }
            else
            {
                root = new JsonObject { ["spells"] = new JsonArray() };
            }

            var array = root["spells"] as JsonArray;
            if (array is null)
            {
                array = new JsonArray();
                root["spells"] = array;
            }

            // Check for duplicate ID
            foreach (var item in array)
            {
                if (item is JsonObject obj && obj["spellId"]?.GetValue<string>() == spellId)
                {
                    MessageBox.Show($"スペルID「{spellId}」は既にファイル内に存在します。",
                        "重複エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            array.Add(JsonNode.Parse(spell.ToJsonString()));
            JsonHelper.SaveFile(filePath, root);

            CreatedFilePath = filePath;
            CreatedData = spell;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存エラー: {ex.Message}", "エラー",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
