using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

struct PadState
{
    public int Buttons, Hat; // Hat: 0 centered, then clockwise, 1 up, 3 right, 5 down, 7 left
    public double LX, LY, RX, RY; // -1 to 1, positive is right and down
    public int Trigger; // 1 LT, -1 RT
}

enum Command { App1, App2, Recents, Notifications, QuickSettings, Keyboard, Mouse, Settings }

// Turns controller reports into shortcuts, menu navigation and mouse mode.
// Everything runs on the window thread, except Step, which moves the cursor.
static class Engine
{
    public const int A = 1, B = 2, X = 4, Y = 8, LB = 16, RB = 32, VIEW = 64, MENU = 128, L3 = 256, R3 = 512;
    public const int UP = 1 << 16, RIGHT = 1 << 17, DOWN = 1 << 18, LEFT = 1 << 19;
    public static readonly string[] Names = { "A", "B", "X", "Y", "LB", "RB", "View", "Menu", "L3", "R3" };

    const double SPEED = 1500, SLOW = 0.3, FAST = 2.2, SCROLL = 2600, DEAD_ZONE = 0.16;
    const int OPEN_MENU = 600, HOLD_MENU_BUTTON = 1000, BACK = 700, CLOSE = 2000;
    const int REPEAT_START = 400, REPEAT = 60, REPEAT_VOLUME = 110, REPEAT_UI = 90;

    // Full screen programs that are not games, so mouse mode stays on.
    static readonly HashSet<string> NotGames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "explorer", "XboxPcApp", "XboxPcAppFT", "GameBar", "Playnite.FullscreenApp", "Playnite.DesktopApp", "steamwebhelper",
        "chrome", "msedge", "firefox", "brave", "opera", "vlc", "Microsoft.Media.Player", "NVIDIA Overlay", "NVIDIA App", "POWERPNT" };

    class Pad
    {
        public int Buttons, Hat, Armed, UiKey, UiNext, ViewAt, HoldAt, R3At;
        public bool Busy, View, ViewUsed, Holding, R3Alone, R3Used;
    }

    static readonly object gate = new object();
    static readonly ManualResetEvent moving = new ManualResetEvent(false);
    static readonly Dictionary<IntPtr, Pad> pads = new Dictionary<IntPtr, Pad>();
    static IntPtr owner, returnTo, checkedWindow;
    static int switching;
    static IntPtr mouseWindow, refusedWindow;
    static bool needsMouse;
    static bool cursorHidden;
    static long hiddenAt;
    static bool mouse, paused, automatic, leftWindow, fromKeyboard, leftDown, rightDown;
    static int backPhase, backAt, hatKey, hatNext, lastHat, nextCheck, gameSeen, trigger;
    static uint acceptedGame;
    static double lx, ly, rx, ry, moveX, moveY, scrollX, scrollY;

    public static Config Config = new Config();
    public static Func<IntPtr> Front = Output.GetForegroundWindow;
    public static Func<IntPtr, bool> ReadsController = Output.ReadsController;
    public static bool RecentsReadController = Output.RecentsReadController;
    public static Func<IntPtr, bool> NeedsMouse = Output.NeedsMouse;
    public static Action<bool> ShowCursor = Output.ShowCursor;
    public static Func<long> CursorAt = Output.CursorAt;
    public static Func<int> Clock = () => Environment.TickCount;
    public static Func<bool> UiActive = () => false;
    public static Action<int> UiKey = delegate { };
    public static Action OpenMenu = delegate { };
    public static Action<Action> Defer = action => action(); // closes the quick menu before running the action
    public static Action<int> OpenApp = delegate { };
    public static Action OpenSettings = delegate { };
    public static Action<string, bool> Notify = delegate { };
    public static Func<IntPtr, string> PadName = delegate { return ""; };
    public static Action<int> Capture; // receives the next button, or 0 when canceled

    public static bool Released { get { lock (gate) { foreach (Pad pad in pads.Values) if (pad.Busy) return false; return true; } } }
    public static bool MouseOn { get { return mouse; } }

    public static void Start()
    {
        var thread = new Thread(Move) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        thread.Start();
    }

    public static string NameOf(int button)
    {
        for (int i = 0; i < Names.Length; i++) if (button == 1 << i) return Names[i];
        return "";
    }

    public static void Report(IntPtr device, PadState s)
    {
        lock (gate)
        {
            Pad pad;
            if (!pads.TryGetValue(device, out pad)) pads[device] = pad = new Pad();
            int now = Clock(), pressed = s.Buttons & ~pad.Buttons, released = pad.Buttons & ~s.Buttons;
            bool newHat = s.Hat != 0 && s.Hat != pad.Hat, viewTap = false;
            pad.Buttons = s.Buttons;
            pad.Hat = s.Hat;
            pad.Busy = s.Buttons != 0 || Direction(s) != 0;

            if (Capture != null)
            {
                pad.View = false;
                if (pressed == 0 && !newHat) return;
                var capture = Capture;
                Capture = null;
                int button = pressed & ~VIEW;
                capture(button & -button);
                return;
            }

            if ((pressed & VIEW) != 0)
            {
                pad.View = true;
                pad.ViewUsed = false;
                pad.ViewAt = now;
                pressed |= s.Buttons & MENU; // Menu may land a moment before View
            }
            if (pad.View)
            {
                for (int button = 1; button <= R3; button <<= 1)
                {
                    if (button == VIEW || (pressed & button) == 0) continue;
                    pad.ViewUsed = true;
                    pad.Armed &= ~button;
                    Command? command = Config.CommandFor(button);
                    if (command == null) continue;
                    // Many games use View and Menu together for a moment, so that pair has to be held.
                    if (button == MENU) { pad.Holding = true; pad.HoldAt = now; }
                    else Run(command.Value, device);
                }
                pressed = 0;
            }
            if ((released & MENU) != 0) pad.Holding = false;
            if ((released & VIEW) != 0)
            {
                viewTap = pad.View && !pad.ViewUsed;
                pad.View = pad.Holding = false;
            }

            if (UiActive())
            {
                ReleaseMouse();
                pad.Armed = 0;
                for (int button = 1; button <= R3; button <<= 1) if ((pressed & button) != 0) UiKey(button);
                int direction = pad.View ? 0 : Direction(s);
                if (direction != pad.UiKey)
                {
                    pad.UiKey = direction;
                    pad.UiNext = now + REPEAT_START;
                    if (direction != 0) UiKey(direction);
                }
                return;
            }
            pad.UiKey = 0;

            if ((s.Buttons & R3) == 0) pad.R3Used = false;
            else if (Config.Nvidia && !pad.View && !pad.R3Used && (s.Hat == 1 || s.Hat == 3 || s.Hat == 5))
            {
                pad.R3Used = true;
                if (s.Hat == 1) Output.SlowKeys(Output.ALT, 'R');
                else if (s.Hat == 3) Output.SlowKeys(Output.ALT, Output.SHIFT, 'R');
                else Output.SlowKeys(Output.ALT, 'Z');
                Output.Vibrate();
            }

            if (!mouse && !pad.View && ((pressed & ~VIEW) != 0 || Direction(s) != 0) && WantsMouse())
            {
                lastDevice = device;
                SetMouse(true, false);
                return; // this press only wakes the cursor up
            }
            UpdatePaused();
            if (mouse && !paused && device == owner) MouseReport(pad, s, pressed, released, viewTap, now);
        }
    }

    static bool WantsMouse()
    {
        IntPtr front = Front();
        if (front != mouseWindow)
        {
            mouseWindow = front;
            needsMouse = NeedsMouse(front);
            refusedWindow = IntPtr.Zero;
        }
        return needsMouse && front != refusedWindow;
    }

    static int Direction(PadState s)
    {
        if (s.Hat == 1) return UP;
        if (s.Hat == 3) return RIGHT;
        if (s.Hat == 5) return DOWN;
        if (s.Hat == 7) return LEFT;
        if (Math.Abs(s.LX) < 0.6 && Math.Abs(s.LY) < 0.6) return 0;
        if (Math.Abs(s.LX) > Math.Abs(s.LY)) return s.LX > 0 ? RIGHT : LEFT;
        return s.LY > 0 ? DOWN : UP;
    }

    static void MouseReport(Pad pad, PadState s, int pressed, int released, bool viewTap, int now)
    {
        lx = s.LX; ly = s.LY; rx = s.RX; ry = s.RY; trigger = s.Trigger;
        // A release only counts when the press also happened here, not in a menu or a shortcut.
        released &= pad.Armed;
        pad.Armed = (pad.Armed | pressed) & s.Buttons;

        if ((pressed & A) != 0) { leftDown = true; Output.Mouse(0x0002, 0); }
        if ((released & A) != 0 && leftDown) { leftDown = false; Output.Mouse(0x0004, 0); }
        if ((pressed & X) != 0) { rightDown = true; Output.Mouse(0x0008, 0); }
        if ((released & X) != 0 && rightDown) { rightDown = false; Output.Mouse(0x0010, 0); }
        if ((pressed & B) != 0) { backAt = now; backPhase = 1; }
        if ((released & B) != 0)
        {
            if (backPhase == 1 && now - backAt < BACK) { Output.Mouse(0x0080, 1); Output.Mouse(0x0100, 1); }
            backPhase = 0;
        }
        if ((pressed & Y) != 0) Output.ToggleKeyboard();
        if ((pressed & LB) != 0) Output.Keys(Output.CTRL, Output.SHIFT, Output.TAB);
        if ((pressed & RB) != 0) Output.Keys(Output.CTRL, Output.TAB);
        if ((pressed & L3) != 0) Output.Keys(Output.ALT, Output.TAB);
        if ((pressed & R3) != 0) { pad.R3At = now; pad.R3Alone = true; }
        if ((s.Buttons & R3) != 0 && (s.Hat != 0 || (s.Buttons & ~R3) != 0)) pad.R3Alone = false;
        if ((released & R3) != 0 && pad.R3Alone && now - pad.R3At < 600) OpenRecents();
        if ((released & MENU) != 0) Output.Keys(Output.ENTER);
        if (viewTap) Output.Keys(Output.ESC);

        int key = hatKey;
        if (s.Hat == 0 || pad.View || (s.Buttons & R3) != 0) key = 0;
        else if (s.Hat != lastHat && s.Hat % 2 == 1)
        {
            if (s.Hat == 1) key = trigger > 0 ? Output.VOLUME_UP : Output.UP;
            else if (s.Hat == 5) key = trigger > 0 ? Output.VOLUME_DOWN : Output.DOWN;
            else key = s.Hat == 3 ? Output.RIGHT : Output.LEFT;
        }
        lastHat = s.Hat;
        if (key == hatKey) return;
        hatKey = key;
        hatNext = now + REPEAT_START;
        if (key != 0) Output.Keys((ushort)key);
    }

    public static void Disconnected(IntPtr device)
    {
        lock (gate)
        {
            pads.Remove(device);
            if (mouse && device == owner) SetMouse(false, false);
        }
    }

    // Called every 50 ms.
    public static void Tick()
    {
        lock (gate)
        {
            int now = Clock();
            foreach (var entry in new List<KeyValuePair<IntPtr, Pad>>(pads))
            {
                Pad pad = entry.Value;
                if (pad.View && !pad.ViewUsed && now - pad.ViewAt >= OPEN_MENU)
                {
                    pad.ViewUsed = true;
                    lastDevice = entry.Key;
                    ReleaseMouse();
                    OpenMenu();
                }
                if (pad.Holding && now - pad.HoldAt >= HOLD_MENU_BUTTON)
                {
                    pad.Holding = false;
                    Command? command = Config.CommandFor(MENU);
                    if (command != null) Run(command.Value, entry.Key);
                }
                if (pad.UiKey != 0 && now - pad.UiNext >= 0)
                {
                    pad.UiNext = now + REPEAT_UI;
                    if (UiActive()) UiKey(pad.UiKey);
                }
            }
            UpdatePaused();
            if (cursorHidden && CursorAt() != hiddenAt) { cursorHidden = false; ShowCursor(true); }
            if (!mouse) return;
            if (!paused) HoldingBack(now);
            if (now - nextCheck < 0) return;
            nextCheck = now + 500;
            CheckWindow();
        }
    }

    // Two programs would answer to the same buttons, so the cursor waits until the launcher leaves the front.
    // The touch keyboard is the exception, because it can only be used with the cursor.
    static void UpdatePaused()
    {
        IntPtr front = mouse && !fromKeyboard ? Front() : IntPtr.Zero;
        bool late = switching != 0 && Clock() - switching >= 0; // the open apps did not come
        if (front == checkedWindow && !late) return;
        switching = 0;
        checkedWindow = front;
        paused = front != IntPtr.Zero && ReadsController(front);
        ReleaseMouse();
        foreach (Pad pad in pads.Values) pad.Armed = 0;
        UpdateCursor();
    }

    // The cursor is only in the way while the controller does not move it. A real mouse brings it back, see Tick.
    static void UpdateCursor()
    {
        bool hide = !mouse || paused;
        if (hide) hiddenAt = CursorAt();
        if (hide == cursorHidden) return;
        cursorHidden = hide;
        ShowCursor(!hide);
    }

    static IntPtr lastDevice;

    public static void RunFromMenu(Command command) { lock (gate) Run(command, lastDevice); }

    static void Run(Command command, IntPtr device)
    {
        Defer(delegate
        {
            lock (gate)
            {
                lastDevice = device;
                switch (command)
                {
                    case Command.App1: OpenApp(0); break;
                    case Command.App2: OpenApp(1); break;
                    case Command.Settings: OpenSettings(); break;
                    case Command.Mouse:
                        SetMouse(!mouse, false);
                        WantsMouse();
                        refusedWindow = mouse ? IntPtr.Zero : mouseWindow; // turned off here on purpose
                        break;
                    case Command.Recents: OpenRecents(); break;
                    case Command.Notifications: AutomaticMouse(false); Output.Keys(Output.WIN, 'N'); break;
                    case Command.QuickSettings: AutomaticMouse(false); Output.Keys(Output.WIN, 'A'); break;
                    case Command.Keyboard:
                        Output.ToggleKeyboard();
                        if (mouse && fromKeyboard) SetMouse(false, false); else AutomaticMouse(true);
                        break;
                }
            }
        });
    }

    // The screen takes a moment to open, so mouse mode starts to wait right away.
    static void OpenRecents()
    {
        if (!RecentsReadController) AutomaticMouse(false);
        else if (mouse)
        {
            ReleaseMouse();
            paused = true;
            switching = Clock() + 1500;
            UpdateCursor();
        }
        Output.Keys(Output.WIN, Output.TAB);
    }

    // These screens need a cursor. Mouse mode goes away when the window that was in front comes back.
    static void AutomaticMouse(bool keyboard)
    {
        if (mouse) return;
        SetMouse(true, true);
        fromKeyboard = keyboard;
    }

    public static void SetMouse(bool on, bool isAutomatic)
    {
        lock (gate)
        {
            if (mouse == on) return;
            ReleaseMouse();
            mouse = on;
            automatic = isAutomatic;
            fromKeyboard = leftWindow = false;
            gameSeen = 0;
            nextCheck = Clock() + 500;
            if (on)
            {
                owner = lastDevice;
                returnTo = Front();
                acceptedGame = Output.Pid(returnTo); // turned on inside a game: respect that
                moving.Set();
            }
            else moving.Reset();
            foreach (Pad pad in pads.Values) pad.Armed = 0;
            UpdatePaused();
            UpdateCursor();
        }
        if (on && paused && !isAutomatic)
        {
            Notify(Strings.Get("mouse_waits"), true);
            return;
        }
        string name = on ? PadName(owner) : "";
        Notify(Strings.Get(on ? "mouse_is_on" : "mouse_is_off") + (name == "" ? "" : "  ·  " + name), on);
        Output.Vibrate();
    }

    static void CheckWindow()
    {
        IntPtr front = Front();
        if (front != returnTo) leftWindow = true;
        if (automatic && leftWindow && !fromKeyboard && front == returnTo) { SetMouse(false, false); return; }
        if (IsGame(front) && Output.Pid(front) != acceptedGame) { if (++gameSeen >= 2) SetMouse(false, false); }
        else gameSeen = 0;
    }

    public static bool IsGame(IntPtr window)
    {
        if (!Output.FillsScreen(window)) return false;
        string path = Output.ProcessPath(Output.Pid(window));
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";
        return path != "" && !path.StartsWith(windows, StringComparison.OrdinalIgnoreCase) && !NotGames.Contains(Path.GetFileNameWithoutExtension(path));
    }

    static void HoldingBack(int now)
    {
        if (backPhase == 1 && now - backAt >= BACK)
        {
            backPhase = 2;
            string name = ClosableApp();
            Notify(name == "" ? Strings.Get("nothing_to_close") : string.Format(Strings.Get("keep_holding"), name), false);
        }
        else if (backPhase == 2 && now - backAt >= CLOSE)
        {
            backPhase = 3;
            if (ClosableApp() != "") Output.Keys(Output.ALT, Output.F4);
        }
    }

    // On the desktop and on Windows' own screens, Alt+F4 would open the shutdown dialog.
    static string ClosableApp()
    {
        if (Output.Hook != null) return "test";
        IntPtr window = Output.GetForegroundWindow();
        if (window == IntPtr.Zero) return "";
        try
        {
            string name = Process.GetProcessById((int)Output.Pid(window)).ProcessName;
            switch (name.ToLowerInvariant())
            {
                case "explorer": return Output.ClassName(window) == "CabinetWClass" ? "Explorer" : "";
                case "shellhost": case "searchhost": case "startmenuexperiencehost": case "shellexperiencehost": case "textinputhost": case "lockapp": return "";
                default: return name;
            }
        }
        catch (Exception) { return ""; }
    }

    static void ReleaseMouse()
    {
        if (leftDown) { leftDown = false; Output.Mouse(0x0004, 0); }
        if (rightDown) { rightDown = false; Output.Mouse(0x0010, 0); }
        lx = ly = rx = ry = 0;
        trigger = hatKey = lastHat = backPhase = 0;
    }

    static double Curve(double x, double y, out double unitX, out double unitY)
    {
        double length = Math.Sqrt(x * x + y * y);
        unitX = unitY = 0;
        if (length < DEAD_ZONE) return 0;
        unitX = x / length;
        unitY = y / length;
        return Math.Pow(Math.Min(1, (length - DEAD_ZONE) / (0.97 - DEAD_ZONE)), 2);
    }

    static void Move()
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            moving.WaitOne();
            timeBeginPeriod(1);
            double before = watch.Elapsed.TotalSeconds;
            while (mouse)
            {
                Thread.Sleep(7);
                double now = watch.Elapsed.TotalSeconds;
                Step(Math.Min(0.05, now - before));
                before = now;
            }
            timeEndPeriod(1);
        }
    }

    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

    public static void Step(double seconds)
    {
        lock (gate)
        {
            if (!mouse || paused) return;
            double ux, uy;
            double move = Curve(lx, ly, out ux, out uy) * SPEED * Config.Speed / 100 * (trigger > 0 ? SLOW : trigger < 0 ? FAST : 1) * seconds;
            if (move == 0) moveX = moveY = 0;
            moveX += ux * move;
            moveY += uy * move;
            int px = (int)moveX, py = (int)moveY;
            if (px != 0 || py != 0) { moveX -= px; moveY -= py; Output.MoveBy(px, py); }

            double scroll = Curve(rx, ry, out ux, out uy) * SCROLL * Config.Scroll / 100 * seconds;
            if (scroll == 0) scrollX = scrollY = 0;
            else if (Math.Abs(uy) >= Math.Abs(ux)) scrollY -= Math.Sign(uy) * scroll;
            else scrollX += Math.Sign(ux) * scroll;
            if (Math.Abs(scrollY) >= 30) { int n = (int)(scrollY / 30) * 30; scrollY -= n; Output.Mouse(0x0800, n); }
            if (Math.Abs(scrollX) >= 30) { int n = (int)(scrollX / 30) * 30; scrollX -= n; Output.Mouse(0x1000, n); }

            int now = Clock();
            if (hatKey != 0 && now - hatNext >= 0)
            {
                hatNext = now + (hatKey >= Output.VOLUME_DOWN ? REPEAT_VOLUME : REPEAT);
                Output.Keys((ushort)hatKey);
            }
        }
    }
}
