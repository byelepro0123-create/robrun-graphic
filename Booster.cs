using System.Diagnostics;
using System.Text.RegularExpressions;

namespace RobRunBooster.Services;

public static class Booster
{
    private const string HighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

    /// <summary>Applications de la liste qui tournent actuellement.</summary>
    public static List<string> FindRunning(IEnumerable<string> names) =>
        names.Where(n => Process.GetProcessesByName(n).Length > 0).ToList();

    /// <summary>Applique les options choisies et renvoie un petit compte rendu.</summary>
    public static string Run(bool power, bool priority, bool close, string gameName, IEnumerable<string> closeList)
    {
        var report = new List<string>();

        if (power)
        {
            var ok = RunPowercfg("/setactive " + HighPerformance).exit == 0;
            report.Add(Loc.T(ok ? "Alimentation : performances élevées" : "Alimentation : changement impossible"));
        }

        if (close)
        {
            int closed = 0;
            foreach (var name in closeList)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        if (p.MainWindowHandle != IntPtr.Zero) p.CloseMainWindow(); else p.Kill();
                        closed++;
                    }
                    catch { }
                }
            }
            report.Add(string.Format(Loc.T("{0} processus fermé(s)"), closed));
        }

        if (priority) report.Add(SetGamePriority(gameName));

        if (report.Count == 0) return Loc.T("Aucune option activée : active au moins un interrupteur.");
        return string.Join("  ·  ", report);
    }

    private static string SetGamePriority(string gameName)
    {
        if (string.IsNullOrWhiteSpace(gameName)) return Loc.T("Jeu : indique son nom dans Réglages");
        var procs = Process.GetProcessesByName(gameName.Trim());
        if (procs.Length == 0) return Loc.T("Jeu non lancé : lance-le puis reclique sur Boost");
        int n = 0;
        foreach (var p in procs)
        {
            try { p.PriorityClass = ProcessPriorityClass.High; n++; } catch { }
        }
        return string.Format(Loc.T("Priorité du jeu : haute ({0})"), n);
    }

    public static string GetPowerPlanName()
    {
        var output = RunPowercfg("/getactivescheme").output;
        var m = Regex.Match(output, @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}");
        if (!m.Success) return "—";
        return m.Value.ToLowerInvariant() switch
        {
            "381b4222-f694-41f0-9685-ff5bb260df2e" => "Équilibré",
            "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" => "Performances élevées",
            "a1841308-3541-4fab-bc81-f71556f20b4a" => "Économie d'énergie",
            "e9a42b02-d5df-448d-aa00-03f14749eb61" => "Performances maximales",
            _ => "Personnalisé"
        };
    }

    private static (int exit, string output) RunPowercfg(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("powercfg", args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            using var p = Process.Start(psi);
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return (p.ExitCode, text);
        }
        catch { return (-1, ""); }
    }
}
