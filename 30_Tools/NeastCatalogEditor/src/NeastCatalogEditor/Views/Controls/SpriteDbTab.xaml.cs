using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using NeastCatalogEditor.Models;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Controls;

public partial class SpriteDbTab : UserControl
{
    private SpriteDbViewModel? _viewModel;
    private bool _suppressPivotEvent;

    public SpriteDbTab()
    {
        InitializeComponent();
        PreviewCanvas.SizeChanged += (_, _) => UpdatePivotOverlay();
    }

    public void Initialize(SpriteDbViewModel viewModel)
    {
        _viewModel = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        RebuildTree();
        StatusBar.Text = _viewModel.StatusText;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(SpriteDbViewModel.PreviewImage):
                PreviewImage.Source = _viewModel?.PreviewImage;
                LayoutPreviewImage();
                break;
            case nameof(SpriteDbViewModel.StatusText):
                StatusBar.Text = _viewModel?.StatusText ?? "";
                break;
            case nameof(SpriteDbViewModel.ImageSizeText):
                ImageInfoText.Text = _viewModel?.ImageSizeText ?? "";
                break;
            case nameof(SpriteDbViewModel.Groups):
                RebuildTree();
                break;
        }
    }

    private void RebuildTree()
    {
        if (_viewModel is null) return;

        SpriteTree.Items.Clear();
        foreach (var group in _viewModel.Groups)
        {
            var groupItem = new TreeViewItem
            {
                Header = group.DisplayLabel,
                IsExpanded = true,
                Foreground = (System.Windows.Media.Brush)FindResource("TextFillColorPrimaryBrush"),
            };

            foreach (var sprite in group.Sprites)
            {
                var spriteItem = new TreeViewItem
                {
                    Header = sprite.DisplayLabel,
                    Tag = sprite,
                    Foreground = (System.Windows.Media.Brush)FindResource("TextFillColorSecondaryBrush"),
                };
                groupItem.Items.Add(spriteItem);
            }

            SpriteTree.Items.Add(groupItem);
        }
    }

    private void OnTreeSelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_viewModel is null) return;

        if (SpriteTree.SelectedItem is TreeViewItem tvi && tvi.Tag is SpriteEntry entry)
        {
            _viewModel.SelectedSprite = entry;

            _suppressPivotEvent = true;
            PivotXSlider.Value = entry.PivotX;
            PivotYSlider.Value = entry.PivotY;
            PivotXText.Text = entry.PivotX.ToString("F2");
            PivotYText.Text = entry.PivotY.ToString("F2");
            MemoBox.Text = entry.Memo;
            _suppressPivotEvent = false;
        }
        else
        {
            _viewModel.SelectedSprite = null;
        }
    }

    private void OnPivotChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_viewModel is null || _suppressPivotEvent) return;

        _viewModel.PivotX = PivotXSlider.Value;
        _viewModel.PivotY = PivotYSlider.Value;
        PivotXText.Text = PivotXSlider.Value.ToString("F2");
        PivotYText.Text = PivotYSlider.Value.ToString("F2");
        UpdatePivotOverlay();
    }

    private void OnMemoChanged(object sender, TextChangedEventArgs e)
    {
        if (_viewModel is null || _suppressPivotEvent) return;
        _viewModel.Memo = MemoBox.Text;
    }

    private void OnAddGroup(object sender, RoutedEventArgs e)
    {
        _viewModel?.AddGroupCommand.Execute(null);
    }

    private void OnAddSprite(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;

        var dialog = new OpenFileDialog
        {
            Title = "スプライト画像を選択",
            Filter = "画像ファイル|*.png;*.jpg;*.jpeg;*.bmp|すべてのファイル|*.*",
            Multiselect = true,
        };

        if (dialog.ShowDialog() == true)
        {
            _viewModel.AddSprites(dialog.FileNames);
            RebuildTree();
        }
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        _viewModel?.DeleteSpriteCommand.Execute(null);
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        _viewModel?.SaveCommand.Execute(null);
    }

    // ─── Preview Layout ──────────────────────────────────────

    private void LayoutPreviewImage()
    {
        if (_viewModel?.PreviewImage is null)
        {
            PreviewImage.Width = 0;
            PreviewImage.Height = 0;
            UpdatePivotOverlay();
            return;
        }

        var canvasW = PreviewCanvas.ActualWidth;
        var canvasH = PreviewCanvas.ActualHeight;
        if (canvasW <= 0 || canvasH <= 0) return;

        var imgW = (double)_viewModel.PreviewImage.PixelWidth;
        var imgH = (double)_viewModel.PreviewImage.PixelHeight;
        if (imgW <= 0 || imgH <= 0) return;

        // Fit image within canvas with uniform scaling
        var scale = Math.Min(canvasW / imgW, canvasH / imgH);
        scale = Math.Min(scale, 1.0); // Don't upscale beyond 100%

        var displayW = imgW * scale;
        var displayH = imgH * scale;
        var offsetX = (canvasW - displayW) / 2;
        var offsetY = (canvasH - displayH) / 2;

        PreviewImage.Width = displayW;
        PreviewImage.Height = displayH;
        Canvas.SetLeft(PreviewImage, offsetX);
        Canvas.SetTop(PreviewImage, offsetY);

        UpdatePivotOverlay();
    }

    private void UpdatePivotOverlay()
    {
        if (_viewModel?.PreviewImage is null || _viewModel.SelectedSprite is null)
        {
            PivotLineH.Visibility = Visibility.Collapsed;
            PivotLineV.Visibility = Visibility.Collapsed;
            PivotDot.Visibility = Visibility.Collapsed;
            return;
        }

        var canvasW = PreviewCanvas.ActualWidth;
        var canvasH = PreviewCanvas.ActualHeight;
        if (canvasW <= 0 || canvasH <= 0) return;

        // Get image display rect
        var imgLeft = Canvas.GetLeft(PreviewImage);
        var imgTop = Canvas.GetTop(PreviewImage);
        var imgW = PreviewImage.Width;
        var imgH = PreviewImage.Height;

        if (double.IsNaN(imgLeft) || double.IsNaN(imgTop)) return;

        // Pivot position in canvas coordinates
        var pivotCanvasX = imgLeft + imgW * _viewModel.PivotX;
        var pivotCanvasY = imgTop + imgH * _viewModel.PivotY;

        // Horizontal line
        PivotLineH.X1 = imgLeft;
        PivotLineH.Y1 = pivotCanvasY;
        PivotLineH.X2 = imgLeft + imgW;
        PivotLineH.Y2 = pivotCanvasY;
        PivotLineH.Visibility = Visibility.Visible;

        // Vertical line
        PivotLineV.X1 = pivotCanvasX;
        PivotLineV.Y1 = imgTop;
        PivotLineV.X2 = pivotCanvasX;
        PivotLineV.Y2 = imgTop + imgH;
        PivotLineV.Visibility = Visibility.Visible;

        // Center dot
        Canvas.SetLeft(PivotDot, pivotCanvasX - 4);
        Canvas.SetTop(PivotDot, pivotCanvasY - 4);
        PivotDot.Visibility = Visibility.Visible;
    }
}
