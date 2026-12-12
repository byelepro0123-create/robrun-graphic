using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RobRunBooster;

/// <summary>Fenêtre transparente, toujours au premier plan, que les clics traversent.</summary>
public partial class CrosshairWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    public CrosshairWindow()
    {
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        int style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
    }

    /// <param name="shape">"cross", "dot" ou "ring"</param>
    public void Draw(string shape, int size, double thickness, Color color, double opacity)
    {
        Width = size;
        Height = size;
        Left = (SystemParameters.PrimaryScreenWidth - size) / 2;
        Top = (SystemParameters.PrimaryScreenHeight - size) / 2;
        Surface.Opacity = opacity;
        CrosshairRenderer.Fill(Surface, shape, size, thickness, color);
    }
}

/// <summary>Dessine un crosshair dans un Canvas (utilisé par la fenêtre à l'écran et par l'aperçu).</summary>
public static class CrosshairRenderer
{
    public static void Fill(Canvas surface, string shape, double size, double thickness, Color color)
    {
        surface.Children.Clear();
        double c = size / 2.0;
        var fg = new SolidColorBrush(color);

        void Seg(double x1, double y1, double x2, double y2)
        {
            surface.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.Black, StrokeThickness = thickness + 2, Opacity = 0.6 });
            surface.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = fg, StrokeThickness = thickness });
        }

        void Dot(double d)
        {
            var e = new Ellipse { Width = d, Height = d, Fill = fg, Stroke = Brushes.Black, StrokeThickness = 1 };
            Canvas.SetLeft(e, c - d / 2);
            Canvas.SetTop(e, c - d / 2);
            surface.Children.Add(e);
        }

        void Ring(double d)
        {
            var back = new Ellipse { Width = d, Height = d, Stroke = Brushes.Black, StrokeThickness = thickness + 2, Opacity = 0.6 };
            var front = new Ellipse { Width = d, Height = d, Stroke = fg, StrokeThickness = thickness };
            foreach (var e in new[] { back, front })
            {
                Canvas.SetLeft(e, c - d / 2);
                Canvas.SetTop(e, c - d / 2);
                surface.Children.Add(e);
            }
        }

        switch (shape)
        {
            case "dot":
                Dot(Math.Max(4, thickness * 2.5));
                break;
            case "ring":
                Ring(size * 0.7);
                Dot(Math.Max(3, thickness * 1.5));
                break;
            default:
                double gap = Math.Max(3, size * 0.1);
                Seg(c, 0, c, c - gap);
                Seg(c, c + gap, c, size);
                Seg(0, c, c - gap, c);
                Seg(c + gap, c, size, c);
                break;
        }
    }
}
