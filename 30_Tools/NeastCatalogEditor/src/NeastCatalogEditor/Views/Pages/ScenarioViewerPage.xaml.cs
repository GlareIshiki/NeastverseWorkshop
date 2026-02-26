using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Views.Pages;

public partial class ScenarioViewerPage : Page
{
    private readonly string _filePath;
    private readonly JsonObject _data;

    public event Action? BackRequested;

    public ScenarioViewerPage(string filePath, JsonObject data)
    {
        _filePath = filePath;
        _data = data;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var scenarioId = _data["scenarioId"]?.GetValue<string>() ?? "不明";
        ScenarioTitle.Text = scenarioId;
        ScenarioSubtitle.Text = _filePath;

        BuildInfoPanel();
        BuildMessages();
    }

    private void BuildInfoPanel()
    {
        InfoPanel.Children.Clear();

        AddInfoRow("シナリオID", _data["scenarioId"]?.GetValue<string>());
        AddInfoRow("BGM", _data["bgm"]?.GetValue<string>());
        AddInfoRow("背景", _data["background"]?.GetValue<string>());

        var messages = _data["messages"] as JsonArray;
        if (messages is not null)
        {
            AddInfoRow("メッセージ数", messages.Count.ToString());
        }
    }

    private void AddInfoRow(string label, string? value)
    {
        if (string.IsNullOrEmpty(value)) return;

        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        row.Children.Add(new TextBlock
        {
            Text = label + ": ",
            FontWeight = FontWeights.SemiBold,
            Width = 120,
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        });
        row.Children.Add(new TextBlock
        {
            Text = value,
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        });
        InfoPanel.Children.Add(row);
    }

    private void BuildMessages()
    {
        MessagesPanel.Children.Clear();
        var messages = _data["messages"] as JsonArray;
        if (messages is null) return;

        int index = 0;
        foreach (var msg in messages)
        {
            if (msg is not JsonObject msgObj) continue;
            index++;

            var card = new Border
            {
                BorderBrush = (Brush)Application.Current.Resources["ControlStrokeColorDefaultBrush"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 8),
                Background = (Brush)Application.Current.Resources["ControlFillColorDefaultBrush"],
            };

            var cardContent = new StackPanel();

            // Header: message ID + speaker
            var headerPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };

            var messageId = msgObj["messageId"]?.GetValue<string>() ?? $"#{index}";
            headerPanel.Children.Add(CreateBadge(messageId, "NeastBadgeBlue"));

            var characterId = msgObj["characterId"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(characterId))
            {
                headerPanel.Children.Add(CreateBadge(characterId, "NeastBadgePurple"));
            }

            var spriteName = msgObj["spriteName"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(spriteName))
            {
                headerPanel.Children.Add(CreateBadge($"sprite: {spriteName}", "NeastBadgeGray"));
            }

            cardContent.Children.Add(headerPanel);

            // Speaker name
            var speakerName = msgObj["speakerName"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(speakerName))
            {
                cardContent.Children.Add(new TextBlock
                {
                    Text = speakerName,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 4),
                    Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
                });
            }

            // Message text
            var text = msgObj["text"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(text))
            {
                cardContent.Children.Add(new TextBlock
                {
                    Text = text,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 13,
                    Margin = new Thickness(0, 0, 0, 4),
                    Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
                });
            }

            // Event commands
            var eventCommands = msgObj["eventCommands"] as JsonArray;
            if (eventCommands is not null && eventCommands.Count > 0)
            {
                var evtPanel = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
                foreach (var evt in eventCommands)
                {
                    if (evt is JsonObject evtObj)
                    {
                        var cmdType = evtObj["type"]?.GetValue<string>() ?? "?";
                        evtPanel.Children.Add(CreateBadge($"cmd: {cmdType}", "NeastBadgeAmber"));
                    }
                }
                cardContent.Children.Add(evtPanel);
            }

            // Choices
            var choices = msgObj["choices"] as JsonArray;
            if (choices is not null && choices.Count > 0)
            {
                var choicesLabel = new TextBlock
                {
                    Text = "選択肢:",
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 12,
                    Margin = new Thickness(0, 8, 0, 4),
                    Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
                };
                cardContent.Children.Add(choicesLabel);

                foreach (var choice in choices)
                {
                    if (choice is not JsonObject choiceObj) continue;
                    var choiceText = choiceObj["text"]?.GetValue<string>() ?? "";
                    var nextId = choiceObj["nextScenarioId"]?.GetValue<string>()
                              ?? choiceObj["nextMessageId"]?.GetValue<string>() ?? "";

                    var choiceRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 2, 0, 2) };
                    choiceRow.Children.Add(new TextBlock
                    {
                        Text = $"\u25B6 {choiceText}",
                        FontSize = 12,
                        Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
                    });
                    if (!string.IsNullOrEmpty(nextId))
                    {
                        choiceRow.Children.Add(CreateBadge($"\u2192 {nextId}", "NeastBadgeGreen"));
                    }
                    cardContent.Children.Add(choiceRow);
                }
            }

            card.Child = cardContent;
            MessagesPanel.Children.Add(card);
        }
    }

    private static Border CreateBadge(string text, string resourceKey)
    {
        var brush = (SolidColorBrush)Application.Current.FindResource(resourceKey);
        var color = brush.Color;
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(40, color.R, color.G, color.B)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(0, 0, 6, 0),
            Child = new TextBlock
            {
                Text = text,
                FontSize = 11,
                Foreground = brush,
            }
        };
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
}
