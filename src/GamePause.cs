using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Freezes a game while the quick menu is over it, because the game reads the same buttons.
// Windows itself resumes the game when the handle closes, so it never stays frozen if this program ends.
static class GamePause
{
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("ntdll.dll")] static extern int NtCreateProcessStateChange(out IntPtr handle, uint access, IntPtr attributes, IntPtr process, ulong reserved);
    [DllImport("ntdll.dll")] static extern int NtChangeProcessState(IntPtr handle, IntPtr process, int type, IntPtr extended, UIntPtr length, ulong reserved);

    // An anti-cheat could take a frozen game for tampering, so nothing is frozen while one is running.
    static readonly string[] AntiCheats = { "EasyAntiCheat", "EasyAntiCheat_EOS", "BEService", "BEService_x64", "vgc", "FACEITService", "EAAntiCheat.GameService", "GameGuard", "GameMon", "GameMon64" };

    static IntPtr state;

    public static bool Active { get { return state != IntPtr.Zero; } }

    public static void Start(IntPtr window)
    {
        if (Active) return;
        foreach (string name in AntiCheats) if (Process.GetProcessesByName(name).Length > 0) return;
        IntPtr process = OpenProcess(0x0A00, false, Output.Pid(window)); // set information, suspend and resume
        if (process == IntPtr.Zero) return;
        IntPtr handle;
        if (NtCreateProcessStateChange(out handle, 0x1F0001, IntPtr.Zero, process, 0) == 0)
        {
            if (NtChangeProcessState(handle, process, 0, IntPtr.Zero, UIntPtr.Zero, 0) == 0) state = handle;
            else CloseHandle(handle);
        }
        CloseHandle(process);
    }

    public static void End()
    {
        if (Active) CloseHandle(state);
        state = IntPtr.Zero;
    }
}