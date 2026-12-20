using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace LswitchGui;

/// <summary>
/// Elevation helpers modelled on stefansundin/superf4: relaunch this exe through
/// the UAC "runas" verb, and detect whether the current process is elevated.
/// </summary>
public static class ElevationService
{
    /// <summary>Exe to relaunch: the apphost exe for framework-dependent builds, the single file otherwise.</summary>
    public static string ExePath => Environment.ProcessPath ?? Application.ExecutablePath;

    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>
    /// Like superf4's "-elevate" handling: starts a new elevated instance (UAC
    /// prompt) with no arguments. Returns the started process, or null when the
    /// user declined the prompt or the launch failed, in which case the caller
    /// keeps running without elevation.
    /// </summary>
    public static Process? TryStartElevated()
    {
        var startInfo = new ProcessStartInfo(ExePath)
        {
            UseShellExecute = true,
            Verb = "runas",
        };
        try
        {
            return Process.Start(startInfo);
        }
        catch (Win32Exception)
        {
            // Includes ERROR_CANCELLED (1223) when the UAC prompt is declined.
            return null;
        }
    }
}
