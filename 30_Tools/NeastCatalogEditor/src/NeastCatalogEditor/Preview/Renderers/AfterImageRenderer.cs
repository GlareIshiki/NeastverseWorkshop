using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// AfterImageCtrl: Semi-transparent trailing copies of attacker.
/// Params: length (number of copies), color {r,g,b}
/// </summary>
public class AfterImageRenderer : ControllerRenderer
{
    private readonly List<Rectangle> _images = new();
    private int _length;
    private readonly List<Point> _trail = new();

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _length = data["length"]?.GetValue<int>() ?? 5;
        var color = RendererUtil.ReadColor(data["color"] as JsonObject, 128, 128, 255);

        for (int i = 0; i < _length; i++)
        {
            var rect = new Rectangle
            {
                Width = 100, Height = 180,
                Fill = new SolidColorBrush(Color.FromArgb((byte)(120 - i * 20), color.R, color.G, color.B)),
                RadiusX = 4, RadiusY = 4,
                IsHitTestVisible = false,
                Opacity = 0,
            };
            ctx.EffectLayer.Children.Add(rect);
            _images.Add(rect);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        var screen = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        _trail.Insert(0, screen);
        if (_trail.Count > _length * 3) _trail.RemoveAt(_trail.Count - 1);

        for (int i = 0; i < _images.Count; i++)
        {
            int trailIdx = (i + 1) * 3;
            if (trailIdx < _trail.Count)
            {
                var pos = _trail[trailIdx];
                Canvas.SetLeft(_images[i], pos.X - 50);
                Canvas.SetTop(_images[i], pos.Y - 180);
                _images[i].Opacity = Math.Max(0, 0.6 - i * 0.1);
            }
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        foreach (var img in _images) ctx.EffectLayer.Children.Remove(img);
        _images.Clear();
        _trail.Clear();
    }
}
