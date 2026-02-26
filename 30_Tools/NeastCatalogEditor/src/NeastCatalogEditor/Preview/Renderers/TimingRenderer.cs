using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// HitStopCtrl / SuperPauseCtrl / WaitCtrl: Shows a timing label.
/// The actual pause behavior is handled by the playback engine's duration logic.
/// Params: duration
/// </summary>
public class TimingRenderer : ControllerRenderer
{
    private TextBlock? _label;
    private readonly string _type;

    public TimingRenderer(string type) => _type = type;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var duration = data["duration"]?.GetValue<double>() ?? 0;
        var displayName = _type.Replace("Ctrl", "");
        var yOffset = ctx.UiLayer.Children.Count * 24;

        _label = new TextBlock
        {
            Text = $"⏸ {displayName} ({duration:F2}s)",
            FontSize = 16,
            Foreground = new SolidColorBrush(Color.FromRgb(0x90, 0xA4, 0xAE)),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_label, 20);
        Canvas.SetTop(_label, PreviewContext.SCREEN_HEIGHT - 60 - yOffset);
        ctx.UiLayer.Children.Add(_label);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_label is not null && elapsed > 0.3)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - 0.3) * 2);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
