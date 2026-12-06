using System.Diagnostics;
using System.Net.NetworkInformation;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;

namespace RobRunBooster.Services;

/// <summary>Photo des valeurs à afficher dans le tableau de bord.</summary>
public class Snapshot
{
    public Dictionary<string, string> Values = new();   // "GPU.Utilisation" -> "45 %"
    public Dictionary<string, double> Bars = new();     // "GPU.Utilisation" -> 45 (0 à 100)
    public Dictionary<string, string> Names = new();    // "GPU" -> "NVIDIA GeForce ..."
}

internal class UpdateVisitor : IVisitor
{
    public void VisitComputer(IComputer computer) => computer.Traverse(this);
    public void VisitHardware(IHardware hardware)
    {
        hardware.Update();
        foreach (var sub in hardware.SubHardware) sub.Accept(this);
    }
    public void VisitSensor(ISensor sensor) { }
    public void VisitParameter(IParameter parameter) { }
}

public sealed class HardwareMonitor : IDisposable
{
    private readonly Computer _pc = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true,
        IsMemoryEnabled = true,
        IsStorageEnabled = true
    };

    private bool _open;
    private readonly CancellationTokenSource _cts = new();
    private double _pingMs = -1;
    private readonly Queue<bool> _pingHistory = new();
    private long _lastRx, _lastTx;
    private DateTime _lastNet = DateTime.MinValue;
    private string _plan = "—";
    private DateTime _planAt = DateTime.MinValue;

    public void Start()
    {
        try { _pc.Open(); _open = true; } catch { _open = false; }
        Task.Run(PingLoop);
    }

    // ---------- Lecture principale ----------
    public Snapshot Read(string[] closeList)
    {
        var s = new Snapshot();

        if (_open)
        {
            try { _pc.Accept(new UpdateVisitor()); } catch { }

            var cpu = _pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);
            var gpu = _pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.GpuNvidia)
                   ?? _pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.GpuAmd)
                   ?? _pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.GpuIntel);
            var mem = _pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Memory);
            var disk = _pc.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Storage);

            // GPU
            if (gpu != null)
            {
                s.Names["GPU"] = gpu.Name;
                SetPct(s, "GPU.Utilisation", Exact(gpu, SensorType.Load, "GPU Core"));
                SetTemp(s, "GPU.Température", Like(gpu, SensorType.Temperature, "GPU Core") ?? Any(gpu, SensorType.Temperature));
                var used = Exact(gpu, SensorType.SmallData, "GPU Memory Used");
                var total = Exact(gpu, SensorType.SmallData, "GPU Memory Total");
                if (used.HasValue && total.HasValue && total > 0)
                {
                    s.Values["GPU.VRAM"] = $"{used / 1024:0.0} / {total / 1024:0.0} Go";
                    s.Bars["GPU.VRAM"] = used.Value / total.Value * 100;
                }
                SetClock(s, "GPU.Fréquence", Exact(gpu, SensorType.Clock, "GPU Core"));
            }

            // CPU
            if (cpu != null)
            {
                s.Names["CPU"] = cpu.Name;
                SetPct(s, "CPU.Utilisation", Exact(cpu, SensorType.Load, "CPU Total"));
                SetTemp(s, "CPU.Température",
                    Like(cpu, SensorType.Temperature, "Package")
                    ?? Like(cpu, SensorType.Temperature, "Tctl")
                    ?? Like(cpu, SensorType.Temperature, "Tdie")
                    ?? Like(cpu, SensorType.Temperature, "Core")
                    ?? Any(cpu, SensorType.Temperature));

                var clocks = cpu.Sensors
                    .Where(x => x.SensorType == SensorType.Clock && x.Name.StartsWith("CPU Core") && x.Value.HasValue)
                    .Select(x => x.Value.Value).ToList();
                if (clocks.Count > 0) SetClock(s, "CPU.Fréquence", clocks.Average());

                var loads = cpu.Sensors
                    .Where(x => x.SensorType == SensorType.Load && x.Name.StartsWith("CPU Core #") && x.Value.HasValue)
                    .Select(x => x.Value.Value).ToList();
                if (loads.Count > 0) s.Values["CPU.Cœurs actifs"] = $"{loads.Count(l => l > 10)} / {loads.Count}";
            }

            // RAM
            if (mem != null)
            {
                var used = Exact(mem, SensorType.Data, "Memory Used");
                var avail = Exact(mem, SensorType.Data, "Memory Available");
                if (used.HasValue && avail.HasValue)
                {
                    var total = used.Value + avail.Value;
                    s.Values["RAM.Utilisée"] = $"{used:0.0} Go";
                    s.Bars["RAM.Utilisée"] = total > 0 ? used.Value / total * 100 : 0;
                    s.Values["RAM.Disponible"] = $"{avail:0.0} Go";
                    s.Values["RAM.Total"] = $"{total:0.0} Go";
                    s.Names["RAM"] = $"{total:0} Go";
                }
                var virt = Exact(mem, SensorType.Data, "Virtual Memory Used");
                if (virt.HasValue) s.Values["RAM.Fichier d'échange"] = $"{virt:0.0} Go";
            }

            // Disque
            if (disk != null)
            {
                s.Names["Disque"] = disk.Name;
                SetPct(s, "Disque.Activité", Exact(disk, SensorType.Load, "Total Activity"));
                var rd = Exact(disk, SensorType.Throughput, "Read Rate");
                var wr = Exact(disk, SensorType.Throughput, "Write Rate");
                if (rd.HasValue) s.Values["Disque.Lecture"] = $"{rd / 1048576:0.0} Mo/s";
                if (wr.HasValue) s.Values["Disque.Écriture"] = $"{wr / 1048576:0.0} Mo/s";
                SetTemp(s, "Disque.Température", Any(disk, SensorType.Temperature));
            }
        }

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
    private static float? Exact(IHardware h, SensorType t, string name) =>
        h.Sensors.FirstOrDefault(x => x.SensorType == t && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

    private static float? Like(IHardware h, SensorType t, string part) =>
        h.Sensors.FirstOrDefault(x => x.SensorType == t && x.Value.HasValue
            && x.Name.Contains(part, StringComparison.OrdinalIgnoreCase))?.Value;

    private static float? Any(IHardware h, SensorType t) =>
        h.Sensors.FirstOrDefault(x => x.SensorType == t && x.Value.HasValue)?.Value;

    private static void SetPct(Snapshot s, string key, double? v)
    {
        if (!v.HasValue) return;
        s.Values[key] = $"{v:0} %";
        s.Bars[key] = Math.Clamp(v.Value, 0, 100);
    }

    private static void SetTemp(Snapshot s, string key, double? v)
    {
        if (!v.HasValue) return;
        s.Values[key] = $"{v:0} °C";
        s.Bars[key] = Math.Clamp(v.Value, 0, 100);
    }

    private static void SetClock(Snapshot s, string key, double? v)
    {
        if (!v.HasValue) return;
        s.Values[key] = v >= 1000 ? $"{v / 1000:0.00} GHz" : $"{v:0} MHz";
    }

    public void Dispose()
    {
        _cts.Cancel();
        try { _pc.Close(); } catch { }
    }
}
