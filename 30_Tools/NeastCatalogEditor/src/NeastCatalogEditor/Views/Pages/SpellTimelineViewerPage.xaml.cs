using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Preview;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.Views.Dialogs;

namespace NeastCatalogEditor.Views.Pages;

public partial class SpellTimelineViewerPage : Page
{
    private readonly string _filePath;
    private readonly JsonObject _data;

    public event Action? BackRequested;

    // Layout constants
    private const double RowHeight = 24;
    private const double StateHeaderHeight = 26;
    private const double BarHeight = 18;
    private const double BarTopMargin = 3;
    private const double MinBarPx = 12;
    private double _pxPerSec = 100;
    private const double PxPerSecMin = 20;
    private const double PxPerSecMax = 600;

    // Detail editing state
    private JsonObject? _editingCtrlJson;
    private Border? _selectedBar;
    private readonly Dictionary<string, TextBox> _fieldEditors = new();

    private enum EditMode { None, Controller, State, Metadata }
    private EditMode _editMode = EditMode.None;
    private JsonObject? _editingStateJson;
    private int _editingStateIndex = -1;

    // Undo/Redo (snapshot-based)
    private readonly Stack<string> _undoStack = new();
    private readonly Stack<string> _redoStack = new();

    // Bar drag state
    private bool _isDraggingBar;
    private Border? _draggingBar;
    private CtrlInfo? _draggingCtrl;
    private double _dragStartMouseX;
    private double _dragStartBarX;
    private double _dragStateStartTime;

    // Preview (Phase B)
    private PreviewContext? _previewContext;
    private SpellPlaybackEngine? _engine;
    private Line? _playheadLine;
    private TimeSpan _lastRenderTime;
    private bool _isSeeking;
    private bool _isDraggingScrub;
    private bool _wasPlayingBeforeScrub;

    public SpellTimelineViewerPage(string filePath, JsonObject data)
    {
        _filePath = filePath;
        _data = data;
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var spellId = _data["spellId"]?.GetValue<string>() ?? "不明";
        var spellName = _data["name"]?.GetValue<string>() ?? "";
        SpellTitle.Text = $"{spellId} — {spellName}";
        SpellSubtitle.Text = _filePath;

        BuildInfoPanel();

        if (_data["shortcut"] is JsonObject)
        {
            TimelineGrid.Visibility = Visibility.Collapsed;
            ShortcutPanel.Visibility = Visibility.Visible;
            BuildShortcutInfo();
        }
        else if (_data["states"] is JsonArray)
        {
            BuildTimeline();
        }

        BuildSummary();
        InitPreview();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
        _engine?.Stop();
    }

    // ─── Scroll Sync ────────────────────────────────────────────────

    private void OnBodyScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        LabelScroller.ScrollToVerticalOffset(e.VerticalOffset);
        RulerCanvas.RenderTransform = new TranslateTransform(-e.HorizontalOffset, 0);
    }

    // ─── Info Panel ─────────────────────────────────────────────────

    private void BuildInfoPanel()
    {
        InfoPanel.Children.Clear();

        var mpCost = _data["mpCost"]?.GetValue<int>() ?? 0;
        InfoPanel.Children.Add(CreateBadge($"MP: {mpCost}", Color.FromRgb(0x42, 0xA5, 0xF5)));

        var tier = _data["tier"]?.GetValue<int>() ?? 0;
        InfoPanel.Children.Add(CreateBadge($"Tier {tier}", Color.FromRgb(0xAB, 0x47, 0xBC)));

        var target = _data["targetType"]?.GetValue<string>() ?? "SingleEnemy";
        var targetLabel = target switch
        {
            "SingleEnemy" => "単体敵", "AllEnemies" => "全体敵",
            "Self" => "自分", "SingleAlly" => "単体味方", "AllAllies" => "全体味方",
            _ => target
        };
        InfoPanel.Children.Add(CreateBadge($"Target: {targetLabel}", Color.FromRgb(0x66, 0xBB, 0x6A)));
    }

    // ─── Shortcut ───────────────────────────────────────────────────

    private void BuildShortcutInfo()
    {
        var shortcut = _data["shortcut"] as JsonObject;
        if (shortcut is null) return;

        var type = shortcut["type"]?.GetValue<string>() ?? "?";
        var typeLabel = type switch
        {
            "attack" => "通常攻撃", "defend" => "防御", "heal" => "回復",
            _ => type
        };

        ShortcutContent.Children.Add(new TextBlock
        {
            Text = "ショートカットスペル",
            FontSize = 16, FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center,
        });
        ShortcutContent.Children.Add(new TextBlock
        {
            Text = $"{typeLabel}  ×{shortcut["multiplier"] ?? 1}",
            FontSize = 13, Margin = new Thickness(0, 8, 0, 0),
            Foreground = (Brush)FindResource("TextFillColorSecondaryBrush"),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
    }

    // ─── Timeline (AviUtl style) ────────────────────────────────────

    // Track state Y ranges for right-click context menu
    private readonly List<(int StateIndex, JsonObject StateJson, double StateStartTime, double YStart, double YEnd)> _stateYRanges = new();

    private void BuildTimeline()
    {
        var statesArray = _data["states"] as JsonArray;
        if (statesArray is null || statesArray.Count == 0) return;

        _stateYRanges.Clear();

        // Parse states
        var states = new List<StateInfo>();
        double cumulativeTime = 0;
        for (int si = 0; si < statesArray.Count; si++)
        {
            if (statesArray[si] is not JsonObject stateObj) continue;
            var info = new StateInfo
            {
                Name = stateObj["name"]?.GetValue<string>() ?? "?",
                Duration = GetDouble(stateObj, "duration"),
                StartTime = cumulativeTime,
                Json = stateObj,
                Index = si,
            };
            var ctrls = stateObj["controllers"] as JsonArray;
            if (ctrls is not null)
            {
                foreach (var ctrlToken in ctrls)
                {
                    if (ctrlToken is not JsonObject ctrlObj) continue;
                    info.Controllers.Add(new CtrlInfo
                    {
                        Type = ctrlObj["type"]?.GetValue<string>() ?? "?",
                        Delay = GetDouble(ctrlObj, "delay"),
                        Duration = EstimateCtrlDuration(ctrlObj),
                        Json = ctrlObj,
                        StateStartTime = cumulativeTime,
                    });
                }
            }
            cumulativeTime += info.Duration;
            states.Add(info);
        }

        double totalDuration = cumulativeTime;
        // Always show at least 60s of timeline, with 2s padding beyond content
        double displayDuration = Math.Max(totalDuration + 2, 60.0);
        double timelineWidth = displayDuration * _pxPerSec + 40;

        // Build ruler (adaptive tick interval based on zoom level)
        BuildRuler(displayDuration, timelineWidth);

        // Build labels + body
        double y = 0;
        foreach (var state in states)
        {
            double stateYStart = y;

            // State header label
            AddStateLabel(state.Name, state.Duration, y, state.Index, state.Json);
            // State header background on body
            AddBodyRect(0, y, timelineWidth, StateHeaderHeight,
                new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)));
            // State boundary line on body
            if (state.StartTime > 0)
            {
                double bx = state.StartTime * _pxPerSec;
                AddBodyLine(bx, 0, bx, 9999, Color.FromArgb(50, 255, 200, 100), true);
            }
            y += StateHeaderHeight;

            // Group controllers by type (same-type on same row)
            var groups = GroupControllersByType(state.Controllers);
            int rowIdx = 0;
            foreach (var (typeName, ctrls) in groups)
            {
                // Label (one row per type group)
                AddControllerLabel(typeName, y);

                // Alternating row background
                if (rowIdx % 2 == 1)
                    AddBodyRect(0, y, timelineWidth, RowHeight,
                        new SolidColorBrush(Color.FromArgb(8, 255, 255, 255)));

                // Horizontal row separator
                AddBodyLine(0, y + RowHeight, timelineWidth, y + RowHeight,
                    Color.FromArgb(15, 255, 255, 255), false);

                // All bars for this type group on the same row
                var barColor = GetBarColor(typeName);
                foreach (var ctrl in ctrls)
                {
                    double barX = (state.StartTime + ctrl.Delay) * _pxPerSec;
                    double barW = Math.Max(ctrl.Duration * _pxPerSec, MinBarPx);
                    AddControllerBar(barX, y + BarTopMargin, barW, barColor, ctrl);
                }

                y += RowHeight;
                rowIdx++;
            }

            // Record state Y range for right-click
            _stateYRanges.Add((state.Index, state.Json, state.StartTime, stateYStart, y));
        }

        // Vertical grid lines (adaptive interval, covering full 60s range)
        double tickInterval = _pxPerSec >= 200 ? 0.1 : _pxPerSec >= 50 ? 0.5 : 1.0;
        double majorInterval = _pxPerSec >= 200 ? 0.5 : _pxPerSec >= 50 ? 1.0 : 5.0;
        for (double t = 0; t <= displayDuration + 0.01; t += tickInterval)
        {
            double x = t * _pxPerSec;
            bool isMajor = Math.Abs(t % majorInterval) < 0.001 ||
                           Math.Abs(t % majorInterval - majorInterval) < 0.001;
            AddBodyLine(x, 0, x, y,
                isMajor ? Color.FromArgb(20, 255, 255, 255) : Color.FromArgb(8, 255, 255, 255),
                false);
        }

        // End marker
        {
            double endX = totalDuration * _pxPerSec;
            AddBodyLine(endX, 0, endX, y, Color.FromArgb(60, 255, 100, 100), false);
        }

        // Playhead line (red, on top of everything)
        _playheadLine = new Line
        {
            X1 = 0, Y1 = 0, X2 = 0, Y2 = y,
            Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0x40, 0x40)),
            StrokeThickness = 1.5,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
        };
        BodyCanvas.Children.Add(_playheadLine);

        BodyCanvas.Width = timelineWidth;
        BodyCanvas.Height = y;

        // Enable click/drag-to-seek on canvas background
        BodyCanvas.Background = Brushes.Transparent; // needed for hit testing
        BodyCanvas.MouseLeftButtonDown -= OnTimelineSeekClick;
        BodyCanvas.MouseLeftButtonDown += OnTimelineSeekClick;
        BodyCanvas.MouseMove -= OnTimelineMouseMove;
        BodyCanvas.MouseMove += OnTimelineMouseMove;
        BodyCanvas.MouseLeftButtonUp -= OnTimelineMouseUp;
        BodyCanvas.MouseLeftButtonUp += OnTimelineMouseUp;

        // Ctrl+Wheel zoom
        BodyScroller.PreviewMouseWheel -= OnTimelineZoom;
        BodyScroller.PreviewMouseWheel += OnTimelineZoom;

        // Right-click context menu
        BodyCanvas.MouseRightButtonDown -= OnTimelineRightClick;
        BodyCanvas.MouseRightButtonDown += OnTimelineRightClick;
    }

    /// <summary>Group controllers by type, preserving first-appearance order.</summary>
    private static List<(string Type, List<CtrlInfo> Ctrls)> GroupControllersByType(List<CtrlInfo> controllers)
    {
        var groups = new List<(string Type, List<CtrlInfo> Ctrls)>();
        var seen = new Dictionary<string, int>();
        foreach (var ctrl in controllers)
        {
            if (seen.TryGetValue(ctrl.Type, out int idx))
                groups[idx].Ctrls.Add(ctrl);
            else
            {
                seen[ctrl.Type] = groups.Count;
                groups.Add((ctrl.Type, new List<CtrlInfo> { ctrl }));
            }
        }
        return groups;
    }

    // ─── Ruler ──────────────────────────────────────────────────────

    private void BuildRuler(double totalDuration, double timelineWidth)
    {
        RulerCanvas.Width = timelineWidth;
        var tickBrush = new SolidColorBrush(Color.FromArgb(120, 200, 200, 200));
        var labelBrush = new SolidColorBrush(Color.FromArgb(180, 200, 200, 200));

        // Adaptive tick interval based on zoom level
        double tickInterval = _pxPerSec >= 200 ? 0.1 : _pxPerSec >= 50 ? 0.5 : 1.0;
        double majorInterval = _pxPerSec >= 200 ? 0.5 : _pxPerSec >= 50 ? 1.0 : 5.0;

        for (double t = 0; t <= totalDuration + 0.01; t += tickInterval)
        {
            double x = t * _pxPerSec;
            bool isMajor = Math.Abs(t % majorInterval) < 0.001 ||
                           Math.Abs(t % majorInterval - majorInterval) < 0.001;

            var tick = new Line
            {
                X1 = x, Y1 = isMajor ? 8 : 18,
                X2 = x, Y2 = 28,
                Stroke = tickBrush,
                StrokeThickness = isMajor ? 1 : 0.5,
            };
            RulerCanvas.Children.Add(tick);

            if (isMajor)
            {
                var format = totalDuration >= 10 ? $"{t:F0}s" : $"{t:F1}s";
                var label = new TextBlock
                {
                    Text = format,
                    FontSize = 9,
                    Foreground = labelBrush,
                };
                Canvas.SetLeft(label, x + 2);
                Canvas.SetTop(label, 0);
                RulerCanvas.Children.Add(label);
            }
        }

        // Enable click/drag-to-seek on ruler
        RulerCanvas.Background = Brushes.Transparent;
        RulerCanvas.MouseLeftButtonDown -= OnRulerSeekClick;
        RulerCanvas.MouseLeftButtonDown += OnRulerSeekClick;
        RulerCanvas.MouseMove -= OnRulerMouseMove;
        RulerCanvas.MouseMove += OnRulerMouseMove;
        RulerCanvas.MouseLeftButtonUp -= OnRulerMouseUp;
        RulerCanvas.MouseLeftButtonUp += OnRulerMouseUp;
    }

    // ─── Label Panel ────────────────────────────────────────────────

    private void AddStateLabel(string name, double duration, double y, int stateIndex, JsonObject stateJson)
    {
        var durationText = duration > 0 ? $" ({duration:F1}s)" : " (sync)";
        var border = new Border
        {
            Height = StateHeaderHeight,
            Padding = new Thickness(8, 0, 2, 0),
            Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // State name (clickable for editing)
        var namePanel = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand };
        var tb = new TextBlock
        {
            FontSize = 11, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xCA, 0x28)),
        };
        tb.Inlines.Add(new System.Windows.Documents.Run($"▼ {name}"));
        tb.Inlines.Add(new System.Windows.Documents.Run(durationText)
        {
            Foreground = (Brush)FindResource("TextFillColorTertiaryBrush"),
            FontWeight = FontWeights.Normal,
        });
        namePanel.Child = tb;
        namePanel.MouseLeftButtonDown += (s, e) => { OnStateClick(stateJson, stateIndex); e.Handled = true; };
        Grid.SetColumn(namePanel, 0);
        grid.Children.Add(namePanel);

        // + button (add controller)
        var addBtn = new Border
        {
            Width = 18, Height = 18,
            CornerRadius = new CornerRadius(2),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            ToolTip = "コントローラ追加",
            Margin = new Thickness(2, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "+", FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(180, 100, 200, 100)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            }
        };
        addBtn.MouseEnter += (s, _) => addBtn.Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
        addBtn.MouseLeave += (s, _) => addBtn.Background = Brushes.Transparent;
        addBtn.MouseLeftButtonDown += (s, e) => { OnAddController(stateJson); e.Handled = true; };
        Grid.SetColumn(addBtn, 1);
        grid.Children.Add(addBtn);

        // x button (delete state)
        var delBtn = new Border
        {
            Width = 18, Height = 18,
            CornerRadius = new CornerRadius(2),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            ToolTip = "ステート削除",
            Margin = new Thickness(2, 0, 2, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "x", FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 100, 100)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            }
        };
        delBtn.MouseEnter += (s, _) => delBtn.Background = new SolidColorBrush(Color.FromArgb(30, 255, 100, 100));
        delBtn.MouseLeave += (s, _) => delBtn.Background = Brushes.Transparent;
        delBtn.MouseLeftButtonDown += (s, e) => { OnDeleteState(stateIndex); e.Handled = true; };
        Grid.SetColumn(delBtn, 2);
        grid.Children.Add(delBtn);

        border.Child = grid;
        LabelPanel.Children.Add(border);
    }

    private void AddControllerLabel(string typeName, double y)
    {
        var color = GetBarColor(typeName);
        var border = new Border
        {
            Height = RowHeight,
            Padding = new Thickness(16, 0, 4, 0),
        };
        border.Child = new TextBlock
        {
            Text = typeName.Replace("Ctrl", ""),
            FontSize = 10,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = new SolidColorBrush(color),
        };
        LabelPanel.Children.Add(border);
    }

    // ─── Body Canvas Elements ───────────────────────────────────────

    private void AddBodyRect(double x, double y, double w, double h, Brush fill)
    {
        var rect = new Rectangle { Width = w, Height = h, Fill = fill };
        Canvas.SetLeft(rect, x);
        Canvas.SetTop(rect, y);
        BodyCanvas.Children.Add(rect);
    }

    private void AddBodyLine(double x1, double y1, double x2, double y2, Color color, bool dashed)
    {
        var line = new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = 0.5,
        };
        if (dashed) line.StrokeDashArray = new DoubleCollection { 4, 3 };
        BodyCanvas.Children.Add(line);
    }

    private void AddControllerBar(double x, double y, double w, Color color, CtrlInfo ctrl)
    {
        var fill = new SolidColorBrush(Color.FromArgb(200, color.R, color.G, color.B));
        var border = new Border
        {
            Width = w,
            Height = BarHeight,
            Background = fill,
            CornerRadius = new CornerRadius(3),
            BorderBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)),
            BorderThickness = new Thickness(0.5),
            ToolTip = BuildBarTooltip(ctrl),
            Cursor = Cursors.Hand,
        };

        // Show type name inside bar if wide enough
        if (w > 60)
        {
            border.Child = new TextBlock
            {
                Text = ctrl.Type.Replace("Ctrl", ""),
                FontSize = 9,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
        }

        // Hover + click/drag + right-click
        border.MouseEnter += (s, e) => { if (!_isDraggingBar) border.Opacity = 1.0; };
        border.MouseLeave += (s, e) => { if (border != _selectedBar && !_isDraggingBar) border.Opacity = 0.85; };
        border.MouseLeftButtonDown += (s, e) =>
        {
            OnBarClick(ctrl, border);
            BeginBarDrag(ctrl, border, e.GetPosition(BodyCanvas).X);
            e.Handled = true;
        };
        border.MouseRightButtonDown += (s, e) =>
        {
            OnBarClick(ctrl, border);
            ShowBarContextMenu(ctrl, border);
            e.Handled = true;
        };
        border.Opacity = 0.85;

        Canvas.SetLeft(border, x);
        Canvas.SetTop(border, y);
        BodyCanvas.Children.Add(border);
    }

    private static object BuildBarTooltip(CtrlInfo ctrl)
    {
        var sp = new StackPanel { MaxWidth = 300 };
        sp.Children.Add(new TextBlock
        {
            Text = ctrl.Type,
            FontWeight = FontWeights.Bold, FontSize = 12,
        });
        sp.Children.Add(new TextBlock
        {
            Text = $"Delay: {ctrl.Delay:F2}s    Duration: {ctrl.Duration:F2}s",
            FontSize = 11, Margin = new Thickness(0, 2, 0, 0),
            Foreground = Brushes.Gray,
        });

        // Key params
        var paramParts = new List<string>();
        foreach (var prop in ctrl.Json)
        {
            if (prop.Key is "type" or "delay") continue;
            var val = prop.Value?.ToString() ?? "";
            if (val.Length > 50) val = val[..50] + "...";
            paramParts.Add($"{prop.Key}: {val}");
        }
        if (paramParts.Count > 0)
        {
            sp.Children.Add(new TextBlock
            {
                Text = string.Join("\n", paramParts),
                FontSize = 10, Margin = new Thickness(0, 4, 0, 0),
                Foreground = Brushes.LightGray,
            });
        }
        return sp;
    }

    // ─── State/Controller Add/Delete ────────────────────────────────

    private void OnAddController(JsonObject stateJson)
    {
        var dialog = new NewControllerDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.SelectedType is null) return;

        var defaultCtrl = SpellControllerDefaults.CreateDefault(dialog.SelectedType);
        PushUndo();

        var controllers = stateJson["controllers"] as JsonArray;
        if (controllers is null)
        {
            controllers = new JsonArray();
            stateJson["controllers"] = controllers;
        }
        controllers.Add(defaultCtrl);

        SaveToFile();
        RebuildTimeline();
    }

    private void OnDeleteState(int stateIndex)
    {
        var statesArray = _data["states"] as JsonArray;
        if (statesArray is null || stateIndex < 0 || stateIndex >= statesArray.Count) return;

        var stateName = (statesArray[stateIndex] as JsonObject)?["name"]?.GetValue<string>() ?? "?";
        var result = MessageBox.Show(
            $"ステート「{stateName}」を削除しますか？",
            "確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        PushUndo();
        statesArray.RemoveAt(stateIndex);
        SaveToFile();
        RebuildTimeline();
    }

    private void OnAddState(object sender, RoutedEventArgs e)
    {
        var statesArray = _data["states"] as JsonArray;
        if (statesArray is null)
        {
            statesArray = new JsonArray();
            _data["states"] = statesArray;
        }

        PushUndo();
        var newState = new JsonObject
        {
            ["name"] = $"state_{statesArray.Count}",
            ["duration"] = 0.0,
            ["controllers"] = new JsonArray(),
        };
        statesArray.Add(newState);

        // If this was a shortcut spell, switch to states mode
        if (_data.ContainsKey("shortcut"))
        {
            _data.Remove("shortcut");
            TimelineGrid.Visibility = Visibility.Visible;
            ShortcutPanel.Visibility = Visibility.Collapsed;
        }

        SaveToFile();
        RebuildTimeline();
    }

    private void OnEditMetadata(object sender, RoutedEventArgs e)
    {
        DeselectBar();
        _editMode = EditMode.Metadata;
        _editingCtrlJson = null;
        _editingStateJson = null;
        _editingStateIndex = -1;

        ShowMetadataDetail();
    }

    private void OnStateClick(JsonObject stateJson, int stateIndex)
    {
        DeselectBar();
        _editMode = EditMode.State;
        _editingStateJson = stateJson;
        _editingStateIndex = stateIndex;
        _editingCtrlJson = null;

        ShowStateDetail(stateJson);
    }

    private void DeselectBar()
    {
        if (_selectedBar is not null)
        {
            _selectedBar.BorderBrush = DefaultBorderBrush;
            _selectedBar.BorderThickness = new Thickness(0.5);
            _selectedBar.Opacity = 0.85;
            _selectedBar = null;
        }
    }

    // ─── Detail Panel ─────────────────────────────────────────────

    private static readonly SolidColorBrush SelectedBorderBrush = new(Colors.White);
    private static readonly SolidColorBrush DefaultBorderBrush = new(Color.FromArgb(80, 255, 255, 255));

    private void OnBarClick(CtrlInfo ctrl, Border bar)
    {
        // Deselect previous
        DeselectBar();

        // Select new
        _selectedBar = bar;
        _editingCtrlJson = ctrl.Json;
        _editMode = EditMode.Controller;
        _editingStateJson = null;
        _editingStateIndex = -1;
        bar.BorderBrush = SelectedBorderBrush;
        bar.BorderThickness = new Thickness(2);
        bar.Opacity = 1.0;

        ShowControllerDetail(ctrl);
    }

    private void ShowControllerDetail(CtrlInfo ctrl)
    {
        DetailTitle.Text = ctrl.Type.Replace("Ctrl", "");
        DetailFields.Children.Clear();
        _fieldEditors.Clear();
        DetailDeleteButton.Content = "削除";
        DetailDeleteButton.Visibility = Visibility.Visible;

        // D-4: Show Japanese description
        var desc = GetControllerDescription(ctrl.Type);
        if (!string.IsNullOrEmpty(desc))
        {
            DetailFields.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromRgb(0x90, 0xCA, 0xF9)),
                Margin = new Thickness(0, 0, 0, 8),
            });
        }

        foreach (var prop in ctrl.Json)
        {
            if (prop.Key == "type") continue;

            var label = new TextBlock
            {
                Text = prop.Key,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 8, 0, 2),
                Foreground = (Brush)FindResource("TextFillColorSecondaryBrush"),
            };
            DetailFields.Children.Add(label);

            // Color object -> show as "r, g, b, a" in single textbox
            if (prop.Value is JsonObject colorObj && colorObj.ContainsKey("r"))
            {
                var r = GetDouble(colorObj, "r");
                var g = GetDouble(colorObj, "g");
                var b = GetDouble(colorObj, "b");
                var a = colorObj.ContainsKey("a") ? GetDouble(colorObj, "a") : 1.0;

                var colorText = $"{r:F2}, {g:F2}, {b:F2}, {a:F2}";
                var textBox = CreateFieldTextBox(colorText);
                // Color preview swatch
                var preview = new Border
                {
                    Width = 16, Height = 16,
                    CornerRadius = new CornerRadius(3),
                    Background = new SolidColorBrush(Color.FromScRgb((float)a, (float)r, (float)g, (float)b)),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(preview);
                row.Children.Add(textBox);
                textBox.Width = 200;
                DetailFields.Children.Add(row);
                _fieldEditors[prop.Key] = textBox;
            }
            else
            {
                var val = prop.Value?.ToString() ?? "";
                // Clean up JSON formatting for simple values
                if (prop.Value is JsonValue jv) val = jv.ToString();
                var textBox = CreateFieldTextBox(val);
                DetailFields.Children.Add(textBox);
                _fieldEditors[prop.Key] = textBox;
            }
        }

        DetailPanel.Visibility = Visibility.Visible;
    }

    private void ShowStateDetail(JsonObject stateJson)
    {
        DetailTitle.Text = "ステート設定";
        DetailFields.Children.Clear();
        _fieldEditors.Clear();
        DetailDeleteButton.Content = "ステート削除";
        DetailDeleteButton.Visibility = Visibility.Visible;

        AddDetailField("name", stateJson["name"]?.GetValue<string>() ?? "");
        AddDetailField("duration", GetDouble(stateJson, "duration").ToString("F2"));

        DetailPanel.Visibility = Visibility.Visible;
    }

    private void ShowMetadataDetail()
    {
        DetailTitle.Text = "スペル設定";
        DetailFields.Children.Clear();
        _fieldEditors.Clear();
        DetailDeleteButton.Visibility = Visibility.Collapsed;

        AddDetailField("name", _data["name"]?.GetValue<string>() ?? "");
        AddDetailField("mpCost", (_data["mpCost"]?.GetValue<int>() ?? 0).ToString());
        AddDetailField("tier", (_data["tier"]?.GetValue<int>() ?? 0).ToString());
        AddDetailField("targetType", _data["targetType"]?.GetValue<string>() ?? "SingleEnemy");

        DetailPanel.Visibility = Visibility.Visible;
    }

    private void AddDetailField(string key, string value)
    {
        DetailFields.Children.Add(new TextBlock
        {
            Text = key,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 8, 0, 2),
            Foreground = (Brush)FindResource("TextFillColorSecondaryBrush"),
        });
        var textBox = CreateFieldTextBox(value);
        DetailFields.Children.Add(textBox);
        _fieldEditors[key] = textBox;
    }

    private TextBox CreateFieldTextBox(string text)
    {
        var tb = new TextBox
        {
            Text = text,
            FontSize = 12,
            Padding = new Thickness(6, 4, 6, 4),
            Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
            Foreground = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderThickness = new Thickness(1),
        };
        tb.TextChanged += OnFieldTextChanged;
        return tb;
    }

    /// <summary>Live-preview: apply field edits to JSON and refresh engine without saving to file.</summary>
    private void OnFieldTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_editingCtrlJson is null || _editMode != EditMode.Controller) return;

        ApplyFieldsToJson(_editingCtrlJson);
        _engine?.RefreshData();
    }

    /// <summary>Write current field editor values into the target JsonObject.</summary>
    private void ApplyFieldsToJson(JsonObject target)
    {
        foreach (var (key, textBox) in _fieldEditors)
        {
            var text = textBox.Text.Trim();

            // Color object "r, g, b, a"
            if (target[key] is JsonObject colorObj && colorObj.ContainsKey("r"))
            {
                var parts = text.Split(',');
                if (parts.Length >= 3)
                {
                    if (double.TryParse(parts[0].Trim(), out var r)) colorObj["r"] = r;
                    if (double.TryParse(parts[1].Trim(), out var g)) colorObj["g"] = g;
                    if (double.TryParse(parts[2].Trim(), out var b)) colorObj["b"] = b;
                    if (parts.Length >= 4 && double.TryParse(parts[3].Trim(), out var a))
                        colorObj["a"] = a;
                }
                continue;
            }

            // Try number, bool, then string
            if (double.TryParse(text, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var dVal))
            {
                if (!text.Contains('.') && dVal >= int.MinValue && dVal <= int.MaxValue)
                    target[key] = (int)dVal;
                else
                    target[key] = dVal;
            }
            else if (bool.TryParse(text, out var bVal))
                target[key] = bVal;
            else
                target[key] = text;
        }
    }

    private void OnDetailClose(object sender, RoutedEventArgs e)
    {
        DetailPanel.Visibility = Visibility.Collapsed;
        DeselectBar();
        _editMode = EditMode.None;
        _editingCtrlJson = null;
        _editingStateJson = null;
        _editingStateIndex = -1;
        _fieldEditors.Clear();
    }

    private void OnDetailSave(object sender, RoutedEventArgs e)
    {
        switch (_editMode)
        {
            case EditMode.Controller:
                SaveControllerDetail();
                break;
            case EditMode.State:
                SaveStateDetail();
                break;
            case EditMode.Metadata:
                SaveMetadataDetail();
                break;
        }
    }

    private void SaveControllerDetail()
    {
        if (_editingCtrlJson is null) return;
        PushUndo();
        ApplyFieldsToJson(_editingCtrlJson);
        SaveToFile();
        RebuildTimeline();
    }

    private void SaveStateDetail()
    {
        if (_editingStateJson is null) return;
        PushUndo();

        if (_fieldEditors.TryGetValue("name", out var nameBox))
            _editingStateJson["name"] = nameBox.Text.Trim();

        if (_fieldEditors.TryGetValue("duration", out var durBox) &&
            double.TryParse(durBox.Text.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var dur))
            _editingStateJson["duration"] = dur;

        SaveToFile();
        RebuildTimeline();
    }

    private void SaveMetadataDetail()
    {
        PushUndo();

        if (_fieldEditors.TryGetValue("name", out var nameBox))
            _data["name"] = nameBox.Text.Trim();

        if (_fieldEditors.TryGetValue("mpCost", out var mpBox) &&
            int.TryParse(mpBox.Text.Trim(), out var mp))
            _data["mpCost"] = mp;

        if (_fieldEditors.TryGetValue("tier", out var tierBox) &&
            int.TryParse(tierBox.Text.Trim(), out var tier))
            _data["tier"] = tier;

        if (_fieldEditors.TryGetValue("targetType", out var targetBox))
            _data["targetType"] = targetBox.Text.Trim();

        SaveToFile();

        // Update header display
        var spellId = _data["spellId"]?.GetValue<string>() ?? "不明";
        var spellName = _data["name"]?.GetValue<string>() ?? "";
        SpellTitle.Text = $"{spellId} — {spellName}";
        BuildInfoPanel();
    }

    private void OnDetailDelete(object sender, RoutedEventArgs e)
    {
        if (_editMode == EditMode.Controller && _editingCtrlJson is not null)
            DeleteController(_editingCtrlJson, confirm: true);
        else if (_editMode == EditMode.State && _editingStateIndex >= 0)
            OnDeleteState(_editingStateIndex);
    }

    /// <summary>Delete selected controller via DELETE key (called from window).</summary>
    public void DeleteSelectedController()
    {
        if (_editMode == EditMode.Controller && _editingCtrlJson is not null)
            DeleteController(_editingCtrlJson, confirm: false);
    }

    private void DeleteController(JsonObject ctrlJson, bool confirm)
    {
        var statesArray = _data["states"] as JsonArray;
        if (statesArray is null) return;

        foreach (var stateToken in statesArray)
        {
            if (stateToken is not JsonObject stateObj) continue;
            if (stateObj["controllers"] is not JsonArray ctrls) continue;

            for (int i = 0; i < ctrls.Count; i++)
            {
                if (!ReferenceEquals(ctrls[i], ctrlJson)) continue;

                if (confirm)
                {
                    var typeName = ctrlJson["type"]?.GetValue<string>() ?? "?";
                    var result = MessageBox.Show(
                        $"コントローラ「{typeName}」を削除しますか？",
                        "確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result != MessageBoxResult.Yes) return;
                }

                PushUndo();
                ctrls.RemoveAt(i);
                _editingCtrlJson = null;
                _editMode = EditMode.None;
                DetailPanel.Visibility = Visibility.Collapsed;
                SaveToFile();
                RebuildTimeline();
                return;
            }
        }
    }

    private void ShowBarContextMenu(CtrlInfo ctrl, Border bar)
    {
        var menu = new ContextMenu();

        var deleteItem = new MenuItem { Header = "削除" };
        deleteItem.Click += (_, _) => DeleteController(ctrl.Json, confirm: false);
        menu.Items.Add(deleteItem);

        var duplicateItem = new MenuItem { Header = "複製" };
        duplicateItem.Click += (_, _) => DuplicateController(ctrl.Json);
        menu.Items.Add(duplicateItem);

        bar.ContextMenu = menu;
        menu.IsOpen = true;
    }

    private void DuplicateController(JsonObject ctrlJson)
    {
        var statesArray = _data["states"] as JsonArray;
        if (statesArray is null) return;

        foreach (var stateToken in statesArray)
        {
            if (stateToken is not JsonObject stateObj) continue;
            if (stateObj["controllers"] is not JsonArray ctrls) continue;

            for (int i = 0; i < ctrls.Count; i++)
            {
                if (!ReferenceEquals(ctrls[i], ctrlJson)) continue;

                PushUndo();
                var clone = JsonNode.Parse(ctrlJson.ToJsonString())!.AsObject();
                // Shift delay slightly so it doesn't overlap exactly
                var delay = clone["delay"]?.GetValue<double>() ?? 0;
                clone["delay"] = Math.Round((delay + 0.05) * 100) / 100;
                ctrls.Insert(i + 1, clone);
                SaveToFile();
                RebuildTimeline();
                return;
            }
        }
    }

    // ─── Undo/Redo ──────────────────────────────────────────────

    private void PushUndo()
    {
        _undoStack.Push(_data.ToJsonString());
        _redoStack.Clear();
    }

    public void Undo()
    {
        if (_undoStack.Count == 0) return;
        _redoStack.Push(_data.ToJsonString());
        RestoreFromSnapshot(_undoStack.Pop());
    }

    public void Redo()
    {
        if (_redoStack.Count == 0) return;
        _undoStack.Push(_data.ToJsonString());
        RestoreFromSnapshot(_redoStack.Pop());
    }

    private void RestoreFromSnapshot(string json)
    {
        var parsed = JsonNode.Parse(json) as JsonObject;
        if (parsed is null) return;

        // Clear and repopulate _data in place
        foreach (var key in _data.Select(p => p.Key).ToList())
            _data.Remove(key);
        foreach (var (key, value) in parsed)
            _data[key] = value is null ? null : JsonNode.Parse(value.ToJsonString());

        SaveToFile();
        RebuildTimeline();

        // Update header
        var spellId = _data["spellId"]?.GetValue<string>() ?? "不明";
        var spellName = _data["name"]?.GetValue<string>() ?? "";
        SpellTitle.Text = $"{spellId} — {spellName}";
        BuildInfoPanel();
        BuildSummary();
    }

    // ─── File I/O ────────────────────────────────────────────────

    private void SaveToFile()
    {
        // Read the full file (array wrapper: { "spells": [...] })
        var root = Helpers.JsonHelper.ParseFile(_filePath);
        if (root is not JsonObject rootObj) return;

        var spellId = _data["spellId"]?.GetValue<string>();
        if (spellId is null) return;

        var spellsArray = rootObj["spells"] as JsonArray;
        if (spellsArray is null) return;

        // Find and replace the matching spell
        for (int i = 0; i < spellsArray.Count; i++)
        {
            if (spellsArray[i] is JsonObject spell &&
                spell["spellId"]?.GetValue<string>() == spellId)
            {
                // Deep clone _data to detach from current tree, then insert
                var clone = JsonNode.Parse(_data.ToJsonString());
                spellsArray.RemoveAt(i);
                spellsArray.Insert(i, clone);
                break;
            }
        }

        Helpers.JsonHelper.SaveFile(_filePath, rootObj);
    }

    private void RebuildTimeline()
    {
        // Clear all timeline elements
        LabelPanel.Children.Clear();
        BodyCanvas.Children.Clear();
        RulerCanvas.Children.Clear();

        // Reset detail panel state
        _selectedBar = null;
        _editingCtrlJson = null;
        _editingStateJson = null;
        _editingStateIndex = -1;
        _editMode = EditMode.None;
        _fieldEditors.Clear();
        DetailPanel.Visibility = Visibility.Collapsed;

        // Rebuild
        if (_data["states"] is JsonArray)
            BuildTimeline();

        BuildSummary();

        // Refresh playback engine (preserves current time position)
        _engine?.RefreshData();
        UpdateTimeDisplay();
    }

    // ─── Summary ────────────────────────────────────────────────────

    private void BuildSummary()
    {
        var states = _data["states"] as JsonArray;
        if (states is null)
        {
            SummaryText.Text = "ショートカットスペル（ステートなし）";
            return;
        }
        double totalDuration = 0;
        int totalControllers = 0;
        foreach (var st in states)
        {
            if (st is not JsonObject so) continue;
            totalDuration += GetDouble(so, "duration");
            if (so["controllers"] is JsonArray c) totalControllers += c.Count;
        }
        var summary = $"合計: {totalDuration:F1}s    States: {states.Count}    Controllers: {totalControllers}";
        var warnings = BuildValidationWarnings();
        if (!string.IsNullOrEmpty(warnings))
            summary += $"    ⚠ {warnings}";
        SummaryText.Text = summary;
    }

    // ─── Colors ─────────────────────────────────────────────────────

    private static Color GetBarColor(string type) => type switch
    {
        "HitDefCtrl" or "HitApplyCtrl" or "KnockbackCtrl" or "DamageShakeCtrl" or "SlashEffectCtrl"
            => Color.FromRgb(0xEF, 0x53, 0x50),
        "CameraFocusCtrl" or "CameraPanCtrl" or "CameraReturnCtrl" or "CameraZoomCtrl" or "CutInCtrl"
            => Color.FromRgb(0x26, 0xC6, 0xDA),
        "ChargeParticlesCtrl" or "ChargeBallCtrl" or "ShockwaveCtrl" or "DebrisCtrl"
            or "HemisphereCtrl" or "MeteorRainCtrl" or "BloomPulseCtrl"
            => Color.FromRgb(0x42, 0xA5, 0xF5),
        "ScreenShakeCtrl" or "ScreenFlashCtrl" or "DimUnitsCtrl" or "RestoreUnitsCtrl"
            => Color.FromRgb(0xAB, 0x47, 0xBC),
        "PlaySndCtrl" => Color.FromRgb(0xFF, 0xCA, 0x28),
        "HealDefCtrl" or "PartyHealCtrl" => Color.FromRgb(0x66, 0xBB, 0x6A),
        "DefendDefCtrl" => Color.FromRgb(0x78, 0x90, 0x9C),
        "UnitGlowCtrl" or "UnitTremorCtrl" or "TargetFlashCtrl" or "PartyGlowCtrl"
            or "AfterImageCtrl" or "AuraCtrl" or "AoEEffectCtrl" or "WeatherCtrl"
            or "StatusVisualCtrl" or "WeaknessPopupCtrl"
            => Color.FromRgb(0x7E, 0x57, 0xC2),
        "AnimCtrl" => Color.FromRgb(0xFF, 0xA7, 0x26),
        "WaitCtrl" or "SuperPauseCtrl" or "HitStopCtrl" => Color.FromRgb(0x90, 0xA4, 0xAE),
        "ProjectileCtrl" or "BeamCtrl" => Color.FromRgb(0x29, 0xB6, 0xF6),
        _ => Color.FromRgb(0xB0, 0xBE, 0xC5),
    };

    // ─── Helpers ────────────────────────────────────────────────────

    private static double GetDouble(JsonObject obj, string key)
    {
        var val = obj[key];
        if (val is null) return 0;
        return val.GetValue<double>();
    }

    private static double EstimateCtrlDuration(JsonObject ctrl)
    {
        // Direct duration
        if (ctrl["duration"] is JsonValue d) return d.GetValue<double>();

        // Compound durations
        double total = 0;
        foreach (var key in new[] { "expandDuration", "collapseDuration" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        foreach (var key in new[] { "extendDuration", "sustainDuration" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        foreach (var key in new[] { "lungeDuration", "returnDuration" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        foreach (var key in new[] { "zoomInTime", "holdTime", "zoomOutTime" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        return 0.05; // instant controller — minimum visual width
    }

    private static Border CreateBadge(string text, Color color) => new()
    {
        Background = new SolidColorBrush(Color.FromArgb(40, color.R, color.G, color.B)),
        CornerRadius = new CornerRadius(4),
        Padding = new Thickness(6, 2, 6, 2),
        Margin = new Thickness(0, 0, 6, 0),
        Child = new TextBlock
        {
            Text = text, FontSize = 11,
            Foreground = new SolidColorBrush(color),
        }
    };

    private void OnBackClick(object sender, RoutedEventArgs e) => BackRequested?.Invoke();

    // ─── Preview (Phase B) ───────────────────────────────────────────

    private void InitPreview()
    {
        // Setup PreviewContext with canvas layer references from XAML
        _previewContext = new PreviewContext
        {
            BgLayer = PreviewBgLayer,
            UnitLayer = PreviewUnitLayer,
            EffectLayer = PreviewEffectLayer,
            OverlayLayer = PreviewOverlayLayer,
            UiLayer = PreviewUiLayer,
            WorldCanvas = PreviewWorldCanvas,
        };

        // Background
        PreviewBgLayer.Children.Add(new Rectangle
        {
            Width = PreviewContext.SCREEN_WIDTH,
            Height = PreviewContext.SCREEN_HEIGHT,
            Fill = new SolidColorBrush(Color.FromRgb(0x0D, 0x0D, 0x1A)),
        });

        // D-1: Try to load character sprites from Battle folder
        var attackerId = GuessAttackerCharacterId();
        var attacker = TryCreateSpriteUnit(attackerId, Color.FromRgb(0x42, 0xA5, 0xF5), "ATK");
        _previewContext.AttackerElement = attacker;
        PreviewUnitLayer.Children.Add(attacker);

        var target = TryCreateSpriteUnit("test_goblin", Color.FromRgb(0xEF, 0x53, 0x50), "TGT");
        _previewContext.TargetElement = target;
        PreviewUnitLayer.Children.Add(target);

        // Position units
        _previewContext.UpdateUnitPositions();

        // Create playback engine
        _engine = new SpellPlaybackEngine(_data, _previewContext);
        _engine.TimeChanged += OnEngineTimeChanged;

        // Update time display
        UpdateTimeDisplay();

        // Hook rendering loop
        _lastRenderTime = TimeSpan.Zero;
        CompositionTarget.Rendering += OnRendering;
    }

    /// <summary>D-1: Guess attacker character ID from the spell file path.</summary>
    private string GuessAttackerCharacterId()
    {
        var fileName = System.IO.Path.GetFileNameWithoutExtension(_filePath);
        // Character-named files: hero.json, dia.json, chehi.json, etc.
        var nonCharacterFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "boss", "midboss", "basic", "shared", "showcase", "test" };
        return nonCharacterFiles.Contains(fileName) ? "hero" : fileName;
    }

    /// <summary>D-1: Create a sprite Image element, falling back to placeholder.</summary>
    private FrameworkElement TryCreateSpriteUnit(string characterId, Color fallbackColor, string fallbackLabel)
    {
        var settings = App.GetService<AppSettingsService>();
        var basePath = settings.CatalogBasePath;
        if (!string.IsNullOrEmpty(basePath))
        {
            var spriteDir = System.IO.Path.Combine(basePath, "Assets", "_Content", "Images",
                "Characters", "Battle", characterId);
            var pngPath = FindFirstPng(spriteDir);
            if (pngPath is not null)
            {
                var bmp = SpriteImageHelper.LoadImage(pngPath);
                if (bmp is not null)
                    return CreateSpriteElement(bmp);
            }
        }
        return CreateUnitPlaceholder(fallbackColor, fallbackLabel);
    }

    /// <summary>D-1: Recursively find the first PNG in a directory.</summary>
    private static string? FindFirstPng(string dir)
    {
        if (!Directory.Exists(dir)) return null;
        // Prefer common patterns: Stand/0001.png, default/0000/0.png
        foreach (var sub in new[] { "Stand", "default" })
        {
            var subDir = System.IO.Path.Combine(dir, sub);
            if (Directory.Exists(subDir))
            {
                var pngs = Directory.GetFiles(subDir, "*.png", SearchOption.AllDirectories);
                if (pngs.Length > 0) return pngs[0];
            }
        }
        // Fallback: any PNG in the directory tree
        var allPngs = Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories);
        return allPngs.Length > 0 ? allPngs[0] : null;
    }

    /// <summary>D-1: Create an Image element from a BitmapImage, scaled to unit size.</summary>
    private static FrameworkElement CreateSpriteElement(BitmapImage bmp)
    {
        const double maxHeight = 280;
        double scale = maxHeight / bmp.PixelHeight;
        double w = bmp.PixelWidth * scale;
        double h = maxHeight;

        var img = new Image
        {
            Source = bmp,
            Width = w,
            Height = h,
            Stretch = Stretch.Uniform,
            IsHitTestVisible = false,
        };
        // Wrap in a Grid to keep Width/Height accessible for positioning
        var grid = new Grid { Width = w, Height = h };
        grid.Children.Add(img);
        return grid;
    }

    private static FrameworkElement CreateUnitPlaceholder(Color color, string label)
    {
        var grid = new Grid { Width = 120, Height = 200 };

        grid.Children.Add(new Rectangle
        {
            Width = 120, Height = 200,
            Fill = new SolidColorBrush(Color.FromArgb(60, color.R, color.G, color.B)),
            Stroke = new SolidColorBrush(Color.FromArgb(120, color.R, color.G, color.B)),
            StrokeThickness = 2,
            RadiusX = 4, RadiusY = 4,
        });

        grid.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 24,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromArgb(150, color.R, color.G, color.B)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });

        return grid;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_engine is null || !_engine.IsPlaying) return;

        var args = (RenderingEventArgs)e;
        if (_lastRenderTime == TimeSpan.Zero)
        {
            _lastRenderTime = args.RenderingTime;
            return;
        }

        double dt = (args.RenderingTime - _lastRenderTime).TotalSeconds;
        _lastRenderTime = args.RenderingTime;

        // Clamp to avoid huge jumps (e.g. after window minimize)
        dt = Math.Min(dt, 0.1);

        _engine.AdvanceFrame(dt);
    }

    private void OnEngineTimeChanged(double time)
    {
        if (_isSeeking) return;

        UpdateTimeDisplay();
        UpdatePlayhead(time);

        // Sync seek slider (use 60s range to match timeline)
        if (_engine is not null)
        {
            double maxTime = Math.Max(_engine.TotalDuration, 60.0);
            _isSeeking = true;
            SeekSlider.Value = (time / maxTime) * SeekSlider.Maximum;
            _isSeeking = false;
        }

        // Auto-stop: update play button icon
        if (_engine is not null && !_engine.IsPlaying)
            PlayPauseButton.Icon = new Wpf.Ui.Controls.SymbolIcon(Wpf.Ui.Controls.SymbolRegular.Play24);
    }

    private void UpdateTimeDisplay(double? displayTime = null)
    {
        if (_engine is null) return;
        double t = displayTime ?? _engine.CurrentTime;
        TimeDisplay.Text = $"{t:F2}s / {_engine.TotalDuration:F2}s";
    }

    private void UpdatePlayhead(double time)
    {
        if (_playheadLine is null || _engine is null) return;

        double x = time * _pxPerSec;
        _playheadLine.X1 = x;
        _playheadLine.X2 = x;
        _playheadLine.Visibility = Visibility.Visible;
    }

    // ─── Bar Drag-to-Move ───────────────────────────────────────────

    private void BeginBarDrag(CtrlInfo ctrl, Border bar, double mouseX)
    {
        _isDraggingBar = true;
        _draggingBar = bar;
        _draggingCtrl = ctrl;
        _dragStartMouseX = mouseX;
        _dragStartBarX = Canvas.GetLeft(bar);
        _dragStateStartTime = ctrl.StateStartTime;
        bar.Cursor = Cursors.SizeWE;
        BodyCanvas.CaptureMouse();
    }

    private void UpdateBarDrag(double mouseX)
    {
        if (_draggingBar is null || _draggingCtrl is null) return;

        double deltaX = mouseX - _dragStartMouseX;
        double newBarX = Math.Max(_dragStateStartTime * _pxPerSec, _dragStartBarX + deltaX);
        Canvas.SetLeft(_draggingBar, newBarX);
    }

    private void EndBarDrag()
    {
        if (_draggingBar is null || _draggingCtrl is null)
        {
            _isDraggingBar = false;
            BodyCanvas.ReleaseMouseCapture();
            return;
        }

        double finalX = Canvas.GetLeft(_draggingBar);
        double newDelay = Math.Max(0, finalX / _pxPerSec - _dragStateStartTime);
        newDelay = Math.Round(newDelay, 2);

        double oldDelay = _draggingCtrl.Delay;
        _draggingBar.Cursor = Cursors.Hand;
        BodyCanvas.ReleaseMouseCapture();
        _isDraggingBar = false;

        // Only save if delay actually changed
        if (Math.Abs(newDelay - oldDelay) > 0.001)
        {
            PushUndo();
            _draggingCtrl.Json["delay"] = newDelay;
            SaveToFile();
            RebuildTimeline();
        }

        _draggingBar = null;
        _draggingCtrl = null;
    }

    // ─── Timeline Click/Drag-to-Seek ────────────────────────────────

    private void OnTimelineSeekClick(object sender, MouseButtonEventArgs e)
    {
        // Only seek on background clicks, not on controller bars
        if (e.OriginalSource is Border) return;

        BeginScrub();
        SeekToPixelX(e.GetPosition(BodyCanvas).X);
        BodyCanvas.CaptureMouse();
    }

    private void OnRulerSeekClick(object sender, MouseButtonEventArgs e)
    {
        BeginScrub();
        SeekToPixelX(e.GetPosition(RulerCanvas).X);
        RulerCanvas.CaptureMouse();
    }

    private void OnTimelineMouseMove(object sender, MouseEventArgs e)
    {
        if (_isDraggingBar)
        {
            UpdateBarDrag(e.GetPosition(BodyCanvas).X);
            return;
        }
        if (!_isDraggingScrub) return;
        SeekToPixelX(e.GetPosition(BodyCanvas).X);
    }

    private void OnRulerMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDraggingScrub) return;
        SeekToPixelX(e.GetPosition(RulerCanvas).X);
    }

    private void OnTimelineMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDraggingBar)
        {
            EndBarDrag();
            return;
        }
        if (!_isDraggingScrub) return;
        BodyCanvas.ReleaseMouseCapture();
        EndScrub();
    }

    private void OnRulerMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDraggingScrub) return;
        RulerCanvas.ReleaseMouseCapture();
        EndScrub();
    }

    private void BeginScrub()
    {
        _isDraggingScrub = true;
        _wasPlayingBeforeScrub = _engine?.IsPlaying ?? false;
        _engine?.Pause();
    }

    private void EndScrub()
    {
        _isDraggingScrub = false;
        if (_wasPlayingBeforeScrub)
        {
            _lastRenderTime = TimeSpan.Zero;
            _engine?.Play();
        }
    }

    private void SeekToPixelX(double px)
    {
        if (_engine is null) return;

        // Allow seeking beyond spell duration (up to 60s timeline range)
        double maxTime = Math.Max(_engine.TotalDuration, 60.0);
        double time = Math.Clamp(px / _pxPerSec, 0, maxTime);

        _engine.SeekTo(Math.Min(time, _engine.TotalDuration));
        UpdateTimeDisplay(time);
        UpdatePlayhead(time);

        // Sync slider
        if (maxTime > 0)
        {
            _isSeeking = true;
            SeekSlider.Value = (time / maxTime) * SeekSlider.Maximum;
            _isSeeking = false;
        }
    }

    // ─── Transport Controls ──────────────────────────────────────────

    private void OnPlayPause(object sender, RoutedEventArgs e)
    {
        if (_engine is null) return;

        if (_engine.IsPlaying)
        {
            _engine.Pause();
            PlayPauseButton.Icon = new Wpf.Ui.Controls.SymbolIcon(Wpf.Ui.Controls.SymbolRegular.Play24);
        }
        else
        {
            _lastRenderTime = TimeSpan.Zero; // reset to avoid jump
            _engine.Play();
            PlayPauseButton.Icon = new Wpf.Ui.Controls.SymbolIcon(Wpf.Ui.Controls.SymbolRegular.Pause24);
        }
    }

    private void OnStop(object sender, RoutedEventArgs e)
    {
        if (_engine is null) return;
        _engine.Stop();
        PlayPauseButton.Icon = new Wpf.Ui.Controls.SymbolIcon(Wpf.Ui.Controls.SymbolRegular.Play24);
    }

    private void OnSeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isSeeking || _engine is null) return;

        _isSeeking = true;
        double ratio = e.NewValue / SeekSlider.Maximum;
        double maxTime = Math.Max(_engine.TotalDuration, 60.0);
        double time = ratio * maxTime;
        _engine.SeekTo(Math.Min(time, _engine.TotalDuration));
        UpdateTimeDisplay(time);
        UpdatePlayhead(time);
        _isSeeking = false;
    }

    private void OnSpeedChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_engine is null || SpeedCombo.SelectedItem is not ComboBoxItem item) return;
        var text = (item.Content as string ?? "1x").Replace("x", "");
        if (double.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var speed))
            _engine.Speed = speed;
    }

    private void OnCameraSimToggled(object sender, RoutedEventArgs e)
    {
        if (_previewContext is null) return;
        _previewContext.CameraSimulationEnabled = CameraSimToggle.IsChecked == true;
        _previewContext.ApplyCameraTransform();
    }

    // ─── Right-Click Context Menu ─────────────────────────────────────

    private void OnTimelineRightClick(object sender, MouseButtonEventArgs e)
    {
        var pos = e.GetPosition(BodyCanvas);

        // Find which state was right-clicked
        JsonObject? targetState = null;
        double stateStartTime = 0;
        foreach (var (_, stateJson, startTime, yStart, yEnd) in _stateYRanges)
        {
            if (pos.Y >= yStart && pos.Y < yEnd)
            {
                targetState = stateJson;
                stateStartTime = startTime;
                break;
            }
        }
        if (targetState is null) return;

        // Calculate delay at click position within the state
        double clickTime = pos.X / _pxPerSec;
        double delayInState = Math.Max(0, Math.Round((clickTime - stateStartTime) * 20) / 20); // round to 0.05

        var menu = new ContextMenu();

        // --- Individual controller types ---
        var addItem = new MenuItem { Header = "コントローラ追加" };
        // Grouped submenu
        var ctrlCategories = new (string Name, string[] Types)[]
        {
            ("ヒット・ダメージ", new[] { "HitDefCtrl", "HitApplyCtrl", "KnockbackCtrl", "DamageShakeCtrl", "SlashEffectCtrl" }),
            ("回復・防御", new[] { "HealDefCtrl", "DefendDefCtrl", "PartyHealCtrl", "PartyGlowCtrl" }),
            ("カメラ", new[] { "CameraFocusCtrl", "CameraPanCtrl", "CameraReturnCtrl", "CameraZoomCtrl" }),
            ("画面効果", new[] { "ScreenShakeCtrl", "ScreenFlashCtrl", "DimUnitsCtrl", "RestoreUnitsCtrl" }),
            ("パーティクル", new[] { "ChargeParticlesCtrl", "ChargeBallCtrl", "ProjectileCtrl", "BeamCtrl", "ShockwaveCtrl" }),
            ("ユニットモーション", new[] { "BossLungeCtrl", "KnockbackCtrl", "DamageShakeCtrl", "DebrisCtrl", "MeteorRainCtrl" }),
            ("ユニット視覚", new[] { "UnitGlowCtrl", "TargetFlashCtrl", "UnitTremorCtrl", "AfterImageCtrl", "AuraCtrl", "HemisphereCtrl" }),
            ("演出", new[] { "CutInCtrl", "BloomPulseCtrl", "AoEEffectCtrl", "WeatherCtrl", "StatusVisualCtrl", "WeaknessPopupCtrl" }),
            ("タイミング", new[] { "AnimCtrl", "PlaySndCtrl", "WaitCtrl", "HitStopCtrl", "SuperPauseCtrl" }),
        };
        foreach (var (catName, types) in ctrlCategories)
        {
            var catItem = new MenuItem { Header = catName };
            foreach (var type in types)
            {
                var t = type; // capture
                var mi = new MenuItem { Header = t.Replace("Ctrl", "") };
                mi.Click += (_, _) => AddControllerAtDelay(targetState, t, delayInState);
                catItem.Items.Add(mi);
            }
            addItem.Items.Add(catItem);
        }
        menu.Items.Add(addItem);

        // --- Templates ---
        var tplItem = new MenuItem { Header = "テンプレート追加" };
        foreach (var (name, tpl) in GetSpellTemplates())
        {
            var localTpl = tpl;
            var mi = new MenuItem { Header = name };
            mi.Click += (_, _) => AddTemplateAtDelay(targetState, localTpl, delayInState);
            tplItem.Items.Add(mi);
        }
        menu.Items.Add(tplItem);

        menu.IsOpen = true;
        e.Handled = true;
    }

    private void AddControllerAtDelay(JsonObject stateJson, string type, double delay)
    {
        var ctrl = SpellControllerDefaults.CreateDefault(type);
        ctrl["delay"] = delay;
        PushUndo();

        var controllers = stateJson["controllers"] as JsonArray;
        if (controllers is null)
        {
            controllers = new JsonArray();
            stateJson["controllers"] = controllers;
        }
        controllers.Add(ctrl);

        SaveToFile();
        RebuildTimeline();
    }

    private void AddTemplateAtDelay(JsonObject stateJson, List<(string Type, double RelDelay)> template, double baseDelay)
    {
        PushUndo();

        var controllers = stateJson["controllers"] as JsonArray;
        if (controllers is null)
        {
            controllers = new JsonArray();
            stateJson["controllers"] = controllers;
        }

        foreach (var (type, relDelay) in template)
        {
            var ctrl = SpellControllerDefaults.CreateDefault(type);
            ctrl["delay"] = Math.Round((baseDelay + relDelay) * 100) / 100;
            controllers.Add(ctrl);
        }

        SaveToFile();
        RebuildTimeline();
    }

    private static List<(string Name, List<(string Type, double RelDelay)>)> GetSpellTemplates() =>
    [
        ("近接攻撃 基本", [
            ("AnimCtrl", 0.0), ("PlaySndCtrl", 0.05),
            ("HitDefCtrl", 0.0), ("ScreenShakeCtrl", 0.1),
            ("DamageShakeCtrl", 0.1), ("KnockbackCtrl", 0.1),
        ]),
        ("遠距離 弾丸", [
            ("AnimCtrl", 0.0), ("ProjectileCtrl", 0.05),
            ("PlaySndCtrl", 0.0), ("HitDefCtrl", 0.0),
            ("ScreenShakeCtrl", 0.3), ("DamageShakeCtrl", 0.3),
        ]),
        ("ビーム攻撃", [
            ("ChargeParticlesCtrl", 0.0), ("ChargeBallCtrl", 0.1),
            ("PlaySndCtrl", 0.0), ("BeamCtrl", 0.4),
            ("HitDefCtrl", 0.0), ("ScreenShakeCtrl", 0.5),
            ("DamageShakeCtrl", 0.5),
        ]),
        ("カメラ演出 フォーカス→戻し", [
            ("CameraFocusCtrl", 0.0), ("DimUnitsCtrl", 0.0),
            ("CameraReturnCtrl", 0.5), ("RestoreUnitsCtrl", 0.5),
        ]),
        ("衝撃波 + 吹き飛ばし", [
            ("ShockwaveCtrl", 0.0), ("ScreenShakeCtrl", 0.0),
            ("KnockbackCtrl", 0.05), ("DebrisCtrl", 0.05),
        ]),
        ("回復", [
            ("HealDefCtrl", 0.0), ("PartyHealCtrl", 0.0),
            ("PartyGlowCtrl", 0.0), ("PlaySndCtrl", 0.0),
        ]),
        ("カットイン", [
            ("CutInCtrl", 0.0), ("PlaySndCtrl", 0.0),
            ("SuperPauseCtrl", 0.0),
        ]),
    ];

    // ─── Timeline Zoom ────────────────────────────────────────────────

    private void OnTimelineZoom(object sender, MouseWheelEventArgs e)
    {
        // Shift+Scroll → horizontal scroll
        if (Keyboard.Modifiers == ModifierKeys.Shift)
        {
            e.Handled = true;
            double offset = BodyScroller.HorizontalOffset - e.Delta;
            BodyScroller.ScrollToHorizontalOffset(offset);
            return;
        }

        // Ctrl+Scroll → zoom
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        e.Handled = true;
        double factor = e.Delta > 0 ? 1.25 : 0.8;
        _pxPerSec = Math.Clamp(_pxPerSec * factor, PxPerSecMin, PxPerSecMax);
        RebuildTimeline();
    }

    // ─── D-3: Validation ──────────────────────────────────────────────

    private string BuildValidationWarnings()
    {
        var warnings = new List<string>();
        var states = _data["states"] as JsonArray;
        if (states is null) return "";

        bool hasDeferApply = false;
        bool hasHitApply = false;

        foreach (var st in states)
        {
            if (st is not JsonObject so) continue;
            if (so["controllers"] is not JsonArray ctrls) continue;
            foreach (var c in ctrls)
            {
                if (c is not JsonObject ctrl) continue;
                var type = ctrl["type"]?.GetValue<string>() ?? "";
                if (type == "HitDefCtrl" && ctrl["deferApply"]?.GetValue<bool>() == true)
                    hasDeferApply = true;
                if (type == "HitApplyCtrl")
                    hasHitApply = true;
            }
        }

        if (hasDeferApply && !hasHitApply)
            warnings.Add("deferApply=true の HitDefCtrl がありますが、HitApplyCtrl がありません");

        return warnings.Count > 0 ? string.Join(" | ", warnings) : "";
    }

    // ─── D-4: Controller Descriptions ─────────────────────────────────

    private static string GetControllerDescription(string type) => type switch
    {
        // C-1: Camera + Screen effects
        "CameraFocusCtrl" => "カメラを指定座標にフォーカス（ズーム+パン）",
        "CameraPanCtrl" => "カメラを複数ウェイポイントに沿って移動",
        "CameraReturnCtrl" => "カメラをホームポジションに戻す",
        "CameraZoomCtrl" => "3フェーズズーム（イン→ホールド→アウト）",
        "ScreenShakeCtrl" => "画面を揺らす（振幅・周波数・減衰）",
        "ScreenFlashCtrl" => "画面を指定色でフラッシュ",
        "DimUnitsCtrl" => "対象以外のユニットを暗くする",
        "RestoreUnitsCtrl" => "暗くしたユニットの明るさを復元",

        // C-2: Particles + Motion
        "ChargeParticlesCtrl" => "パーティクルが中心に収束するチャージ演出",
        "ChargeBallCtrl" => "中心にエネルギー球が拡大",
        "ProjectileCtrl" => "弾を攻撃者→対象へ飛ばす（放物線/直線/加速）",
        "BeamCtrl" => "ビームを攻撃者→対象へ照射",
        "ShockwaveCtrl" => "衝撃波を中心から拡散",
        "BossLungeCtrl" => "ボスが前方に突進→戻る",
        "KnockbackCtrl" => "対象を後方にノックバック",
        "DamageShakeCtrl" => "対象をガタガタ振動させる",
        "DebrisCtrl" => "破片が放射状に飛び散る",
        "MeteorRainCtrl" => "隕石が上方から順次降下",

        // C-3: Unit + Visual effects
        "UnitGlowCtrl" => "ユニット背後にカラーグロー",
        "TargetFlashCtrl" => "対象に白/色フラッシュ",
        "UnitTremorCtrl" => "ユニットを小刻みに振動",
        "AfterImageCtrl" => "残像トレイル演出",
        "CutInCtrl" => "カットインバンド + ポートレート",
        "SlashEffectCtrl" => "斬撃エフェクト（斜めライン）",
        "AuraCtrl" => "ユニットにオーラ（グラデーション）",
        "BloomPulseCtrl" => "画面全体の一瞬の明るさパルス",
        "HemisphereCtrl" => "拡大→縮小する半球エフェクト",
        "AoEEffectCtrl" => "範囲攻撃エフェクト（波紋拡散）",
        "WeatherCtrl" => "天候エフェクト（雨/雪/砂等）",
        "StatusVisualCtrl" => "ステータス効果の視覚表示",
        "WeaknessPopupCtrl" => "弱点ポップアップ表示",

        // C-4: Data / Label / Timing
        "HitDefCtrl" => "ダメージ定義（倍率・属性・クリティカル可否）",
        "HitApplyCtrl" => "遅延ダメージの適用（deferApply用）",
        "HealDefCtrl" => "回復定義（割合 or 固定値）",
        "DefendDefCtrl" => "防御定義（軽減率・回避・反撃）",
        "PartyHealCtrl" => "味方全体を回復",
        "PartyGlowCtrl" => "味方全体にグロー演出",
        "PlaySndCtrl" => "効果音を再生",
        "AnimCtrl" => "ユニットのアニメーション切り替え",
        "HitStopCtrl" => "ヒットストップ（一時停止演出）",
        "SuperPauseCtrl" => "スーパーポーズ（長めの停止）",
        "WaitCtrl" => "指定時間待機",

        _ => "",
    };

    // ─── Data Classes ───────────────────────────────────────────────

    private class StateInfo
    {
        public string Name = "";
        public double Duration;
        public double StartTime;
        public readonly List<CtrlInfo> Controllers = new();
        public JsonObject Json = new();
        public int Index;
    }

    private class CtrlInfo
    {
        public string Type = "";
        public double Delay;
        public double Duration;
        public JsonObject Json = new();
        public double StateStartTime;
    }
}
