using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview;

/// <summary>
/// Abstract base class for controller preview renderers.
/// Each renderer manages WPF elements on the preview canvas layers.
/// </summary>
public abstract class ControllerRenderer
{
    /// <summary>Called when the controller starts (delay reached).</summary>
    public abstract void OnStart(PreviewContext ctx, JsonObject data);

    /// <summary>Called every frame with elapsed time since start.</summary>
    public abstract void OnUpdate(PreviewContext ctx, double elapsed);

    /// <summary>Called when the controller should clean up its visual elements.</summary>
    public abstract void Cleanup(PreviewContext ctx);
}

/// <summary>
/// Stub renderer that shows a label on the UI layer.
/// Used for controllers that don't have a visual preview yet (Phase C).
/// </summary>
public class StubRenderer : ControllerRenderer
{
    private TextBlock? _label;
    private double _yOffset;
    private readonly string _type;

    public StubRenderer(string type) => _type = type;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _yOffset = ctx.UiLayer.Children.Count * 22;
        _label = new TextBlock
        {
            Text = _type.Replace("Ctrl", ""),
            FontSize = 18,
            Foreground = new SolidColorBrush(Color.FromArgb(180, 255, 255, 100)),
        };
        Canvas.SetLeft(_label, 20);
        Canvas.SetTop(_label, 20 + _yOffset);
        ctx.UiLayer.Children.Add(_label);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_label is not null && elapsed > 0.3)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - 0.3) * 3);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_label is not null)
        {
            ctx.UiLayer.Children.Remove(_label);
            _label = null;
        }
    }
}
