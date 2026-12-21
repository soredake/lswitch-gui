using System.Reflection;
using System.Security;

namespace LswitchGui;

internal static class Program
{
    private const string MutexName = @"Local\lswitch-gui";
    private static readonly TimeSpan ElevatedHandoverTimeout = TimeSpan.FromSeconds(5);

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
            Console.WriteLine("Usage: lswitch-gui [--version|--help|--settings|-elevate]");
            Console.WriteLine("With no arguments it starts in the system tray.");
            Console.WriteLine("lswitch-gui --settings  Start in the tray with the Settings window open.");
            Console.WriteLine($"lswitch-gui {AutostartService.ElevateArgument}     Used by the elevated auto-start entry: relaunch elevated (UAC).");
            Console.WriteLine($"Settings: {AppSettingsStore.SettingsPath}");
            return 0;
        }

        var elevated = ElevationService.IsElevated();
        if (!elevated && args.Contains(AutostartService.ElevateArgument))
        {
            // Superf4-style handoff: the auto-start entry asks for elevation, so
            // spawn an elevated instance and let this one exit. If the UAC prompt
            // is declined, keep running without elevation.
            if (ElevationService.TryStartElevated() is not null)
            {
                return 0;
            }
        }

        var mutex = AcquireSingleInstance(elevated);
        if (mutex is null)
        {
            return 0; // already running (or owned by an elevated instance we cannot open)
        }

        try
        {
            ApplicationConfiguration.Initialize();
            var settings = AppSettingsStore.Load();
            var openSettingsAtStartup = args.Contains("--settings");
            Application.Run(new TrayApplicationContext(settings, elevated, openSettingsAtStartup));
            return 0;
        }
        finally
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }

    /// <summary>
    /// Takes the single-instance mutex. An elevated instance may be starting
    /// while the non-elevated parent that launched it is still exiting, so an
    /// elevated process waits briefly for the handover to finish.
    /// </summary>
    private static Mutex? AcquireSingleInstance(bool elevated)
    {
        var deadline = DateTime.UtcNow + (elevated ? ElevatedHandoverTimeout : TimeSpan.Zero);
        while (true)
        {
            try
            {
                var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
                if (createdNew)
                {
                    return mutex;
                }

                mutex.Dispose();
            }
            catch (UnauthorizedAccessException)
            {
                // Owned by an elevated instance; a non-elevated process cannot open it.
                return null;
            }

            if (DateTime.UtcNow >= deadline)
            {
                return null;
            }

            Thread.Sleep(100);
        }
    }

    private static string GetVersion()
    {
        var version = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        // Strip the SourceLink commit suffix ("0.0.1+abc1234") so --version matches the installer version.
        version = version?.Split('+')[0];
        return version ?? typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";
    }
}
