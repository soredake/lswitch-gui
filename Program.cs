using System.Reflection;

namespace LswitchGui;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--version") || args.Contains("-v"))
        {
            Console.WriteLine($"lswitch-gui {GetVersion()}");
            return 0;
        }

        if (args.Contains("--help") || args.Contains("-h"))
        {
            Console.WriteLine("lswitch-gui - tray app that switches input language with a configurable key.");
            Console.WriteLine("Usage: lswitch-gui [--version|--help]");
            Console.WriteLine("With no arguments it starts in the system tray.");
            return 0;
        }

        // Replaced by the full tray application in the next commit.
        ApplicationConfiguration.Initialize();
        MessageBox.Show("lswitch-gui scaffold is running.", "lswitch-gui");
        return 0;
    }

    private static string GetVersion()
    {
        var version = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return version ?? typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";
    }
}
