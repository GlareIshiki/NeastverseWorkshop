using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Views.Controls.Decorations;

public partial class StarsOverlay : UserControl
{
    private static readonly Random _rng = new(42);

    public StarsOverlay()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        StarCanvas.Children.Clear();

        var w = ActualWidth > 0 ? ActualWidth : 1400;
        var h = ActualHeight > 0 ? ActualHeight : 900;

        var accentBrush = TryFindResource("NeastAccent") as SolidColorBrush;
        var starColor = accentBrush?.Color ?? Colors.White;
        starColor.A = 153; // ~0.6 opacity

        for (int i = 0; i < 40; i++)
        {
            var size = 0.5 + _rng.NextDouble() * 2.0;
            var ellipse = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(starColor),
                Opacity = 0.3,
            };

            Canvas.SetLeft(ellipse, _rng.NextDouble() * w);
            Canvas.SetTop(ellipse, _rng.NextDouble() * h);

            var duration = TimeSpan.FromSeconds(2 + _rng.NextDouble() * 4);
            var anim = new DoubleAnimation
            {
                From = 0.3,
                To = 1.0,
                Duration = new Duration(duration),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(_rng.NextDouble() * 3),
            };

            ellipse.BeginAnimation(OpacityProperty, anim);
            StarCanvas.Children.Add(ellipse);
        }
    }
}
