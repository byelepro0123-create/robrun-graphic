using System.IO;
using System.Windows;

namespace RobRunBooster;

public partial class App : Application
{
    public App()
    {
        // Si l'application plante au démarrage, on écrit l'erreur dans un fichier sur le Bureau.
        DispatcherUnhandledException += (s, e) => Report(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (s, e) => Report(e.ExceptionObject as Exception);
    }

    private static void Report(Exception ex)
    {
        try
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "RobRunBooster-erreur.txt");
            File.WriteAllText(path, DateTime.Now + Environment.NewLine + ex);
            MessageBox.Show(
                "Une erreur est survenue au démarrage.\nLe détail est écrit sur le Bureau : RobRunBooster-erreur.txt\n\n" + ex?.Message,
                "Rob Run Booster", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch { }
    }
}
