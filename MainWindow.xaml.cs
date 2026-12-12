using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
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

    private DisplayMode _originalMode, _previousMode;
    private DispatcherTimer _revertTimer;
    private int _revertLeft;

    private DisplayMode _resBeforeBoost;
    private bool _boostChangedRes, _fxApplied, _watchGame, _gameSeen;
    private static readonly string[] ProtectedProcesses =
    {
        "System", "Idle", "Registry", "smss", "csrss", "wininit", "services", "lsass", "svchost", "dwm", "explorer", "winlogon",
        "fontdrvhost", "sihost", "ctfmon", "RuntimeBroker", "taskhostw", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost",
        "TextInputHost", "ApplicationFrameHost", "MsMpEng", "SecurityHealthSystray", "conhost", "audiodg", "spoolsv", "MemCompression",
        "NVDisplay.Container", "AMDRSServ", "atiesrxx", "RobRunBooster", "GameBoost", "GameBar", "GameBarPresenceWriter",
        "steam", "steamwebhelper", "steamservice", "EpicGamesLauncher", "EpicWebHelper", "EasyAntiCheat", "EasyAntiCheat_EOS",
        "BEService", "vgc", "vgtray", "RiotClientServices", "Battle.net", "Agent", "upc", "EADesktop", "EABackgroundService"
    };

    private readonly ObservableCollection<Game> _games = new();
    private static readonly string GamesFile = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameBoost", "games.json");
    private static readonly string[] IgnoredProcesses =
    {
        "explorer", "ApplicationFrameHost", "TextInputHost", "ShellExperienceHost", "SearchHost",
        "StartMenuExperienceHost", "SystemSettings", "RobRunBooster", "GameBoost"
    };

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

        // Langue : anglais par défaut, puis celle enregistrée
        Loc.Current = LoadLanguage();
        foreach (var r in new[] { LangEn, LangFr, LangEs, LangDe, LangIt, LangPt })
            r.IsChecked = (string)r.Tag == Loc.Current;
        TranslateUi(this);
        RefreshDynamicTexts();
    }

    // ---------- Langue ----------
    private static readonly string SettingsFile = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameBoost", "settings.json");

    private readonly Dictionary<DependencyObject, string> _orig = new();
    private static readonly HashSet<string> SkipNames = new()
    {
        "DetectedText", "CurrentGameText", "BoostStatus", "BoostStatusDash", "ConfirmText", "ColorNote", "CurrentResText", "ResGameText", "HeavyStatus"
    };

    private static string LoadLanguage()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile));
                if (s != null && Loc.Languages.Any(l => l.Code == s.Language)) return s.Language;
            }
        }
        catch { }
        return "en";
    }

    private static void SaveLanguage(string code)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsFile));
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(new AppSettings { Language = code }));
        }
        catch { }
    }

    private void Lang_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        Loc.Current = (string)((RadioButton)sender).Tag;
        SaveLanguage(Loc.Current);
        TranslateUi(this);
        RefreshDynamicTexts();
        UpdateCross();
    }

    private void TranslateUi(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is not DependencyObject d) continue;
            TranslateElement(d);
            TranslateUi(d);
        }
    }

    private void TranslateElement(DependencyObject d)
    {
        if (d is FrameworkElement fe && SkipNames.Contains(fe.Name)) return;
        if (d is TextBlock tb) Retext(tb, tb.Text, t => tb.Text = t);
        else if (d is ContentControl cc && cc.Content is string s) Retext(cc, s, t => cc.Content = t);
    }

    private void Retext(DependencyObject d, string current, Action<string> set)
    {
        if (!_orig.TryGetValue(d, out var source))
        {
            if (!Loc.Has(current)) return;
            source = current;
            _orig[d] = source;
        }
        set(Loc.T(source));
    }

    private void UpdateCurrentGameText()
    {
        CurrentGameText.Text = GamesList.SelectedItem is Game g
            ? Loc.T("Jeu sélectionné : ") + g.Name
            : Loc.T("Aucun jeu sélectionné : ajoute-en un dans « Mes jeux ».");
        UpdateResGameText();
    }

    private void UpdateResGameText()
    {
        ResGameText.Text = GamesList.SelectedItem is Game g && g.ResW > 0
            ? string.Format(Loc.T("Résolution choisie : {0}"), $"{g.ResW} × {g.ResH} · {g.ResHz} Hz")
            : Loc.T("Aucune résolution choisie : va dans la page Résolution.");
    }

    private void RefreshDynamicTexts()
    {
        DetectedText.Text = Loc.T("Aucun jeu détecté");
        UpdateCurrentGameText();
        BoostStatus.Text = Loc.T("Choisis tes options puis clique sur le bouton.");
        BoostStatusDash.Text = Loc.T("Choisis un profil puis clique sur « Booster les FPS ».");
        ColorNote.Text = Loc.T(ColorNoteDefault);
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
        LoadGames();
        GamesList.ItemsSource = _games;
        if (_games.Count > 0) GamesList.SelectedIndex = 0;
        RefreshRunning();
        ApplySafeMode();
        _originalMode = ResolutionService.GetCurrent();
        LoadModes();
        Bg_Changed(null, null);
        UpdateCross();

        _monitor = new HardwareMonitor();
        await Task.Run(() => _monitor.Start());

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Timer_Tick;
        _timer.Start();
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer?.Stop();
        if (_revertTimer != null && _revertTimer.IsEnabled) RevertRes();
        if (_boostChangedRes || _fxApplied) RestoreAfterGame();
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
            var gameNames = _games.Select(g => g.Process).ToArray();
            var snap = await Task.Run(() => _monitor.Read(list));
            var running = await Task.Run(() => gameNames.FirstOrDefault(n => Process.GetProcessesByName(n).Length > 0));
            var detected = running == null ? null : _games.FirstOrDefault(g => g.Process == running);
            DetectedText.Text = detected == null ? Loc.T("Aucun jeu détecté") : Loc.T("Jeu détecté : ") + detected.Name;
            BatteryBannerDash.Visibility = BatteryBannerBoost.Visibility =
                SystemParameters.PowerLineStatus == PowerLineStatus.Offline ? Visibility.Visible : Visibility.Collapsed;
            if (_watchGame)
            {
                if (detected != null) _gameSeen = true;
                else if (_gameSeen) { RestoreAfterGame(); _watchGame = false; }
            }
            foreach (var kv in snap.Values) if (_vals.TryGetValue(kv.Key, out var tb)) tb.Text = Loc.V(kv.Value);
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
        PageGames.Visibility = NavGames.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageProc.Visibility = NavProc.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        if (NavProc.IsChecked == true) RefreshHeavy();
        PageBoost.Visibility = NavBoost.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageColors.Visibility = NavColors.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageRes.Visibility = NavRes.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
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
            TogGameMode.IsChecked = tag != "quality";
            TogDvr.IsChecked = tag == "potato";
            TogFx.IsChecked = tag == "potato";
        }
        finally { _syncing = false; }
        SaveSelectedOptions();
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
                    Loc.T("Ces applications vont être fermées :") + "\n\n" + string.Join("\n", running) + "\n\n" + Loc.T("Continuer ?"),
                    "Boost FPS", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes) close = false;
            }
        }

        var game = GamesList.SelectedItem as Game;
        var extra = new List<string>();

        if (TogGameMode.IsChecked == true)
        {
            try { GameTweaks.EnableGameMode(); extra.Add(Loc.T("Mode jeu de Windows : activé")); } catch { }
        }
        if (TogDvr.IsChecked == true)
        {
            try { GameTweaks.DisableBackgroundRecording(); extra.Add(Loc.T("Enregistrement en arrière-plan : désactivé")); } catch { }
        }
        if (TogFx.IsChecked == true)
        {
            try { GameTweaks.ReduceEffects(); _fxApplied = true; extra.Add(Loc.T("Effets visuels : réduits")); } catch { }
        }
        if (TogRes.IsChecked == true && game != null && game.ResW > 0)
        {
            var target = new DisplayMode { Width = game.ResW, Height = game.ResH, Hz = game.ResHz, Bpp = 32 };
            var now = ResolutionService.GetCurrent();
            if (!target.SameAs(now))
            {
                if (ResolutionService.Apply(target, out _))
                {
                    if (!_boostChangedRes) _resBeforeBoost = now;
                    _boostChangedRes = true;
                    extra.Add(string.Format(Loc.T("Résolution : {0}"), target));
                    CurrentResText.Text = target.ToString();
                }
                else extra.Add(Loc.T("Résolution : changement refusé"));
            }
        }

        var core = Booster.Run(TogPower.IsChecked == true, TogPriority.IsChecked == true, close, game?.Process ?? "", closeList);
        var parts = new List<string>();
        if (core != Loc.T("Aucune option activée : active au moins un interrupteur.") || extra.Count == 0) parts.Add(core);
        parts.AddRange(extra);
        var report = string.Join("  ·  ", parts);
        BoostStatus.Text = report;
        BoostStatusDash.Text = report;

        if (_boostChangedRes || _fxApplied) { _watchGame = true; _gameSeen = false; }
    }

    // ---------- Mes jeux ----------
    private void LoadGames()
    {
        try
        {
            if (!File.Exists(GamesFile)) return;
            var list = JsonSerializer.Deserialize<List<Game>>(File.ReadAllText(GamesFile));
            if (list == null) return;
            foreach (var g in list) _games.Add(g);
        }
        catch { }
    }

    private void SaveGames()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(GamesFile));
            File.WriteAllText(GamesFile, JsonSerializer.Serialize(_games.ToList(), new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private void RefreshRunning()
    {
        RunningList.ItemsSource = TaskbarWindows.GetApps(IgnoredProcesses)
            .Select(app => new ProcessItem { Name = app.ProcessName, Title = app.Title, Icon = app.Icon })
            .ToList();
    }

    private void RefreshRunning_Click(object sender, RoutedEventArgs e) => RefreshRunning();

    private void AddGame_Click(object sender, RoutedEventArgs e)
    {
        if (RunningList.SelectedItem is not ProcessItem item) return;
        if (_games.Any(g => g.Process.Equals(item.Name, StringComparison.OrdinalIgnoreCase))) return;

        var game = new Game
        {
            Name = item.Title.Length <= 30 ? item.Title : item.Name,
            Process = item.Name
        };
        _games.Add(game);
        SaveGames();
        GamesList.SelectedItem = game;
    }

    private void RemoveGame_Click(object sender, RoutedEventArgs e)
    {
        if (GamesList.SelectedItem is not Game game) return;
        _games.Remove(game);
        SaveGames();
        if (_games.Count > 0) GamesList.SelectedIndex = 0;
    }

    private void Games_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (GamesList.SelectedItem is not Game g)
        {
            UpdateCurrentGameText();
            return;
        }

        _syncing = true;
        try
        {
            BProfPotato.IsChecked = g.Profile == "potato";
            BProfQuality.IsChecked = g.Profile == "quality";
            BProfBalanced.IsChecked = g.Profile != "potato" && g.Profile != "quality";
            DProfPotato.IsChecked = BProfPotato.IsChecked;
            DProfQuality.IsChecked = BProfQuality.IsChecked;
            DProfBalanced.IsChecked = BProfBalanced.IsChecked;
            TogPower.IsChecked = g.Power;
            TogPriority.IsChecked = g.Priority && TogSafe.IsChecked != true;
            TogClose.IsChecked = g.Close;
            TogGameMode.IsChecked = g.GameMode;
            TogDvr.IsChecked = g.Dvr;
            TogFx.IsChecked = g.Fx;
            TogRes.IsChecked = g.ApplyRes;
        }
        finally { _syncing = false; }
        UpdateCurrentGameText();
    }

    private void Opt_Changed(object sender, RoutedEventArgs e) => SaveSelectedOptions();

    private void SaveSelectedOptions()
    {
        if (!IsLoaded || _syncing) return;
        if (GamesList.SelectedItem is not Game g) return;
        g.Power = TogPower.IsChecked == true;
        g.Priority = TogPriority.IsChecked == true;
        g.Close = TogClose.IsChecked == true;
        g.GameMode = TogGameMode.IsChecked == true;
        g.Dvr = TogDvr.IsChecked == true;
        g.Fx = TogFx.IsChecked == true;
        g.ApplyRes = TogRes.IsChecked == true;
        g.Profile = BProfPotato.IsChecked == true ? "potato" : BProfQuality.IsChecked == true ? "quality" : "balanced";
        SaveGames();
    }

    // ---------- Réglages Windows pendant le jeu ----------
    private void RestoreAfterGame()
    {
        if (_boostChangedRes && _resBeforeBoost != null)
            ResolutionService.Apply(_resBeforeBoost, out _);
        _boostChangedRes = false;

        if (_fxApplied)
        {
            try { GameTweaks.RestoreEffects(); } catch { }
            _fxApplied = false;
        }

        var cur = ResolutionService.GetCurrent();
        CurrentResText.Text = cur == null ? "—" : cur.ToString();
    }

    private void RestoreWindows_Click(object sender, RoutedEventArgs e)
    {
        try { GameTweaks.RestoreAll(); } catch { }
        _fxApplied = false;
        RestoreAfterGame();
        _watchGame = false;
        var msg = Loc.T("Réglages Windows remis comme avant");
        BoostStatus.Text = msg;
        BoostStatusDash.Text = msg;
    }

    private void UseResForGame_Click(object sender, RoutedEventArgs e)
    {
        if (GamesList.SelectedItem is not Game g)
        {
            MessageBox.Show(Loc.T("Choisis d'abord un jeu dans « Mes jeux »."), Loc.T("Résolution"), MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (ModesList.SelectedItem is not DisplayMode m) return;
        g.ResW = m.Width;
        g.ResH = m.Height;
        g.ResHz = m.Hz;
        SaveGames();
        UpdateResGameText();
        MessageBox.Show(string.Format(Loc.T("Résolution enregistrée pour ce jeu : {0}"), m), Loc.T("Résolution"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ---------- Processus gourmands ----------
    private void RefreshHeavy_Click(object sender, RoutedEventArgs e) => RefreshHeavy();

    private void RefreshHeavy()
    {
        var me = Process.GetCurrentProcess();
        var gameName = (GamesList.SelectedItem as Game)?.Process;
        var totals = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.SessionId == 0 || p.SessionId != me.SessionId || p.Id == me.Id) continue;
                var name = p.ProcessName;
                if (ProtectedProcesses.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
                if (gameName != null && name.Equals(gameName, StringComparison.OrdinalIgnoreCase)) continue;
                totals[name] = totals.GetValueOrDefault(name) + p.WorkingSet64 / 1048576.0;
            }
            catch { }
        }

        HeavyList.ItemsSource = totals
            .Where(t => t.Value >= 40)
            .OrderByDescending(t => t.Value)
            .Take(15)
            .Select(t => new HeavyProc { Name = t.Key, MemMb = t.Value })
            .ToList();
    }

    private void CloseHeavy_Click(object sender, RoutedEventArgs e)
    {
        var chosen = HeavyList.Items.OfType<HeavyProc>().Where(h => h.Selected).ToList();
        if (chosen.Count == 0) return;

        var answer = MessageBox.Show(
            Loc.T("Ces applications vont être fermées :") + "\n\n" + string.Join("\n", chosen.Select(c => c.Name)) + "\n\n" + Loc.T("Continuer ?"),
            Loc.T("Processus"), MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        int closed = 0;
        foreach (var h in chosen) closed += CloseByName(h.Name);
        HeavyStatus.Text = string.Format(Loc.T("{0} processus fermé(s)"), closed);
        RefreshHeavy();
    }

    /// <summary>Ferme poliment les fenêtres du programme ; sans fenêtre, termine le processus.</summary>
    private static int CloseByName(string name)
    {
        int count = 0;
        var procs = Process.GetProcessesByName(name);
        bool hasWindow = procs.Any(p => { try { return p.MainWindowHandle != IntPtr.Zero; } catch { return false; } });
        foreach (var p in procs)
        {
            try
            {
                if (hasWindow) { if (p.MainWindowHandle != IntPtr.Zero && p.CloseMainWindow()) count++; }
                else { p.Kill(); count++; }
            }
            catch { }
        }
        return count;
    }

    // ---------- Mode sécurisé ----------
    private void DisableSafe_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            Loc.T("Certains anti-triche sanctionnent un crosshair, des couleurs modifiées ou une action sur le processus du jeu. Désactiver le mode sécurisé ?"),
            Loc.T("Mode sécurisé"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer == MessageBoxResult.Yes) TogSafe.IsChecked = false;
    }

    private void Safe_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        ApplySafeMode();
    }

    private void ApplySafeMode()
    {
        bool safe = TogSafe.IsChecked == true;
        SafeBannerColors.Visibility = safe ? Visibility.Visible : Visibility.Collapsed;
        SafeBannerCross.Visibility = safe ? Visibility.Visible : Visibility.Collapsed;
        TogPriority.IsEnabled = !safe;
        CrossToggle.IsEnabled = !safe;
        foreach (var s in new[] { SatSlider, GammaSlider, BriSlider, ConSlider }) s.IsEnabled = !safe;

        if (safe)
        {
            TogPriority.IsChecked = false;
            CrossToggle.IsChecked = false;
            if (SatSlider.Value != 100 || GammaSlider.Value != 100 || BriSlider.Value != 0 || ConSlider.Value != 100)
                ResetColors_Click(null, null);
            SaveSelectedOptions();
        }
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

        bool a = ColorService.SetEffect(SatSlider.Value / 100, BriSlider.Value / 100, ConSlider.Value / 100);
        bool b = ColorService.SetRamp(GammaSlider.Value / 100, 0, 1);
        ColorNote.Text = Loc.T((a && b) ? ColorNoteDefault : "Windows a refusé un des réglages (valeur trop extrême ?).");
    }

    private void ResetColors_Click(object sender, RoutedEventArgs e)
    {
        SatSlider.Value = 100;
        GammaSlider.Value = 100;
        BriSlider.Value = 0;
        ConSlider.Value = 100;
        ApplyColors();
    }

    // ---------- Résolution ----------
    private void LoadModes()
    {
        var modes = ResolutionService.GetModes();
        ModesList.ItemsSource = modes;
        var cur = ResolutionService.GetCurrent();
        CurrentResText.Text = cur == null ? "—" : cur.ToString();
        var match = modes.FirstOrDefault(m => m.SameAs(cur));
        if (match != null) ModesList.SelectedItem = match;
    }

    private void ApplyRes_Click(object sender, RoutedEventArgs e)
    {
        if (ModesList.SelectedItem is not DisplayMode mode) return;
        var current = ResolutionService.GetCurrent();
        if (mode.SameAs(current)) return;

        if (!ResolutionService.Apply(mode, out var error))
        {
            MessageBox.Show(Loc.T("Windows a refusé ce mode : ") + error, Loc.T("Résolution"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _previousMode = current;
        CurrentResText.Text = mode.ToString();
        _revertLeft = 15;
        ConfirmText.Text = string.Format(Loc.T("Résolution changée. Garder ce réglage ? Retour automatique dans {0} s."), _revertLeft);
        ConfirmBanner.Visibility = Visibility.Visible;

        _revertTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _revertTimer.Tick -= RevertTimer_Tick;
        _revertTimer.Tick += RevertTimer_Tick;
        _revertTimer.Start();
    }

    private void RevertTimer_Tick(object sender, EventArgs e)
    {
        _revertLeft--;
        if (_revertLeft <= 0) { RevertRes(); return; }
        ConfirmText.Text = string.Format(Loc.T("Résolution changée. Garder ce réglage ? Retour automatique dans {0} s."), _revertLeft);
    }

    private void KeepRes_Click(object sender, RoutedEventArgs e)
    {
        _revertTimer?.Stop();
        ConfirmBanner.Visibility = Visibility.Collapsed;
    }

    private void RevertRes_Click(object sender, RoutedEventArgs e) => RevertRes();

    private void RevertRes()
    {
        _revertTimer?.Stop();
        ConfirmBanner.Visibility = Visibility.Collapsed;
        if (_previousMode != null) ResolutionService.Apply(_previousMode, out _);
        var cur = ResolutionService.GetCurrent();
        CurrentResText.Text = cur == null ? "—" : cur.ToString();
    }

    private void RestoreRes_Click(object sender, RoutedEventArgs e)
    {
        _revertTimer?.Stop();
        ConfirmBanner.Visibility = Visibility.Collapsed;
        if (_originalMode == null) return;
        if (!ResolutionService.Apply(_originalMode, out var error))
            MessageBox.Show(Loc.T("Windows a refusé ce mode : ") + error, Loc.T("Résolution"), MessageBoxButton.OK, MessageBoxImage.Warning);
        var cur = ResolutionService.GetCurrent();
        CurrentResText.Text = cur == null ? "—" : cur.ToString();
    }

    // ---------- Crosshair ----------
    private void Cross_Changed(object sender, RoutedEventArgs e) => UpdateCross();
    private void CrossSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => UpdateCross();

    private CrosshairSettings ReadCrosshair()
    {
        var shape = ShapeDot.IsChecked == true ? "dot"
                  : ShapeRing.IsChecked == true ? "ring"
                  : ShapeSquare.IsChecked == true ? "square"
                  : ShapeX.IsChecked == true ? "x"
                  : ShapeChevron.IsChecked == true ? "chevron" : "cross";
        return new CrosshairSettings
        {
            Shape = shape,
            Length = CrossSize.Value,
            Gap = CrossGap.Value,
            Thickness = CrossThick.Value,
            OutlineThickness = CrossOutline.Value,
            DotSize = CrossDot.Value,
            TStyle = CrossT.IsChecked == true,
            Color = Color.FromRgb((byte)ColR.Value, (byte)ColG.Value, (byte)ColB.Value),
            Opacity = CrossOpacity.Value / 100,
            OffsetX = CrossOffX.Value,
            OffsetY = CrossOffY.Value
        };
    }

    private void UpdateCross()
    {
        if (!IsLoaded) return;

        SizeText.Text = $"{CrossSize.Value:0}";
        GapText.Text = $"{CrossGap.Value:0}";
        ThickText.Text = $"{CrossThick.Value:0}";
        OutText.Text = CrossOutline.Value == 0 ? Loc.T("aucun") : $"{CrossOutline.Value:0}";
        DotText.Text = CrossDot.Value == 0 ? Loc.T("aucun") : $"{CrossDot.Value:0}";
        RText.Text = $"{ColR.Value:0}";
        GText.Text = $"{ColG.Value:0}";
        BText.Text = $"{ColB.Value:0}";
        OpaText.Text = $"{CrossOpacity.Value:0} %";
        OffXText.Text = $"{CrossOffX.Value:0}";
        OffYText.Text = $"{CrossOffY.Value:0}";

        var s = ReadCrosshair();
        ColorSwatch.Background = new SolidColorBrush(s.Color);

        // Aperçu dans l'application (toujours affiché, un peu réduit)
        const double k = 0.6;
        CrosshairRenderer.Fill(PreviewCross, s, k);
        PreviewCross.Opacity = s.Opacity;
        PreviewCross.RenderTransform = new TranslateTransform(s.OffsetX * k, s.OffsetY * k);

        // Crosshair à l'écran (seulement si activé)
        if (CrossToggle.IsChecked != true)
        {
            _cross?.Hide();
            return;
        }

        _cross ??= new CrosshairWindow();
        _cross.Draw(s);
        if (!_cross.IsVisible) _cross.Show();
    }

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        var col = (Color)ColorConverter.ConvertFromString((string)((Button)sender).Tag);
        ColR.Value = col.R;
        ColG.Value = col.G;
        ColB.Value = col.B;
    }

    private void ResetCross_Click(object sender, RoutedEventArgs e)
    {
        ShapeCross.IsChecked = true;
        CrossT.IsChecked = false;
        CrossSize.Value = 8;
        CrossGap.Value = 4;
        CrossThick.Value = 2;
        CrossOutline.Value = 1;
        CrossDot.Value = 0;
        ColR.Value = 61; ColG.Value = 220; ColB.Value = 151;
        CrossOpacity.Value = 100;
        CrossOffX.Value = 0;
        CrossOffY.Value = 0;
        UpdateCross();
    }

    // ---------- Fond de l'aperçu ----------
    private void Bg_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        var file = BgNight.IsChecked == true ? "bg-night.png" : BgGray.IsChecked == true ? "bg-gris.png" : "bg-desert.png";
        try
        {
            PreviewImage.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/" + file, UriKind.Absolute));
        }
        catch { PreviewImage.Source = null; }
    }

    private void ChooseImage_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Choisis une capture d'écran de ton jeu"),
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var bi = new System.Windows.Media.Imaging.BitmapImage();
            bi.BeginInit();
            bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bi.UriSource = new Uri(dlg.FileName);
            bi.EndInit();
            PreviewImage.Source = bi;
            BgDesert.IsChecked = false;
            BgNight.IsChecked = false;
            BgGray.IsChecked = false;
        }
        catch
        {
            MessageBox.Show(Loc.T("Impossible de charger cette image."), Loc.T("Aperçu"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

public class Game
{
    public string Name { get; set; } = "";
    public string Process { get; set; } = "";
    public string Profile { get; set; } = "balanced";
    public bool Power { get; set; } = true;
    public bool Priority { get; set; }
    public bool Close { get; set; }
    public bool GameMode { get; set; } = true;
    public bool Dvr { get; set; }
    public bool Fx { get; set; }
    public bool ApplyRes { get; set; }
    public int ResW { get; set; }
    public int ResH { get; set; }
    public int ResHz { get; set; }
    public override string ToString() => Name;
}

public class ProcessItem
{
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public System.Windows.Media.ImageSource Icon { get; set; }
    public string Display => string.IsNullOrWhiteSpace(Title) ? Name : Title;
    public override string ToString() => string.IsNullOrWhiteSpace(Title) ? Name : $"{Title}  ({Name})";
}

public class AppSettings
{
    public string Language { get; set; } = "en";
}

public class HeavyProc
{
    public string Name { get; set; } = "";
    public double MemMb { get; set; }
    public bool Selected { get; set; }
    public string MemText => Loc.V($"{MemMb:0} Mo");
}
