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
            Console.WriteLine("lswitch-gui --settings  Start in the tray with the Settings window open.");
            Console.WriteLine($"Settings: {AppSettingsStore.SettingsPath}");
            return 0;
        }

        using var mutex = new Mutex(initiallyOwned: true, "Local\\lswitch-gui", out var createdNew);
        if (!createdNew)
        {
            return 0; // already running in the tray
        }

        try
        {
            ApplicationConfiguration.Initialize();
            var settings = AppSettingsStore.Load();
            var openSettingsAtStartup = args.Contains("--settings");
            Application.Run(new TrayApplicationContext(settings, openSettingsAtStartup));
            return 0;
        }
        finally
        {
            if (createdNew)
            {
                mutex.ReleaseMutex();
            }
        }
    }

    private static string GetVersion()
    {
        var version = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return version ?? typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";
    }
}
