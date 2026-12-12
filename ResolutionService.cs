using System.Runtime.InteropServices;

namespace RobRunBooster.Services;

/// <summary>Un mode d'affichage proposé par la carte graphique et l'écran.</summary>
public class DisplayMode
{
    public int Width, Height, Hz, Bpp;

    public bool SameAs(DisplayMode o) => o != null && Width == o.Width && Height == o.Height && Hz == o.Hz;

    public override string ToString() => $"{Width} × {Height}   ·   {Hz} Hz";
}

/// <summary>Change la résolution de l'écran principal avec l'API Windows, uniquement parmi les modes réellement pris en charge.</summary>
public static class ResolutionService
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettings(ref DEVMODE devMode, int flags);

    private const int ENUM_CURRENT_SETTINGS = -1;
    private const int CDS_TEST = 0x2;
    private const int DM_BITSPERPEL = 0x40000;
    private const int DM_PELSWIDTH = 0x80000;
    private const int DM_PELSHEIGHT = 0x100000;
    private const int DM_DISPLAYFREQUENCY = 0x400000;

    private static DEVMODE NewDevMode()
    {
        var dm = new DEVMODE { dmDeviceName = new string('\0', 32), dmFormName = new string('\0', 32) };
        dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
        return dm;
    }

    /// <summary>Résolution et fréquence actuelles.</summary>
    public static DisplayMode GetCurrent()
    {
        var dm = NewDevMode();
        if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm)) return null;
        return new DisplayMode { Width = dm.dmPelsWidth, Height = dm.dmPelsHeight, Hz = dm.dmDisplayFrequency, Bpp = dm.dmBitsPerPel };
    }

    /// <summary>Tous les modes disponibles, du plus grand au plus petit.</summary>
    public static List<DisplayMode> GetModes()
    {
        var list = new List<DisplayMode>();
        var seen = new HashSet<string>();
        for (int i = 0; ; i++)
        {
            var dm = NewDevMode();
            if (!EnumDisplaySettings(null, i, ref dm)) break;
            if (dm.dmBitsPerPel != 32 || dm.dmPelsWidth < 800 || dm.dmDisplayFrequency <= 1) continue;
            var key = $"{dm.dmPelsWidth}x{dm.dmPelsHeight}@{dm.dmDisplayFrequency}";
            if (!seen.Add(key)) continue;
            list.Add(new DisplayMode { Width = dm.dmPelsWidth, Height = dm.dmPelsHeight, Hz = dm.dmDisplayFrequency, Bpp = dm.dmBitsPerPel });
        }
        return list.OrderByDescending(m => m.Width).ThenByDescending(m => m.Height).ThenByDescending(m => m.Hz).ToList();
    }

    /// <summary>Applique un mode (temporaire, non enregistré dans Windows). Renvoie false avec un message si Windows refuse.</summary>
    public static bool Apply(DisplayMode m, out string error)
    {
        error = "";
        if (m == null) { error = "Aucun mode choisi."; return false; }

        var dm = NewDevMode();
        dm.dmPelsWidth = m.Width;
        dm.dmPelsHeight = m.Height;
        dm.dmDisplayFrequency = m.Hz;
        dm.dmBitsPerPel = m.Bpp > 0 ? m.Bpp : 32;
        dm.dmFields = DM_BITSPERPEL | DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY;

        int test = ChangeDisplaySettings(ref dm, CDS_TEST);
        if (test != 0) { error = Describe(test); return false; }

        int result = ChangeDisplaySettings(ref dm, 0);
        if (result != 0) { error = Describe(result); return false; }
        return true;
    }

    private static string Describe(int code) => code switch
    {
        1 => "Un redémarrage est nécessaire.",
        -1 => "Le changement a échoué.",
        -2 => "Ce mode n'est pas pris en charge.",
        -3 => "Impossible d'écrire les réglages.",
        -4 => "Paramètres invalides.",
        -5 => "Paramètres invalides.",
        -6 => "Problème avec plusieurs écrans.",
        _ => "Erreur " + code
    };
}
