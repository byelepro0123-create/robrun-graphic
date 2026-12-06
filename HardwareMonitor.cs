using System.IO;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RobRunBooster.Services;

/// <summary>Photo des valeurs à afficher dans le tableau de bord.</summary>
public class Snapshot
{
    public Dictionary<string, string> Values = new();   // "GPU.Utilisation" -> "45 %"
    public Dictionary<string, double> Bars = new();     // "GPU.Utilisation" -> 45 (0 à 100)
    public Dictionary<string, string> Names = new();    // "GPU" -> "NVIDIA GeForce ..."
}

/// <summary>Lit les infos du PC avec les compteurs de performance de Windows (aucun pilote externe).</summary>
public sealed class HardwareMonitor : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    private const double Gb = 1073741824.0;

    private PerformanceCounter _cpuLoad, _cpuPerf, _diskTime, _diskRead, _diskWrite;
    private List<PerformanceCounter> _gpuCounters = new();
    private DateTime _gpuRefresh = DateTime.MinValue;
    private float _gpuLast;

    private string _cpuName = "", _gpuName = "", _gpuDriver = "";
    private double _baseMhz;
    private long _vramTotal;

    private readonly CancellationTokenSource _cts = new();
    private double _pingMs = -1;
    private readonly Queue<bool> _pingHistory = new();
    private long _lastRx, _lastTx;
    private DateTime _lastNet = DateTime.MinValue;
    private string _plan = "—";
    private DateTime _planAt = DateTime.MinValue;

    public void Start()
    {
        ReadStaticInfo();
        _cpuLoad = Make("Processor", "% Processor Time", "_Total");
        _cpuPerf = Make("Processor Information", "% Processor Performance", "_Total");
        _diskTime = Make("PhysicalDisk", "% Disk Time", "_Total");
        _diskRead = Make("PhysicalDisk", "Disk Read Bytes/sec", "_Total");
        _diskWrite = Make("PhysicalDisk", "Disk Write Bytes/sec", "_Total");
        Task.Run(PingLoop);
    }

    private static PerformanceCounter Make(string category, string counter, string instance)
    {
        try
        {
            var c = new PerformanceCounter(category, counter, instance, true);
            c.NextValue();
            return c;
        }
        catch { return null; }
    }

    private static float? Next(PerformanceCounter c)
    {
        try { return c?.NextValue(); } catch { return null; }
    }

    // ---------- Infos qui ne changent pas (nom du CPU, du GPU...) ----------
    private void ReadStaticInfo()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            _cpuName = (k?.GetValue("ProcessorNameString") as string)?.Trim() ?? "";
            if (k?.GetValue("~MHz") is int mhz) _baseMhz = mhz;
        }
        catch { }

        try
        {
            using var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11cd-bfc1-08002be10318}");
            if (cls == null) return;
            foreach (var name in cls.GetSubKeyNames())
            {
                if (name.Length != 4 || !name.All(char.IsDigit)) continue;
                using var sk = cls.OpenSubKey(name);
                var desc = sk?.GetValue("DriverDesc") as string;
                if (string.IsNullOrEmpty(desc) || desc.Contains("Basic")) continue;

                long mem = 0;
                var raw = sk.GetValue("HardwareInformation.qwMemorySize");
                if (raw is long l) mem = l;
                else if (raw is byte[] b && b.Length >= 8) mem = BitConverter.ToInt64(b, 0);

                if (_gpuName == "" || mem > _vramTotal)
                {
                    _gpuName = desc;
                    _vramTotal = mem;
                    _gpuDriver = sk.GetValue("DriverVersion") as string ?? "";
                }
            }
        }
        catch { }
    }

    // ---------- Lecture principale ----------
    public Snapshot Read(string[] closeList)
    {
        var s = new Snapshot();

        // Processeur
        try
        {
            if (_cpuName != "") s.Names["CPU"] = _cpuName;
            var load = Next(_cpuLoad);
            if (load.HasValue) SetPct(s, "CPU.Utilisation", load.Value);

            double mhz = _baseMhz;
            var perf = Next(_cpuPerf);
            if (perf.HasValue && _baseMhz > 0) mhz = _baseMhz * perf.Value / 100.0;
            if (mhz > 0) s.Values["CPU.Fréquence"] = FormatClock(mhz);
            if (_baseMhz > 0) s.Values["CPU.Fréquence de base"] = FormatClock(_baseMhz);
            s.Values["CPU.Cœurs logiques"] = Environment.ProcessorCount.ToString();
        }
        catch { }

        // Carte graphique
        try
        {
            if (_gpuName != "") s.Names["GPU"] = _gpuName;
            var gpuLoad = ReadGpuLoad();
            if (gpuLoad >= 0) SetPct(s, "GPU.Utilisation", gpuLoad);

            var mem = ReadGpuMemory();
            if (mem.HasValue)
            {
                var used = mem.Value.used;
                if (_vramTotal > 0)
                {
                    s.Values["GPU.VRAM"] = $"{used / Gb:0.0} / {_vramTotal / Gb:0.0} Go";
                    s.Bars["GPU.VRAM"] = Math.Clamp(used / _vramTotal * 100, 0, 100);
                }
                else
                {
                    s.Values["GPU.VRAM"] = $"{used / Gb:0.0} Go";
                }
                s.Values["GPU.Mémoire partagée"] = $"{mem.Value.shared / Gb:0.0} Go";
            }
            if (_gpuDriver != "") s.Values["GPU.Pilote"] = _gpuDriver;
        }
        catch { }

        // RAM
        try
        {
            var ms = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            if (GlobalMemoryStatusEx(ref ms))
            {
                double total = ms.TotalPhys, avail = ms.AvailPhys, used = total - avail;
                s.Values["RAM.Utilisée"] = $"{used / Gb:0.0} Go";
                s.Bars["RAM.Utilisée"] = total > 0 ? used / total * 100 : 0;
                s.Values["RAM.Disponible"] = $"{avail / Gb:0.0} Go";
                s.Values["RAM.Total"] = $"{total / Gb:0.0} Go";
                s.Values["RAM.Mémoire validée"] = $"{(ms.TotalPageFile - ms.AvailPageFile) / Gb:0.0} Go";
                s.Names["RAM"] = $"{total / Gb:0} Go";
            }
        }
        catch { }

        // Disque
        try
        {
            var busy = Next(_diskTime);
            if (busy.HasValue) SetPct(s, "Disque.Activité", busy.Value);
            var rd = Next(_diskRead);
            var wr = Next(_diskWrite);
            if (rd.HasValue) s.Values["Disque.Lecture"] = $"{rd.Value / 1048576.0:0.0} Mo/s";
            if (wr.HasValue) s.Values["Disque.Écriture"] = $"{wr.Value / 1048576.0:0.0} Mo/s";

            var root = Path.GetPathRoot(Environment.SystemDirectory);
            var drive = new DriveInfo(root);
            double tot = drive.TotalSize, free = drive.AvailableFreeSpace;
            s.Names["Disque"] = root;
            s.Values["Disque.Espace utilisé"] = $"{(tot - free) / Gb:0} / {tot / Gb:0} Go";
            s.Bars["Disque.Espace utilisé"] = tot > 0 ? (tot - free) / tot * 100 : 0;
        }
        catch { }

        // Réseau
        try { ReadNetwork(s); } catch { }

        // Système
        try
        {
            s.Values["Système.Processus actifs"] = Process.GetProcesses().Length.ToString();
            s.Values["Système.Fermables"] = closeList.Count(n => Process.GetProcessesByName(n).Length > 0).ToString();
            s.Values["Système.Mode d'alimentation"] = GetPlanCached();
            var gm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AutoGameModeEnabled", null);
            s.Values["Système.Mode jeu"] = gm is int i && i == 0 ? "Désactivé" : "Activé";
            s.Names["Système"] = Environment.OSVersion.Version.Build >= 22000 ? "Windows 11" : "Windows";
        }
        catch { }

        return s;
    }

    // ---------- GPU (compteurs Windows, marche avec NVIDIA, AMD et Intel) ----------
    private float ReadGpuLoad()
    {
        try
        {
            var now = DateTime.UtcNow;
            if ((now - _gpuRefresh).TotalSeconds > 10)
            {
                foreach (var c in _gpuCounters) c.Dispose();
                var category = new PerformanceCounterCategory("GPU Engine");
                _gpuCounters = category.GetInstanceNames()
                    .Where(n => n.Contains("engtype_3D"))
                    .Select(n => new PerformanceCounter("GPU Engine", "Utilization Percentage", n, true))
                    .ToList();
                foreach (var c in _gpuCounters) { try { c.NextValue(); } catch { } }
                _gpuRefresh = now;
                return _gpuLast;
            }

            float sum = 0;
            foreach (var c in _gpuCounters)
            {
                try { sum += c.NextValue(); } catch { }
            }
            _gpuLast = Math.Min(sum, 100);
            return _gpuLast;
        }
        catch { return -1; }
    }

    private (double used, double shared)? ReadGpuMemory()
    {
        try
        {
            var category = new PerformanceCounterCategory("GPU Adapter Memory");
            double used = 0, shared = 0;
            foreach (var inst in category.GetInstanceNames())
            {
                using var d = new PerformanceCounter("GPU Adapter Memory", "Dedicated Usage", inst, true);
                using var sh = new PerformanceCounter("GPU Adapter Memory", "Shared Usage", inst, true);
                used += d.NextValue();
                shared += sh.NextValue();
            }
            return (used, shared);
        }
        catch { return null; }
    }

    // ---------- Réseau ----------
    private void ReadNetwork(Snapshot s)
    {
        var nics = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                     && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                     && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel).ToList();
        if (nics.Count > 0) s.Names["Réseau"] = nics[0].Name;

        long rx = nics.Sum(n => n.GetIPv4Statistics().BytesReceived);
        long tx = nics.Sum(n => n.GetIPv4Statistics().BytesSent);
        var now = DateTime.UtcNow;
        if (_lastNet != DateTime.MinValue)
        {
            var sec = (now - _lastNet).TotalSeconds;
            if (sec > 0.2)
            {
                s.Values["Réseau.Téléchargement"] = $"{(rx - _lastRx) * 8 / 1e6 / sec:0.0} Mb/s";
                s.Values["Réseau.Envoi"] = $"{(tx - _lastTx) * 8 / 1e6 / sec:0.0} Mb/s";
            }
        }
        _lastRx = rx; _lastTx = tx; _lastNet = now;

        if (_pingMs >= 0) s.Values["Réseau.Ping"] = $"{_pingMs:0} ms";
        lock (_pingHistory)
        {
            if (_pingHistory.Count > 0)
                s.Values["Réseau.Perte de paquets"] = $"{_pingHistory.Count(ok => !ok) * 100.0 / _pingHistory.Count:0} %";
        }
    }

    private async Task PingLoop()
    {
        using var ping = new Ping();
        while (!_cts.IsCancellationRequested)
        {
            bool ok = false;
            try
            {
                var r = await ping.SendPingAsync("1.1.1.1", 1000);
                ok = r.Status == IPStatus.Success;
                if (ok) _pingMs = r.RoundtripTime;
            }
            catch { }
            lock (_pingHistory)
            {
                _pingHistory.Enqueue(ok);
                while (_pingHistory.Count > 30) _pingHistory.Dequeue();
            }
            try { await Task.Delay(1500, _cts.Token); } catch { break; }
        }
    }

    private string GetPlanCached()
    {
        if ((DateTime.UtcNow - _planAt).TotalSeconds > 10)
        {
            _plan = Booster.GetPowerPlanName();
            _planAt = DateTime.UtcNow;
        }
        return _plan;
    }

    // ---------- Aides ----------
    private static void SetPct(Snapshot s, string key, double v)
    {
        s.Values[key] = $"{v:0} %";
        s.Bars[key] = Math.Clamp(v, 0, 100);
    }

    private static string FormatClock(double mhz) =>
        mhz >= 1000 ? $"{mhz / 1000:0.00} GHz" : $"{mhz:0} MHz";

    public void Dispose()
    {
        _cts.Cancel();
        foreach (var c in new[] { _cpuLoad, _cpuPerf, _diskTime, _diskRead, _diskWrite })
        {
            try { c?.Dispose(); } catch { }
        }
        foreach (var c in _gpuCounters)
        {
            try { c.Dispose(); } catch { }
        }
    }
}
