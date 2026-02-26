using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.Helpers;

public static class FormBuilder
{
    public static UIElement? CreateControl(FieldDefinition field, JsonObject data, Action<string, JsonNode?> onChanged)
    {
        var wrapper = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };

        // Label
        var label = new TextBlock
        {
            Text = field.DisplayName + (field.IsRequired ? " *" : ""),
            FontSize = 13,
            FontWeight = field.IsRequired ? FontWeights.SemiBold : FontWeights.Normal,
            FontFamily = Application.Current.Resources["NeastThemeFont"] as FontFamily,
            Margin = new Thickness(0, 0, 0, 4),
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };
        wrapper.Children.Add(label);

        if (field.Description is not null)
        {
            var desc = new TextBlock
            {
                Text = field.Description,
                FontSize = 11,
                FontFamily = Application.Current.Resources["NeastThemeFont"] as FontFamily,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            };
            wrapper.Children.Add(desc);
        }

        var value = data[field.JsonPropertyName];

        switch (field.Type)
        {
            case FieldType.String:
            case FieldType.FilePath:
                wrapper.Children.Add(CreateStringField(field, value, onChanged));
                break;
            case FieldType.TextArea:
                wrapper.Children.Add(CreateTextAreaField(field, value, onChanged));
                break;
            case FieldType.Int:
                wrapper.Children.Add(CreateIntField(field, value, onChanged));
                break;
            case FieldType.Float:
                wrapper.Children.Add(CreateFloatField(field, value, onChanged));
                break;
            case FieldType.Bool:
                wrapper.Children.Add(CreateBoolField(field, value, onChanged));
                break;
            case FieldType.Enum:
                wrapper.Children.Add(CreateEnumField(field, value, onChanged));
                break;
            case FieldType.StringArray:
                wrapper.Children.Add(CreateStringArrayField(field, value, onChanged));
                break;
            case FieldType.Color:
                wrapper.Children.Add(CreateColorField(field, value, onChanged));
                break;
            case FieldType.Array:
                wrapper.Children.Add(CreateArrayField(field, value, onChanged));
                break;
            case FieldType.Object:
                wrapper.Children.Add(CreateObjectField(field, value, onChanged));
                break;
            case FieldType.IdReference:
                wrapper.Children.Add(CreateIdReferenceField(field, value, onChanged));
                break;
            case FieldType.AudioFile:
                wrapper.Children.Add(CreateAudioFileField(field, value, onChanged));
                break;
            default:
                wrapper.Children.Add(CreateStringField(field, value, onChanged));
                break;
        }

        return wrapper;
    }

    private static UIElement CreateStringField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var textBox = new Wpf.Ui.Controls.TextBox
        {
            Text = value?.GetValue<string>() ?? "",
            IsReadOnly = field.IsReadOnly,
        };

        textBox.TextChanged += (_, _) =>
        {
            onChanged(field.JsonPropertyName, textBox.Text);
        };

        return textBox;
    }

    private static UIElement CreateTextAreaField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var textBox = new TextBox
        {
            Text = value?.GetValue<string>() ?? "",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 80,
            MaxHeight = 200,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            IsReadOnly = field.IsReadOnly,
            Style = Application.Current.FindResource("NeastInputStyle") as Style,
        };

        textBox.TextChanged += (_, _) =>
        {
            onChanged(field.JsonPropertyName, textBox.Text);
        };

        return textBox;
    }

    private static UIElement CreateIntField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };

        var numBox = new Wpf.Ui.Controls.NumberBox
        {
            Value = value?.GetValue<int>() ?? 0,
            Minimum = field.MinValue ?? int.MinValue,
            Maximum = field.MaxValue ?? int.MaxValue,
            SpinButtonPlacementMode = Wpf.Ui.Controls.NumberBoxSpinButtonPlacementMode.Compact,
            MinWidth = 150,
        };

        numBox.ValueChanged += (_, _) =>
        {
            onChanged(field.JsonPropertyName, (int)(numBox.Value ?? 0));
        };

        panel.Children.Add(numBox);

        if (field.MinValue.HasValue || field.MaxValue.HasValue)
        {
            var rangeText = new TextBlock
            {
                Text = $"({field.MinValue ?? 0} ~ {field.MaxValue ?? 999999})",
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
                Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            };
            panel.Children.Add(rangeText);
        }

        return panel;
    }

    private static UIElement CreateFloatField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var numBox = new Wpf.Ui.Controls.NumberBox
        {
            Value = value?.GetValue<double>() ?? 0.0,
            Minimum = field.MinValue ?? double.MinValue,
            Maximum = field.MaxValue ?? double.MaxValue,
            SmallChange = 0.1,
            LargeChange = 1.0,
            SpinButtonPlacementMode = Wpf.Ui.Controls.NumberBoxSpinButtonPlacementMode.Compact,
            MinWidth = 150,
        };

        numBox.ValueChanged += (_, _) =>
        {
            onChanged(field.JsonPropertyName, numBox.Value ?? 0.0);
        };

        return numBox;
    }

    private static UIElement CreateBoolField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var toggle = new Wpf.Ui.Controls.ToggleSwitch
        {
            IsChecked = value?.GetValue<bool>() ?? false,
            Content = field.DisplayName,
        };

        toggle.Checked += (_, _) => onChanged(field.JsonPropertyName, true);
        toggle.Unchecked += (_, _) => onChanged(field.JsonPropertyName, false);

        return toggle;
    }

    private static UIElement CreateEnumField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var combo = new ComboBox
        {
            MinWidth = 200,
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };

        if (field.EnumValues is not null)
        {
            foreach (var enumValue in field.EnumValues)
            {
                combo.Items.Add(enumValue);
            }
        }

        combo.SelectedItem = value?.GetValue<string>() ?? "";

        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is string selected)
            {
                onChanged(field.JsonPropertyName, selected);
            }
        };

        return combo;
    }

    private static UIElement CreateStringArrayField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel();
        var array = value as JsonArray ?? new JsonArray();

        var listBox = new ListBox
        {
            MinHeight = 60,
            MaxHeight = 150,
            Background = (Brush)Application.Current.Resources["ControlFillColorDefaultBrush"],
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
            BorderBrush = (Brush)Application.Current.Resources["ControlStrokeColorDefaultBrush"],
        };

        void RefreshList()
        {
            listBox.Items.Clear();
            foreach (var item in array)
            {
                listBox.Items.Add(item?.GetValue<string>() ?? "");
            }
        }
        RefreshList();

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var addBox = new Wpf.Ui.Controls.TextBox
        {
            PlaceholderText = "新しい値...",
            MinWidth = 200,
            Margin = new Thickness(0, 0, 8, 0),
        };

        var addBtn = new Wpf.Ui.Controls.Button
        {
            Content = "追加",
            Margin = new Thickness(0, 0, 8, 0),
        };
        addBtn.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(addBox.Text))
            {
                array.Add(addBox.Text);
                addBox.Text = "";
                RefreshList();
                onChanged(field.JsonPropertyName, array);
            }
        };

        var removeBtn = new Wpf.Ui.Controls.Button { Content = "削除" };
        removeBtn.Click += (_, _) =>
        {
            if (listBox.SelectedIndex >= 0)
            {
                array.RemoveAt(listBox.SelectedIndex);
                RefreshList();
                onChanged(field.JsonPropertyName, array);
            }
        };

        toolbar.Children.Add(addBox);
        toolbar.Children.Add(addBtn);
        toolbar.Children.Add(removeBtn);

        panel.Children.Add(listBox);
        panel.Children.Add(toolbar);

        return panel;
    }

    private static UIElement CreateColorField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel();
        var colorObj = value as JsonObject ?? new JsonObject();

        double r = colorObj["r"]?.GetValue<double>() ?? 1.0;
        double g = colorObj["g"]?.GetValue<double>() ?? 1.0;
        double b = colorObj["b"]?.GetValue<double>() ?? 1.0;
        double a = colorObj["a"]?.GetValue<double>() ?? 1.0;

        // Color preview
        var preview = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(Color.FromArgb(
                (byte)(a * 255), (byte)(r * 255), (byte)(g * 255), (byte)(b * 255))),
            Margin = new Thickness(0, 0, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Left,
            BorderBrush = (Brush)Application.Current.Resources["ControlStrokeColorDefaultBrush"],
            BorderThickness = new Thickness(1),
        };
        panel.Children.Add(preview);

        void UpdateColor()
        {
            var newObj = new JsonObject
            {
                ["r"] = r, ["g"] = g, ["b"] = b, ["a"] = a
            };
            onChanged(field.JsonPropertyName, newObj);
            preview.Background = new SolidColorBrush(Color.FromArgb(
                (byte)(a * 255), (byte)(r * 255), (byte)(g * 255), (byte)(b * 255)));
        }

        // RGBA sliders
        panel.Children.Add(CreateColorSlider("R", r, v => { r = v; UpdateColor(); }));
        panel.Children.Add(CreateColorSlider("G", g, v => { g = v; UpdateColor(); }));
        panel.Children.Add(CreateColorSlider("B", b, v => { b = v; UpdateColor(); }));
        panel.Children.Add(CreateColorSlider("A", a, v => { a = v; UpdateColor(); }));

        return panel;
    }

    private static UIElement CreateColorSlider(string label, double initialValue, Action<double> onChanged)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };

        var lbl = new TextBlock
        {
            Text = label,
            Width = 20,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        };

        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 1,
            Value = initialValue,
            Width = 200,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var valueText = new TextBlock
        {
            Text = initialValue.ToString("F3"),
            Width = 50,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };

        slider.ValueChanged += (_, e) =>
        {
            valueText.Text = e.NewValue.ToString("F3");
            onChanged(e.NewValue);
        };

        panel.Children.Add(lbl);
        panel.Children.Add(slider);
        panel.Children.Add(valueText);

        return panel;
    }

    /// <summary>
    /// Editable array editor: DataGrid with add/delete/move-up/move-down for array items.
    /// </summary>
    private static UIElement CreateArrayField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel();
        var array = value as JsonArray ?? new JsonArray();

        if (field.ArrayItemFields is null || field.ArrayItemFields.Length == 0)
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"[{array.Count} items]",
                Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            });
            return panel;
        }

        // Items container
        var itemsPanel = new StackPanel();

        void RebuildItems()
        {
            itemsPanel.Children.Clear();
            for (int i = 0; i < array.Count; i++)
            {
                var idx = i;
                if (array[i] is not JsonObject itemObj) continue;

                var itemBorder = new Border
                {
                    BorderBrush = (Brush)Application.Current.Resources["ControlStrokeColorDefaultBrush"],
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 4),
                    Background = (Brush)Application.Current.Resources["ControlFillColorDefaultBrush"],
                };

                var itemGrid = new Grid();
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Fields
                var fieldsPanel = new StackPanel();
                var headerText = new TextBlock
                {
                    Text = $"#{idx + 1}",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 4),
                    Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
                };
                fieldsPanel.Children.Add(headerText);

                foreach (var subField in field.ArrayItemFields)
                {
                    var subPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
                    var subLabel = new TextBlock
                    {
                        Text = subField.DisplayName + ": ",
                        FontSize = 12,
                        Width = 80,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
                    };
                    subPanel.Children.Add(subLabel);

                    var subValue = itemObj[subField.JsonPropertyName];

                    // Create inline editor based on field type
                    UIElement editor = subField.Type switch
                    {
                        FieldType.Enum => CreateInlineEnumEditor(subField, subValue, newVal =>
                        {
                            itemObj[subField.JsonPropertyName] = newVal is not null ? JsonNode.Parse(newVal.ToJsonString()) : null;
                            onChanged(field.JsonPropertyName, array);
                        }),
                        FieldType.Int => CreateInlineIntEditor(subField, subValue, newVal =>
                        {
                            itemObj[subField.JsonPropertyName] = newVal is not null ? JsonNode.Parse(newVal.ToJsonString()) : null;
                            onChanged(field.JsonPropertyName, array);
                        }),
                        FieldType.Float => CreateInlineFloatEditor(subField, subValue, newVal =>
                        {
                            itemObj[subField.JsonPropertyName] = newVal is not null ? JsonNode.Parse(newVal.ToJsonString()) : null;
                            onChanged(field.JsonPropertyName, array);
                        }),
                        FieldType.Bool => CreateInlineBoolEditor(subField, subValue, newVal =>
                        {
                            itemObj[subField.JsonPropertyName] = newVal is not null ? JsonNode.Parse(newVal.ToJsonString()) : null;
                            onChanged(field.JsonPropertyName, array);
                        }),
                        _ => CreateInlineStringEditor(subField, subValue, newVal =>
                        {
                            itemObj[subField.JsonPropertyName] = newVal is not null ? JsonNode.Parse(newVal.ToJsonString()) : null;
                            onChanged(field.JsonPropertyName, array);
                        }),
                    };
                    subPanel.Children.Add(editor);
                    fieldsPanel.Children.Add(subPanel);
                }

                Grid.SetColumn(fieldsPanel, 0);
                itemGrid.Children.Add(fieldsPanel);

                // Action buttons (move up/down, delete)
                var actionsPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, 0, 0, 0) };

                var moveUpBtn = new Wpf.Ui.Controls.Button
                {
                    Content = "\u25B2",
                    ToolTip = "上へ",
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 0, 2),
                    FontSize = 10,
                    IsEnabled = idx > 0,
                };
                moveUpBtn.Click += (_, _) =>
                {
                    if (idx > 0)
                    {
                        var item = array[idx];
                        array.RemoveAt(idx);
                        array.Insert(idx - 1, JsonHelper.DeepClone(item));
                        RebuildItems();
                        onChanged(field.JsonPropertyName, array);
                    }
                };

                var moveDownBtn = new Wpf.Ui.Controls.Button
                {
                    Content = "\u25BC",
                    ToolTip = "下へ",
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 0, 2),
                    FontSize = 10,
                    IsEnabled = idx < array.Count - 1,
                };
                moveDownBtn.Click += (_, _) =>
                {
                    if (idx < array.Count - 1)
                    {
                        var item = array[idx];
                        array.RemoveAt(idx);
                        array.Insert(idx + 1, JsonHelper.DeepClone(item));
                        RebuildItems();
                        onChanged(field.JsonPropertyName, array);
                    }
                };

                var deleteBtn = new Wpf.Ui.Controls.Button
                {
                    Content = "\u2715",
                    ToolTip = "削除",
                    Padding = new Thickness(6, 2, 6, 2),
                    FontSize = 10,
                };
                deleteBtn.Click += (_, _) =>
                {
                    array.RemoveAt(idx);
                    RebuildItems();
                    onChanged(field.JsonPropertyName, array);
                };

                actionsPanel.Children.Add(moveUpBtn);
                actionsPanel.Children.Add(moveDownBtn);
                actionsPanel.Children.Add(deleteBtn);

                Grid.SetColumn(actionsPanel, 1);
                itemGrid.Children.Add(actionsPanel);

                itemBorder.Child = itemGrid;
                itemsPanel.Children.Add(itemBorder);
            }
        }

        RebuildItems();
        panel.Children.Add(itemsPanel);

        // Add button
        var addBtn = new Wpf.Ui.Controls.Button
        {
            Content = "+ 追加",
            Margin = new Thickness(0, 4, 0, 0),
        };
        addBtn.Click += (_, _) =>
        {
            var newItem = new JsonObject();
            foreach (var subField in field.ArrayItemFields)
            {
                newItem[subField.JsonPropertyName] = GetDefaultForFieldType(subField);
            }
            array.Add(newItem);
            RebuildItems();
            onChanged(field.JsonPropertyName, array);
        };
        panel.Children.Add(addBtn);

        // Count label
        var countLabel = new TextBlock
        {
            Text = $"{array.Count} 件",
            FontSize = 11,
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        };
        panel.Children.Add(countLabel);

        return panel;
    }

    private static UIElement CreateObjectField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel
        {
            Margin = new Thickness(16, 0, 0, 0),
        };

        var obj = value as JsonObject ?? new JsonObject();

        if (field.ObjectFields is not null)
        {
            foreach (var subField in field.ObjectFields)
            {
                var control = CreateControl(subField, obj, (name, val) =>
                {
                    obj[name] = val is not null ? JsonNode.Parse(val.ToJsonString()) : null;
                    onChanged(field.JsonPropertyName, obj);
                });
                if (control is not null)
                    panel.Children.Add(control);
            }
        }
        else
        {
            panel.Children.Add(new TextBlock
            {
                Text = obj.ToJsonString(),
                Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            });
        }

        return panel;
    }

    /// <summary>
    /// IdReference: ComboBox populated with IDs from referenced category.
    /// </summary>
    private static UIElement CreateIdReferenceField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel();

        var combo = new ComboBox
        {
            MinWidth = 250,
            IsEditable = true,
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };

        // Allow empty
        combo.Items.Add("");

        // Load IDs from referenced category
        var loadedCount = 0;
        string? loadError = null;

        if (field.ReferenceCategory is not null)
        {
            try
            {
                var schemaRegistry = App.GetService<SchemaRegistry>();
                var fileService = App.GetService<CatalogFileService>();
                var refSchema = schemaRegistry.Get(field.ReferenceCategory);
                if (refSchema is null)
                {
                    loadError = $"スキーマ '{field.ReferenceCategory}' が見つかりません";
                }
                else
                {
                    var items = fileService.LoadAll(refSchema);
                    var idField = field.ReferenceIdField ?? refSchema.IdField;
                    foreach (var item in items)
                    {
                        try
                        {
                            var id = item.Data[idField]?.GetValue<string>();
                            if (id is not null)
                            {
                                // Show ID + name for readability
                                combo.Items.Add(id);
                                loadedCount++;
                            }
                        }
                        catch
                        {
                            // Skip individual items that fail
                        }
                    }

                    if (items.Count > 0 && loadedCount == 0)
                        loadError = $"{items.Count}件読込済みだがID取得失敗 (idField='{idField}')";
                    else if (items.Count == 0)
                        loadError = $"参照先 '{field.ReferenceCategory}' ({refSchema.CatalogSubPath}) にデータなし";
                }
            }
            catch (Exception ex)
            {
                loadError = $"読込エラー: {ex.Message}";
            }
        }

        panel.Children.Add(combo);

        // Show reference info / error
        var infoText = new TextBlock
        {
            FontSize = 11,
            Margin = new Thickness(0, 2, 0, 0),
        };

        if (loadError is not null)
        {
            infoText.Text = loadError;
            infoText.Foreground = (Brush)Application.Current.FindResource("NeastError");
        }
        else if (field.ReferenceCategory is not null)
        {
            infoText.Text = $"→ {field.ReferenceCategory} ({loadedCount}件)";
            infoText.Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"];
        }
        panel.Children.Add(infoText);

        var currentValue = value?.GetValue<string>() ?? "";
        combo.Text = currentValue;
        if (combo.Items.Contains(currentValue))
            combo.SelectedItem = currentValue;

        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is string selected)
                onChanged(field.JsonPropertyName, selected);
        };

        // Also handle typed text
        combo.LostFocus += (_, _) =>
        {
            onChanged(field.JsonPropertyName, combo.Text);
        };

        return panel;
    }

    /// <summary>
    /// AudioFile: ComboBox populated with audio files from _Content/Audio/{subDir}/ + play button.
    /// </summary>
    private static UIElement CreateAudioFileField(FieldDefinition field, JsonNode? value, Action<string, JsonNode?> onChanged)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };

        var combo = new ComboBox
        {
            MinWidth = 300,
            IsEditable = true,
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };

        // Allow empty
        combo.Items.Add("");

        // Scan audio directory
        var subDir = field.AudioSubDirectory ?? "BGM";
        var settings = App.GetService<AppSettingsService>();
        var audioDir = Path.Combine(settings.CatalogBasePath, "Assets", "_Content", "Audio", subDir);
        var fileCount = 0;

        if (Directory.Exists(audioDir))
        {
            var extensions = new[] { "*.ogg", "*.mp3", "*.wav" };
            var files = new List<string>();
            foreach (var ext in extensions)
            {
                files.AddRange(Directory.GetFiles(audioDir, ext, SearchOption.AllDirectories));
            }

            files.Sort(StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                combo.Items.Add(Path.GetFileName(file));
                fileCount++;
            }
        }

        var currentValue = value?.GetValue<string>() ?? "";
        combo.Text = currentValue;
        if (combo.Items.Contains(currentValue))
            combo.SelectedItem = currentValue;

        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is string selected)
                onChanged(field.JsonPropertyName, selected);
        };

        combo.LostFocus += (_, _) =>
        {
            onChanged(field.JsonPropertyName, combo.Text);
        };

        panel.Children.Add(combo);

        // Play/Stop button
        var playBtn = new Wpf.Ui.Controls.Button
        {
            Content = "\u25B6",
            ToolTip = "試聴",
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(4, 0, 0, 0),
            FontSize = 12,
        };

        playBtn.Click += (_, _) =>
        {
            var audio = App.GetService<AudioPlaybackHelper>();
            if (audio.IsPlaying)
            {
                audio.Stop();
                playBtn.Content = "\u25B6";
                return;
            }

            var fileName = combo.Text;
            if (string.IsNullOrEmpty(fileName)) return;

            // Search file in audio directory
            var filePath = FindAudioFile(audioDir, fileName);
            if (filePath is not null)
            {
                try
                {
                    audio.Play(filePath);
                    playBtn.Content = "\u25A0";
                }
                catch
                {
                    // Ignore playback errors
                }
            }
        };

        panel.Children.Add(playBtn);

        // File count info
        var info = new TextBlock
        {
            Text = $"({fileCount}件)",
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        };
        panel.Children.Add(info);

        return panel;
    }

    /// <summary>
    /// Search for an audio file by name in the directory tree.
    /// </summary>
    private static string? FindAudioFile(string audioDir, string fileName)
    {
        if (!Directory.Exists(audioDir)) return null;

        // Direct match
        var direct = Path.Combine(audioDir, fileName);
        if (File.Exists(direct)) return direct;

        // Search subdirectories
        var extensions = new[] { "*.ogg", "*.mp3", "*.wav" };
        foreach (var ext in extensions)
        {
            foreach (var file in Directory.GetFiles(audioDir, ext, SearchOption.AllDirectories))
            {
                if (string.Equals(Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
                    return file;
            }
        }

        return null;
    }

    // Inline editors for array items
    private static UIElement CreateInlineStringEditor(FieldDefinition field, JsonNode? value, Action<JsonNode?> onChanged)
    {
        // If field has ReferenceCategory, show combo instead
        if (field.ReferenceCategory is not null)
        {
            return CreateInlineIdReferenceEditor(field, value, onChanged);
        }

        var textBox = new Wpf.Ui.Controls.TextBox
        {
            Text = value?.GetValue<string>() ?? "",
            MinWidth = 150,
        };
        textBox.TextChanged += (_, _) => onChanged(textBox.Text);
        return textBox;
    }

    private static UIElement CreateInlineEnumEditor(FieldDefinition field, JsonNode? value, Action<JsonNode?> onChanged)
    {
        var combo = new ComboBox
        {
            MinWidth = 120,
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };
        if (field.EnumValues is not null)
        {
            foreach (var e in field.EnumValues)
                combo.Items.Add(e);
        }
        combo.SelectedItem = value?.GetValue<string>() ?? "";
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is string s) onChanged(s);
        };
        return combo;
    }

    private static UIElement CreateInlineIntEditor(FieldDefinition field, JsonNode? value, Action<JsonNode?> onChanged)
    {
        var numBox = new Wpf.Ui.Controls.NumberBox
        {
            Value = value?.GetValue<int>() ?? 0,
            Minimum = field.MinValue ?? int.MinValue,
            Maximum = field.MaxValue ?? int.MaxValue,
            SpinButtonPlacementMode = Wpf.Ui.Controls.NumberBoxSpinButtonPlacementMode.Compact,
            MinWidth = 100,
        };
        numBox.ValueChanged += (_, _) => onChanged((int)(numBox.Value ?? 0));
        return numBox;
    }

    private static UIElement CreateInlineFloatEditor(FieldDefinition field, JsonNode? value, Action<JsonNode?> onChanged)
    {
        var numBox = new Wpf.Ui.Controls.NumberBox
        {
            Value = value?.GetValue<double>() ?? 0.0,
            Minimum = field.MinValue ?? double.MinValue,
            Maximum = field.MaxValue ?? double.MaxValue,
            SmallChange = 0.1,
            SpinButtonPlacementMode = Wpf.Ui.Controls.NumberBoxSpinButtonPlacementMode.Compact,
            MinWidth = 100,
        };
        numBox.ValueChanged += (_, _) => onChanged(numBox.Value ?? 0.0);
        return numBox;
    }

    private static UIElement CreateInlineBoolEditor(FieldDefinition field, JsonNode? value, Action<JsonNode?> onChanged)
    {
        var check = new CheckBox
        {
            IsChecked = value?.GetValue<bool>() ?? false,
        };
        check.Checked += (_, _) => onChanged(true);
        check.Unchecked += (_, _) => onChanged(false);
        return check;
    }

    private static UIElement CreateInlineIdReferenceEditor(FieldDefinition field, JsonNode? value, Action<JsonNode?> onChanged)
    {
        var combo = new ComboBox
        {
            MinWidth = 150,
            IsEditable = true,
            Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
        };

        combo.Items.Add("");
        if (field.ReferenceCategory is not null)
        {
            try
            {
                var schemaRegistry = App.GetService<SchemaRegistry>();
                var fileService = App.GetService<CatalogFileService>();
                var refSchema = schemaRegistry.Get(field.ReferenceCategory);
                if (refSchema is not null)
                {
                    var items = fileService.LoadAll(refSchema);
                    var idField = field.ReferenceIdField ?? refSchema.IdField;
                    foreach (var item in items)
                    {
                        try
                        {
                            var id = item.Data[idField]?.GetValue<string>();
                            if (id is not null) combo.Items.Add(id);
                        }
                        catch
                        {
                            // Skip individual items
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                combo.ToolTip = $"参照読込エラー: {ex.Message}";
            }
        }

        combo.Text = value?.GetValue<string>() ?? "";
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is string s) onChanged(s);
        };
        combo.LostFocus += (_, _) => onChanged(combo.Text);
        return combo;
    }

    private static JsonNode? GetDefaultForFieldType(FieldDefinition field) => field.Type switch
    {
        FieldType.String or FieldType.TextArea or FieldType.FilePath or FieldType.IdReference or FieldType.AudioFile => (JsonNode)"",
        FieldType.Int => (JsonNode)0,
        FieldType.Float => (JsonNode)0.0,
        FieldType.Bool => (JsonNode)false,
        FieldType.Enum => (JsonNode)(field.EnumValues?.FirstOrDefault() ?? ""),
        _ => (JsonNode)"",
    };
}
