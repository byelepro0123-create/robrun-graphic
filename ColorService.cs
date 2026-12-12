using System.Runtime.InteropServices;

namespace RobRunBooster.Services;

/// <summary>Réglages de couleurs de l'écran : gamma, luminosité, contraste (rampe de gamma) et saturation (API Magnification).</summary>
public static class ColorService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Ramp
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public ushort[] Red;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public ushort[] Green;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public ushort[] Blue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MagColorEffect
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 25)] public float[] Transform;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] private static extern bool SetDeviceGammaRamp(IntPtr hDC, ref Ramp ramp);
    [DllImport("Magnification.dll")] private static extern bool MagInitialize();
    [DllImport("Magnification.dll")] private static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] private static extern bool MagSetFullscreenColorEffect(ref MagColorEffect effect);

    private static bool _magReady;

    /// <param name="gamma">1 = normal</param>
    /// <param name="brightness">-0.2 à +0.2</param>
    /// <param name="contrast">1 = normal</param>
    public static bool SetRamp(double gamma, double brightness, double contrast)
    {
        var ramp = new Ramp { Red = new ushort[256], Green = new ushort[256], Blue = new ushort[256] };
        for (int i = 0; i < 256; i++)
        {
            double v = Math.Pow(i / 255.0, 1.0 / gamma);
            v = (v - 0.5) * contrast + 0.5 + brightness;
            v = Math.Clamp(v, 0, 1);
            ushort u = (ushort)(v * 65535);
            ramp.Red[i] = ramp.Green[i] = ramp.Blue[i] = u;
        }
        var dc = GetDC(IntPtr.Zero);
        try { return SetDeviceGammaRamp(dc, ref ramp); }
        finally { ReleaseDC(IntPtr.Zero, dc); }
    }

    /// <summary>Saturation, luminosité et contraste de tout l'écran (matrice de couleurs Windows).</summary>
    /// <param name="saturation">1 = normal, 0 = noir et blanc, 2 = très saturé</param>
    /// <param name="brightness">-0.2 à +0.2, 0 = normal</param>
    /// <param name="contrast">1 = normal</param>
    public static bool SetEffect(double saturation, double brightness, double contrast)
    {
        try
        {
            if (!_magReady) _magReady = MagInitialize();
            if (!_magReady) return false;

            float s = (float)saturation;
            float c = (float)contrast;
            float off = (float)(0.5 - 0.5 * contrast + brightness);
            float[] lum = { 0.2126f, 0.7152f, 0.0722f };

            var m = new float[25];
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    m[row * 5 + col] = c * ((1 - s) * lum[row] + (row == col ? s : 0));
            m[18] = 1f;                 // alpha
            m[20] = m[21] = m[22] = off; // décalage (luminosité)
            m[24] = 1f;
            var effect = new MagColorEffect { Transform = m };
            return MagSetFullscreenColorEffect(ref effect);
        }
        catch { return false; }
    }

    public static void Reset()
    {
        SetRamp(1, 0, 1);
        SetEffect(1, 0, 1);
        try { if (_magReady) { MagUninitialize(); _magReady = false; } } catch { }
    }
}
