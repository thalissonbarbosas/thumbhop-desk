using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// Sends mouse and keyboard input, and answers questions about the window in front.
static class Output
{
    // Tests set this to record what would be sent instead of sending it.
    public static Action<string> Hook = null;

    public const ushort ALT = 0x12, CTRL = 0x11, SHIFT = 0x10, WIN = 0x5B, TAB = 0x09, ENTER = 0x0D, ESC = 0x1B, F4 = 0x73,
        LEFT = 0x25, UP = 0x26, RIGHT = 0x27, DOWN = 0x28, VOLUME_DOWN = 0xAE, VOLUME_UP = 0xAF;

    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public int X;
        [FieldOffset(12)] public int Y;
        [FieldOffset(16)] public int Data;
        [FieldOffset(20)] public uint MouseFlags;
        [FieldOffset(8)] public ushort Key;
        [FieldOffset(10)] public ushort Scan;
        [FieldOffset(12)] public uint KeyFlags;
    }

    [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] input, int size);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint key, uint type);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("magnification.dll")] static extern bool MagInitialize();
    [DllImport("magnification.dll")] static extern bool MagShowSystemCursor(bool show);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string name, string title);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder text, ref int size);
    [DllImport("xinput1_4.dll")] static extern uint XInputSetState(uint index, ref uint motors);

    [ComImport, Guid("4ce576fa-83dc-4f88-951c-9d0782b4e376")] class TouchKeyboard { }
    [ComImport, Guid("37c994e7-432b-4834-a2f7-dce1f13b834b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ITipInvocation { void Toggle(IntPtr window); }

    public static void Mouse(uint flags, int data)
    {
        if (Hook != null) { Hook("mouse " + flags.ToString("X") + " " + data); return; }
        var input = new Input[1];
        input[0].MouseFlags = flags;
        input[0].Data = data;
        SendInput(1, input, 40);
    }

    public static void MoveBy(int dx, int dy)
    {
        if (Hook != null) { Hook("move " + dx + " " + dy); return; }
        Point p;
        if (!GetCursorPos(out p)) return;
        int left = GetSystemMetrics(76), top = GetSystemMetrics(77), width = GetSystemMetrics(78), height = GetSystemMetrics(79);
        long x = Math.Max(0, Math.Min(width - 1, p.X + dx - left)), y = Math.Max(0, Math.Min(height - 1, p.Y + dy - top));
        var input = new Input[1];
        input[0].X = (int)((x * 65536 + 32768) / width);
        input[0].Y = (int)((y * 65536 + 32768) / height);
        input[0].MouseFlags = 0x0001 | 0x8000 | 0x4000; // move, absolute, across every screen
        SendInput(1, input, 40);
    }

    static bool magnification;

    // Windows shows the cursor again by itself if this program ends.
    public static void ShowCursor(bool show)
    {
        if (Hook != null || (show && !magnification)) return;
        if (!magnification) magnification = MagInitialize();
        MagShowSystemCursor(show);
    }

    public static long CursorAt()
    {
        Point p;
        return GetCursorPos(out p) ? ((long)p.X << 32) + p.Y : 0;
    }

    public static void Keys(params ushort[] keys)
    {
        if (Hook != null) { Hook("keys " + string.Join("+", Array.ConvertAll(keys, k => k.ToString("X2")))); return; }
        var input = new Input[keys.Length * 2];
        for (int i = 0; i < keys.Length; i++)
        {
            Fill(ref input[i], keys[i], false);
            Fill(ref input[input.Length - 1 - i], keys[i], true);
        }
        SendInput((uint)input.Length, input, 40);
    }

    // The NVIDIA overlay misses shortcuts that are pressed and released at once.
    public static void SlowKeys(params ushort[] keys)
    {
        if (Hook != null) { Keys(keys); return; }
        ThreadPool.QueueUserWorkItem(delegate
        {
            var input = new Input[1];
            foreach (ushort key in keys) { Fill(ref input[0], key, false); SendInput(1, input, 40); Thread.Sleep(25); }
            Thread.Sleep(40);
            for (int i = keys.Length - 1; i >= 0; i--) { Fill(ref input[0], keys[i], true); SendInput(1, input, 40); Thread.Sleep(10); }
        });
    }

    static void Fill(ref Input input, ushort key, bool up)
    {
        bool extended = (key >= LEFT && key <= DOWN) || key == WIN || key == VOLUME_DOWN || key == VOLUME_UP;
        input.Type = 1;
        input.Key = key;
        input.Scan = (ushort)MapVirtualKey(key, 0);
        input.KeyFlags = (up ? 2u : 0u) | (extended ? 1u : 0u);
    }

    public static void ToggleKeyboard()
    {
        if (Hook != null) { Hook("keyboard"); return; }
        ThreadPool.QueueUserWorkItem(delegate
        {
            try { ((ITipInvocation)new TouchKeyboard()).Toggle(GetForegroundWindow()); }
            catch (Exception)
            {
                try { Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), @"microsoft shared\ink\TabTip.exe")); }
                catch (Exception) { }
            }
        });
    }

    public static void Vibrate()
    {
        if (Hook != null) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            for (uint i = 0; i < 4; i++) { uint on = 0x60006000; XInputSetState(i, ref on); }
            Thread.Sleep(180);
            for (uint i = 0; i < 4; i++) { uint off = 0; XInputSetState(i, ref off); }
        });
    }

    // Windows only lets a program come to the front if it sent the last input, so send an empty one first.
    public static void BringToFront(IntPtr window)
    {
        if (window == IntPtr.Zero || Hook != null) return;
        SendInput(1, new Input[1], 40);
        if (IsIconic(window)) ShowWindow(window, 9);
        SetForegroundWindow(window);
    }

    public static uint Pid(IntPtr window)
    {
        uint pid;
        GetWindowThreadProcessId(window, out pid);
        return pid;
    }

    public static string ProcessPath(uint pid)
    {
        IntPtr process = OpenProcess(0x1000, false, pid);
        if (process == IntPtr.Zero) return "";
        try
        {
            var text = new StringBuilder(1024);
            int size = text.Capacity;
            return QueryFullProcessImageName(process, 0, text, ref size) ? text.ToString() : "";
        }
        finally { CloseHandle(process); }
    }

    // Newer builds of Windows 11 let the controller choose in the open apps screen. Older ones need the cursor there.
    public static readonly bool RecentsReadController = Environment.OSVersion.Version.Build >= 26200;

    // Launchers that are made for a controller and read it by themselves while they are in front.
    public static bool ReadsController(IntPtr window)
    {
        string name = ClassName(window);
        if (name == "ShellUXFrameWindowClass") return true; // open apps in Xbox mode
        if (RecentsReadController && (name == "XamlExplorerHostIslandWindow" || name == "ForegroundStaging")) return true; // open apps on the desktop, and the step before it
        string path = ProcessPath(Pid(window));
        if (path.EndsWith("\\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) // a frame around the window of the app
        {
            IntPtr app = FindWindowEx(window, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
            if (app != IntPtr.Zero) path = ProcessPath(Pid(app));
        }
        if (path.IndexOf("\\Microsoft.GamingApp_", StringComparison.OrdinalIgnoreCase) >= 0) return true; // Xbox
        if (path.IndexOf("\\Microsoft.XboxGamingOverlay_", StringComparison.OrdinalIgnoreCase) >= 0) return true; // Game Bar
        if (path.EndsWith("\\Playnite.FullscreenApp.exe", StringComparison.OrdinalIgnoreCase)) return true;
        return path.EndsWith("\\steamwebhelper.exe", StringComparison.OrdinalIgnoreCase) && FillsScreen(window); // Big Picture
    }

    // Launchers that only work with a mouse.
    public static bool NeedsMouse(IntPtr window) { return ProcessPath(Pid(window)).EndsWith("\\Playnite.DesktopApp.exe", StringComparison.OrdinalIgnoreCase); }

    public static string ClassName(IntPtr window)
    {
        var text = new StringBuilder(200);
        GetClassName(window, text, 200);
        return text.ToString();
    }

    // In exclusive full screen the window is always on top, and the game minimizes itself when it loses the focus.
    public static bool IsExclusive(IntPtr window) { return FillsScreen(window) && (GetWindowLong(window, -20) & 8) != 0; }

    public static void SetNoActivate(IntPtr window, bool on)
    {
        int style = GetWindowLong(window, -20);
        SetWindowLong(window, -20, on ? style | 0x08000000 : style & ~0x08000000);
    }

    public static bool FillsScreen(IntPtr window)
    {
        Rect r;
        if (window == IntPtr.Zero || !GetWindowRect(window, out r)) return false;
        var screen = System.Windows.Forms.Screen.FromHandle(window).Bounds;
        if (r.Left > screen.Left || r.Top > screen.Top || r.Right < screen.Right || r.Bottom < screen.Bottom) return false;
        return (GetWindowLong(window, -16) & 0x00C00000) != 0x00C00000; // a title bar means a maximized window
    }
}
