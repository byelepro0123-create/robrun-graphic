using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace RobRunBooster.Services;

/// <summary>Réglages Windows réversibles pour jouer : mode jeu, enregistrement en arrière-plan, effets visuels.
/// La valeur d'origine est mémorisée avant chaque changement, pour pouvoir tout remettre comme avant.</summary>
public static class GameTweaks
{
    private record Entry(string Key, string Name);

    private static readonly Entry GameMode1 = new(@"Software\Microsoft\GameBar", "AutoGameModeEnabled");
    private static readonly Entry GameMode2 = new(@"Software\Microsoft\GameBar", "AllowAutoGameMode");
    private static readonly Entry Dvr1 = new(@"System\GameConfigStore", "GameDVR_Enabled");
    private static readonly Entry Dvr2 = new(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled");
    private static readonly Entry Transparency = new(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency");
    private const string AnimId = "spi|ClientAnimations";

    private static readonly string OrigFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameBoost", "windows-originals.json");
    private static Dictionary<string, int?> _orig = LoadOrig();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, ref int value, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

    // ---------- Actions ----------
    public static void EnableGameMode()
    {
        Set(GameMode1, 1);
        Set(GameMode2, 1);
    }

    public static void DisableBackgroundRecording()
    {
        Set(Dvr1, 0);
        Set(Dvr2, 0);
    }

    public static void ReduceEffects()
    {
        Set(Transparency, 0);
        if (!_orig.ContainsKey(AnimId))
        {
            int current = 1;
            SystemParametersInfo(0x1042, 0, ref current, 0);   // SPI_GETCLIENTAREAANIMATION
            _orig[AnimId] = current;
            SaveOrig();
        }
        SystemParametersInfo(0x1043, 0, IntPtr.Zero, 0x3);      // SPI_SETCLIENTAREAANIMATION = désactivé
        Broadcast();
    }

    public static void RestoreEffects()
    {
        Restore(Transparency);
        if (_orig.TryGetValue(AnimId, out var anim))
        {
            SystemParametersInfo(0x1043, 0, (IntPtr)((anim ?? 1) != 0 ? 1 : 0), 0x3);
            _orig.Remove(AnimId);
            SaveOrig();
        }
        Broadcast();
    }

    public static void RestoreAll()
    {
        Restore(GameMode1);
        Restore(GameMode2);
        Restore(Dvr1);
        Restore(Dvr2);
        RestoreEffects();
    }

    // ---------- Registre ----------
    private static int? Get(Entry e)
    {
        using var k = Registry.CurrentUser.OpenSubKey(e.Key);
        return k?.GetValue(e.Name) as int?;
    }

    private static void Set(Entry e, int value)
    {
        Remember(e);
        using var k = Registry.CurrentUser.CreateSubKey(e.Key);
        k.SetValue(e.Name, value, RegistryValueKind.DWord);
    }

    private static void Remember(Entry e)
    {
        var id = e.Key + "|" + e.Name;
        if (_orig.ContainsKey(id)) return;
        _orig[id] = Get(e);
        SaveOrig();
    }

    private static void Restore(Entry e)
    {
        var id = e.Key + "|" + e.Name;
        if (!_orig.TryGetValue(id, out var value)) return;
        using var k = Registry.CurrentUser.CreateSubKey(e.Key);
        if (value.HasValue) k.SetValue(e.Name, value.Value, RegistryValueKind.DWord);
        else k.DeleteValue(e.Name, false);
        _orig.Remove(id);
        SaveOrig();
    }

    private static void Broadcast()
    {
        try { SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 0x2, 200, out _); } catch { }
    }

    // ---------- Sauvegarde des valeurs d'origine ----------
    private static Dictionary<string, int?> LoadOrig()
    {
        try
        {
            if (File.Exists(OrigFile))
                return JsonSerializer.Deserialize<Dictionary<string, int?>>(File.ReadAllText(OrigFile)) ?? new();
        }
        catch { }
        return new();
    }

    private static void SaveOrig()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OrigFile));
            File.WriteAllText(OrigFile, JsonSerializer.Serialize(_orig));
        }
        catch { }
    }
}
