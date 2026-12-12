using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RobRunBooster.Services;

/// <summary>Une application affichée dans la barre des tâches.</summary>
public class TaskbarApp
{
    public string ProcessName = "";
    public string Title = "";
    public ImageSource Icon;
}

/// <summary>Liste les fenêtres qui apparaissent dans la barre des tâches de Windows, avec leur icône.</summary>
public static class TaskbarWindows
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] private static extern IntPtr GetClassLongPtr(IntPtr hWnd, int index);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out int value, int size);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, StringBuilder sb, ref int size);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint attrs, ref SHFILEINFO info, uint size, uint flags);

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int WS_EX_APPWINDOW = 0x40000;
    private const uint GW_OWNER = 4;
    private const int DWMWA_CLOAKED = 14;
    private const uint WM_GETICON = 0x7F;
    private const uint SMTO_ABORTIFHUNG = 0x2;
    private const uint SHGFI_ICON = 0x100;

    /// <summary>Applications visibles dans la barre des tâches (une ligne par programme).</summary>
    public static List<TaskbarApp> GetApps(IEnumerable<string> ignoredProcesses)
    {
        var ignored = new HashSet<string>(ignoredProcesses, StringComparer.OrdinalIgnoreCase);
        var result = new List<TaskbarApp>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        EnumWindows((hwnd, _) =>
        {
            try
            {
                if (!IsTaskbarWindow(hwnd)) return true;

                GetWindowThreadProcessId(hwnd, out uint pid);
                string name;
                using (var p = Process.GetProcessById((int)pid)) name = p.ProcessName;
                if (ignored.Contains(name) || !seen.Add(name)) return true;

                result.Add(new TaskbarApp { ProcessName = name, Title = GetTitle(hwnd), Icon = GetIcon(hwnd, (int)pid) });
            }
            catch { }
            return true;
        }, IntPtr.Zero);

        return result.OrderBy(a => a.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static bool IsTaskbarWindow(IntPtr hwnd)
    {
        if (!IsWindowVisible(hwnd)) return false;
        if (GetWindowTextLength(hwnd) == 0) return false;

        int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        bool appWindow = (ex & WS_EX_APPWINDOW) != 0;
        if ((ex & WS_EX_TOOLWINDOW) != 0 && !appWindow) return false;
        if (GetWindow(hwnd, GW_OWNER) != IntPtr.Zero && !appWindow) return false;

        if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        return true;
    }

    private static string GetTitle(IntPtr hwnd)
    {
        var sb = new StringBuilder(GetWindowTextLength(hwnd) + 1);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString().Trim();
    }

    /// <summary>Même icône que celle de la barre des tâches ; à défaut, celle du programme.</summary>
    private static ImageSource GetIcon(IntPtr hwnd, int pid)
    {
        try
        {
            IntPtr hIcon;
            SendMessageTimeout(hwnd, WM_GETICON, (IntPtr)1, IntPtr.Zero, SMTO_ABORTIFHUNG, 100, out hIcon);
            if (hIcon == IntPtr.Zero) SendMessageTimeout(hwnd, WM_GETICON, (IntPtr)2, IntPtr.Zero, SMTO_ABORTIFHUNG, 100, out hIcon);
            if (hIcon == IntPtr.Zero) hIcon = GetClassLongPtr(hwnd, -14);
            if (hIcon == IntPtr.Zero) hIcon = GetClassLongPtr(hwnd, -34);
            if (hIcon != IntPtr.Zero)
            {
                var bs = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                bs.Freeze();
                return bs;
            }
        }
        catch { }

        try
        {
            var path = GetExePath(pid);
            if (path == null) return null;
            var info = new SHFILEINFO();
            SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(info), SHGFI_ICON);
            if (info.hIcon == IntPtr.Zero) return null;
            try
            {
                var bs = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                bs.Freeze();
                return bs;
            }
            finally { DestroyIcon(info.hIcon); }
        }
        catch { return null; }
    }

    private static string GetExePath(int pid)
    {
        var h = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if (h == IntPtr.Zero) return null;
        try
        {
            var sb = new StringBuilder(1024);
            int size = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
        }
        finally { CloseHandle(h); }
    }
}
