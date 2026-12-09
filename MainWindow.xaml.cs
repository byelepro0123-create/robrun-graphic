using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using RobRunBooster.Services;

namespace RobRunBooster;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, TextBlock> _vals = new();
    private readonly Dictionary<string, ProgressBar> _bars = new();
    private readonly Dictionary<string, TextBlock> _names = new();

    private HardwareMonitor _monitor;
    private DispatcherTimer _timer;
    private CrosshairWindow _cross;
    private bool _busy;
    private bool _syncing;

    private const string ColorNoteDefault =
        "Marche avec le jeu en mode fenêtré sans bordure. Les couleurs reviennent à la normale quand tu fermes l'application.";

    public MainWindow()
    {
        InitializeComponent();

        CardsHost.Children.Add(MakeCard("GPU", "GPU", ("Utilisation", true), ("VRAM", true), ("Mémoire partagée", false), ("Pilote", false)));
        CardsHost.Children.Add(MakeCard("CPU", "Processeur", ("Utilisation", true), ("Fréquence", false), ("Cœurs logiques", false), ("Fréquence de base", false)));
        CardsHost.Children.Add(MakeCard("RAM", "Mémoire RAM", ("Utilisée", true), ("Disponible", false), ("Total", false), ("Mémoire validée", false)));
        CardsHost.Children.Add(MakeCard("Disque", "Disque", ("Activité", true), ("Lecture", false), ("Écriture", false), ("Espace utilisé", true)));
        CardsHost.Children.Add(MakeCard("Réseau", "Réseau", ("Ping", false), ("Perte de paquets", false), ("Téléchargement", false), ("Envoi", false)));
        CardsHost.Children.Add(MakeCard("Système", "Système", ("Processus actifs", false), ("Fermables", false), ("Mode d'alimentation", false), ("Mode jeu", false)));
    }

    // ---------- Construction des cartes du tableau de bord ----------
    private Border MakeCard(string key, string title, params (string label, bool bar)[] stats)
    {
        var nameTb = new TextBlock
        {
            Text = "—",
            Style = (Style)FindResource("Label"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _names[key] = nameTb;

        var titleTb = new TextBlock
        {
            Text = title,
            Style = (Style)FindResource("CardTitle"),
            Margin = new Thickness(0, 0, 12, 0)
        };
        DockPanel.SetDock(titleTb, Dock.Left);

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        header.Children.Add(titleTb);
        header.Children.Add(nameTb);

        var grid = new UniformGrid { Columns = 2 };
        foreach (var (label, bar) in stats)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 20, 8) };
            sp.Children.Add(new TextBlock { Text = label, Style = (Style)FindResource("Label") });

            var v = new TextBlock { Text = "—", Style = (Style)FindResource("Value") };
            _vals[$"{key}.{label}"] = v;
            sp.Children.Add(v);

            if (bar)
            {
                var pb = new ProgressBar
                {
                    Height = 4,
                    Maximum = 100,
                    Value = 0,
                    BorderThickness = new Thickness(0),
                    Foreground = (Brush)FindResource("Accent"),
                    Background = new SolidColorBrush(Color.FromRgb(0x35, 0x3C, 0x4B))
                };
                _bars[$"{key}.{label}"] = pb;
                sp.Children.Add(pb);
            }
            else
            {
                sp.Children.Add(new Border { Height = 4 });
            }
            grid.Children.Add(sp);
        }

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(grid);

        return new Border
        {
            Style = (Style)FindResource("CardBorder"),
            Margin = new Thickness(0, 0, 14, 14),
            Child = stack
        };
    }

    // ---------- Démarrage / arrêt ----------
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _monitor = new HardwareMonitor();
        await Task.Run(() => _monitor.Start());

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Timer_Tick;
        _timer.Start();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer?.Stop();
        _cross?.Close();
        ColorService.Reset();
        _monitor?.Dispose();
    }

    private async void Timer_Tick(object sender, EventArgs e)
    {
        if (_busy || _monitor == null) return;
        _busy = true;
        try
        {
            var list = ParseList(CloseBox.Text);
            var snap = await Task.Run(() => _monitor.Read(list));
            foreach (var kv in snap.Values) if (_vals.TryGetValue(kv.Key, out var tb)) tb.Text = kv.Value;
            foreach (var kv in snap.Bars) if (_bars.TryGetValue(kv.Key, out var pb)) pb.Value = kv.Value;
            foreach (var kv in snap.Names) if (_names.TryGetValue(kv.Key, out var tb)) tb.Text = kv.Value;
        }
        catch { }
        finally { _busy = false; }
    }

    private static string[] ParseList(string text) =>
        text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // ---------- Navigation ----------
    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        PageDash.Visibility = NavDash.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageBoost.Visibility = NavBoost.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageColors.Visibility = NavColors.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageCross.Visibility = NavCross.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageSettings.Visibility = NavSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------- Boost ----------
    private void Profile_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncing) return;
        var tag = (string)((RadioButton)sender).Tag;
        _syncing = true;
        try
        {
            RadioButton dash, boost;
            if (tag == "potato") { dash = DProfPotato; boost = BProfPotato; }
            else if (tag == "quality") { dash = DProfQuality; boost = BProfQuality; }
            else { dash = DProfBalanced; boost = BProfBalanced; }
            dash.IsChecked = true;
            boost.IsChecked = true;

            TogPower.IsChecked = tag != "quality";
            TogClose.IsChecked = tag == "potato";
        }
        finally { _syncing = false; }
    }

    private void Boost_Click(object sender, RoutedEventArgs e)
    {
        var closeList = ParseList(CloseBox.Text);
        bool close = TogClose.IsChecked == true;

        if (close)
        {
            var running = Booster.FindRunning(closeList);
            if (running.Count > 0)
            {
                var answer = MessageBox.Show(
                    "Ces applications vont être fermées :\n\n" + string.Join("\n", running) + "\n\nContinuer ?",
                    "Boost FPS", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes) close = false;
            }
        }

        var report = Booster.Run(TogPower.IsChecked == true, TogPriority.IsChecked == true, close, GameBox.Text, closeList);
        BoostStatus.Text = report;
        BoostStatusDash.Text = report;
    }

    // ---------- Couleurs ----------
    private void Colors_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => ApplyColors();

    private void ApplyColors()
    {
        if (!IsLoaded) return;
        SatText.Text = $"{SatSlider.Value:0} %";
        GammaText.Text = $"{GammaSlider.Value / 100:0.00}";
        BriText.Text = $"{BriSlider.Value:0} %";
        ConText.Text = $"{ConSlider.Value:0} %";

        bool a = ColorService.SetSaturation(SatSlider.Value / 100);
        bool b = ColorService.SetRamp(GammaSlider.Value / 100, BriSlider.Value / 100, ConSlider.Value / 100);
        ColorNote.Text = (a && b) ? ColorNoteDefault : "Windows a refusé un des réglages (valeur trop extrême ?).";
    }

    private void ResetColors_Click(object sender, RoutedEventArgs e)
    {
        SatSlider.Value = 100;
        GammaSlider.Value = 100;
        BriSlider.Value = 0;
        ConSlider.Value = 100;
        ApplyColors();
    }

    // ---------- Crosshair ----------
    private void Cross_Changed(object sender, RoutedEventArgs e) => UpdateCross();
    private void CrossSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => UpdateCross();

    private void UpdateCross()
    {
        if (!IsLoaded) return;

        SizeText.Text = $"{CrossSize.Value:0}";
        ThickText.Text = $"{CrossThick.Value:0}";
        OpaText.Text = $"{CrossOpacity.Value:0} %";

        if (CrossToggle.IsChecked != true)
        {
            _cross?.Hide();
            return;
        }

        var colorRadio = new[] { ColGreen, ColRed, ColCyan, ColWhite, ColYellow }.First(r => r.IsChecked == true);
        var color = (Color)ColorConverter.ConvertFromString((string)colorRadio.Tag);
        var shape = ShapeDot.IsChecked == true ? "dot" : ShapeRing.IsChecked == true ? "ring" : "cross";

        _cross ??= new CrosshairWindow();
        _cross.Draw(shape, (int)CrossSize.Value, CrossThick.Value, color, CrossOpacity.Value / 100);
        if (!_cross.IsVisible) _cross.Show();
    }
}
