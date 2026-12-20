using System.Runtime.InteropServices;

namespace LswitchGui;

/// <summary>
/// Low-level keyboard hook equivalent of Haali's lswitch.c: when the configured
/// key is pressed, post WM_INPUTLANGCHANGEREQUEST/HKL_NEXT to the foreground
/// window and swallow the key so it never reaches the active application.
/// Must be started on a thread running a WinForms message loop (the UI thread).
/// </summary>
public sealed class KeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
    private const nuint HKL_NEXT = 1;
    private const uint LLKHF_INJECTED = 0x00000010;

    private IntPtr _hook = IntPtr.Zero;
    private LowLevelKeyboardProc? _proc;

    public int KeyCode { get; private set; }

    public bool IsInstalled => _hook != IntPtr.Zero;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    public void Start(int keyCode)
    {
        if (IsInstalled && KeyCode == keyCode)
        {
            return;
        }

        Stop();
        KeyCode = keyCode;
        _proc ??= HookProc;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
        {
            throw new InvalidOperationException(
                $"SetWindowsHookEx(WH_KEYBOARD_LL) failed (Win32 error {Marshal.GetLastWin32Error()}).");
        }
    }

    public void Stop()
    {
        if (!IsInstalled)
        {
            return;
        }

        UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
        {
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        if (nCode == 0) // HC_ACTION
        {
            var ks = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if (ks.vkCode == KeyCode && (ks.flags & LLKHF_INJECTED) == 0)
            {
                if (wParam == (IntPtr)WM_KEYDOWN)
                {
                    var foreground = GetForegroundWindow();
                    if (foreground != IntPtr.Zero)
                    {
                        PostMessage(foreground, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, (IntPtr)HKL_NEXT);
                    }
                }

                return (IntPtr)1; // swallow the key, like lswitch.c
            }
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose() => Stop();

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
