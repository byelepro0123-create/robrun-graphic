using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RobRunBooster;

/// <summary>Tous les réglages d'un crosshair.</summary>
public class CrosshairSettings
{
    public string Shape = "cross";     // cross, dot, ring, square, x, chevron
    public double Length = 8;          // longueur des branches (ou rayon des formes fermées)
    public double Gap = 4;             // écart au centre
    public double Thickness = 2;       // épaisseur du trait
    public double OutlineThickness = 1; // 0 = pas de contour
    public double DotSize = 0;         // 0 = pas de point central
    public bool TStyle;                // retire la branche du haut
    public Color Color = Color.FromRgb(61, 220, 151);
    public double Opacity = 1;
    public double OffsetX, OffsetY;
}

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

    public void Draw(CrosshairSettings s)
    {
        double size = CrosshairRenderer.Fill(Surface, s, 1.0);
        Width = size;
        Height = size;
        Left = (SystemParameters.PrimaryScreenWidth - size) / 2 + s.OffsetX;
        Top = (SystemParameters.PrimaryScreenHeight - size) / 2 + s.OffsetY;
        Surface.Opacity = s.Opacity;
    }
}

/// <summary>Dessine un crosshair dans un Canvas (utilisé par la fenêtre à l'écran et par l'aperçu).</summary>
public static class CrosshairRenderer
{
    /// <summary>Dessine le crosshair et renvoie la taille du Canvas. k = échelle (1 = taille réelle).</summary>
    public static double Fill(Canvas surface, CrosshairSettings s, double k)
    {
        surface.Children.Clear();

        double L = s.Length * k;
        double G = s.Gap * k;
        double T = Math.Max(1, s.Thickness * k);
        double O = s.OutlineThickness > 0 ? Math.Max(1, s.OutlineThickness * k) : 0;
        double dot = s.DotSize > 0 ? Math.Max(2, s.DotSize * k) : 0;
        if (s.Shape == "dot" && dot < T * 2.5) dot = T * 2.5;

        double half = s.Shape == "dot" ? dot / 2 + O + 3 : G + L + T + O + 3;
        double size = Math.Ceiling(half * 2);
        surface.Width = size;
        surface.Height = size;
        double c = size / 2.0;

        var fg = new SolidColorBrush(s.Color);
        var segs = new List<(double x1, double y1, double x2, double y2)>();

        switch (s.Shape)
        {
            case "cross":
                if (!s.TStyle) segs.Add((c, c - G - L, c, c - G));
                segs.Add((c, c + G, c, c + G + L));
                segs.Add((c - G - L, c, c - G, c));
                segs.Add((c + G, c, c + G + L, c));
                break;
            case "x":
                double d = 0.70710678;
                foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                    segs.Add((c + sx * d * G, c + sy * d * G, c + sx * d * (G + L), c + sy * d * (G + L)));
                break;
            case "chevron":
                double top = c - L * 0.35;
                segs.Add((c - L * 0.7, c + L * 0.35, c, top));
                segs.Add((c, top, c + L * 0.7, c + L * 0.35));
                break;
        }

        // Contour (dessiné avant, pour rester derrière la couleur)
        if (O > 0)
        {
            foreach (var sg in segs)
                surface.Children.Add(new Line { X1 = sg.x1, Y1 = sg.y1, X2 = sg.x2, Y2 = sg.y2, Stroke = Brushes.Black, StrokeThickness = T + 2 * O, Opacity = 0.85 });
            if (s.Shape == "ring" || s.Shape == "square")
                surface.Children.Add(MakeClosed(s.Shape, G + L, c, Brushes.Black, T + 2 * O, 0.85));
            if (dot > 0)
                surface.Children.Add(MakeDot(dot + 2 * O, c, Brushes.Black));
        }

        // Couleur
        foreach (var sg in segs)
            surface.Children.Add(new Line { X1 = sg.x1, Y1 = sg.y1, X2 = sg.x2, Y2 = sg.y2, Stroke = fg, StrokeThickness = T });
        if (s.Shape == "ring" || s.Shape == "square")
            surface.Children.Add(MakeClosed(s.Shape, G + L, c, fg, T, 1));
        if (dot > 0)
            surface.Children.Add(MakeDot(dot, c, fg));

        return size;
    }

    private static Shape MakeClosed(string shape, double radius, double c, Brush stroke, double thickness, double opacity)
    {
        Shape sh = shape == "ring"
            ? new Ellipse { Width = radius * 2, Height = radius * 2 }
            : new Rectangle { Width = radius * 2, Height = radius * 2 };
        sh.Stroke = stroke;
        sh.StrokeThickness = thickness;
        sh.Opacity = opacity;
        Canvas.SetLeft(sh, c - radius);
        Canvas.SetTop(sh, c - radius);
        return sh;
    }

    private static Shape MakeDot(double diameter, double c, Brush fill)
    {
        var e = new Ellipse { Width = diameter, Height = diameter, Fill = fill };
        Canvas.SetLeft(e, c - diameter / 2);
        Canvas.SetTop(e, c - diameter / 2);
        return e;
    }
}
