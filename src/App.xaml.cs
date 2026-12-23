using System.IO;
using System.Windows;

namespace PrimeExtractor;

public partial class App : Application
{
    /// <summary>Several files chosen for "Add to archive"; empty otherwise.</summary>
    public static List<string> ToAdd { get; private set; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 2 && e.Args[0] == "--add")
        {
            if (AddCollector.Collect(Path.GetFullPath(e.Args[1])) is not { } paths) { Shutdown(); return; }
            ToAdd = paths;
        }
        new MainWindow().Show();
    }
}
