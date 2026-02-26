using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>Shared utilities for renderers.</summary>
public static class RendererUtil
{
    public static Color ReadColor(JsonObject? c, byte dr, byte dg, byte db)
    {
        if (c is null) return Color.FromRgb(dr, dg, db);
        byte r = (byte)Math.Clamp((c["r"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte g = (byte)Math.Clamp((c["g"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte b = (byte)Math.Clamp((c["b"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        return Color.FromRgb(r, g, b);
    }

    public static Color ReadColorA(JsonObject? c, byte dr, byte dg, byte db, byte da)
    {
        if (c is null) return Color.FromArgb(da, dr, dg, db);
        byte r = (byte)Math.Clamp((c["r"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte g = (byte)Math.Clamp((c["g"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte b = (byte)Math.Clamp((c["b"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte a = (byte)Math.Clamp((c["a"]?.GetValue<double>() ?? 1) * 255, 0, 255);
        return Color.FromArgb(a, r, g, b);
    }

    /// <summary>Create a floating label on UiLayer (for data controllers).</summary>
    public static TextBlock CreateLabel(PreviewContext ctx, string text, Color color, Point screenPos, double yOffset = 0)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(color),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(label, screenPos.X - 40);
        Canvas.SetTop(label, screenPos.Y - 240 + yOffset);
        ctx.UiLayer.Children.Add(label);
        return label;
    }
}
