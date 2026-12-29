using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.ApplicationModel;

// Tests.exe            checks the shortcuts and mouse mode with simulated reports; nothing is sent to Windows
// Tests.exe icon FILE  writes the program's icon
// Tests.exe docs DIR   writes the images of the README
static class Tests
{
    static readonly IntPtr pad = new IntPtr(1);
    static readonly List<string> log = new List<string>();
    static readonly List<int> uiKeys = new List<int>();
    static int now = 1000, failures, menus;
    static bool needs, ui, launcher, cursor = true;
    static long cursorAt;
    static IntPtr front = new IntPtr(10);

    static void Report(int buttons, int hat = 0, double lx = 0, double ly = 0, double ry = 0, int trigger = 0)
    {
        Engine.Report(pad, new PadState { Buttons = buttons, Hat = hat, LX = lx, LY = ly, RY = ry, Trigger = trigger });
    }

    static void Wait(int ms) { for (int i = 0; i < ms; i += 50) { now += 50; Engine.Tick(); Engine.Step(0.05); } }
    static void Tap(int buttons, int hat = 0, int trigger = 0) { Report(buttons, hat, trigger: trigger); Wait(50); Report(0); }
    static string Take() { string s = string.Join(", ", log); log.Clear(); return s; }

    static void Check(string name, string expected, string actual)
    {
        bool ok = expected == actual;
        if (!ok) failures++;
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "\n      expected: " + expected + "\n      actual:   " + actual));
    }

    static void Check(string name, bool ok) { Check(name, "True", ok.ToString()); }

    [STAThread]
    static int Main(string[] args)
    {
        Config.File = Path.Combine(Path.GetTempPath(), "thumbhop-desk-test.ini");
        if (args.Length == 2 && args[0] == "icon") { WriteIcon(args[1]); return 0; }
        if (args.Length == 2 && args[0] == "docs") { WriteDocs(args[1]); return 0; }
        if (args.Length == 2 && args[0] == "assets") { WriteAssets(args[1]); return 0; }
        if (args.Length == 2 && args[0] == "packaged") return CheckPackage(args[1]);

        Output.Hook = log.Add;
        Engine.Clock = () => now;
        Engine.Front = () => front;
        Engine.RecentsReadController = false;
        Engine.NeedsMouse = handle => needs;
        Engine.ShowCursor = show => cursor = show;
        Engine.CursorAt = () => cursorAt;
        Engine.ReadsController = handle => launcher;
        Engine.UiActive = () => ui;
        Engine.UiKey = uiKeys.Add;
        Engine.OpenMenu = () => menus++;
        Engine.OpenApp = slot => log.Add("app " + slot);
        Engine.OpenSettings = () => log.Add("settings");
        Engine.Config.Language = "en";
        Engine.Config.Nvidia = true;

        Tap(Engine.A); Report(0, 0, 1); Wait(200); Report(0);
        Check("mouse mode starts off", "", Take());

        Report(Engine.VIEW); Wait(200); Report(0);
        Check("a View tap does nothing with mouse mode off", "", Take());
        Report(Engine.VIEW); Wait(500); Check("half a second of View is not enough", menus == 0);
        Wait(200); Check("holding View opens the menu", menus == 1); Wait(2000); Check("only once", menus == 1); Report(0);

        Report(Engine.VIEW); Report(Engine.VIEW | Engine.RB); Report(Engine.VIEW); Wait(1000); Report(0);
        Check("View + RB opens app 1", "app 0", Take());
        Check("a shortcut does not open the menu", menus == 1);
        Report(Engine.VIEW); Report(Engine.VIEW | Engine.LB); Report(Engine.VIEW | Engine.LB | Engine.L3); Report(0);
        Check("two shortcuts in one hold", "app 1, settings", Take());

        Report(Engine.VIEW | Engine.MENU); Wait(500); Report(0); Wait(1000);
        Check("View + Menu for half a second does nothing", !Engine.MouseOn);
        Report(Engine.MENU); Report(Engine.VIEW | Engine.MENU); Wait(1050);
        Check("one second turns mouse mode on", Engine.MouseOn);
        Wait(1500); Check("holding on does not turn it off", Engine.MouseOn); Report(0); Wait(100);
        Check("turning on sends nothing", "", Take());

        Tap(Engine.A); Check("A clicks", "mouse 2 0, mouse 4 0", Take());
        Tap(Engine.X); Check("X right clicks", "mouse 8 0, mouse 10 0", Take());
        Tap(Engine.B); Check("a B tap goes back", "mouse 80 1, mouse 100 1", Take());
        Tap(Engine.Y); Check("Y opens the keyboard", "keyboard", Take());
        Tap(Engine.LB); Tap(Engine.RB); Check("LB and RB change tabs", "keys 11+10+09, keys 11+09", Take());
        Tap(Engine.MENU); Tap(Engine.VIEW); Check("Menu is Enter, View is Esc", "keys 0D, keys 1B", Take());
        Tap(Engine.L3); Tap(Engine.R3); Check("L3 is Alt+Tab, R3 is Win+Tab", "keys 12+09, keys 5B+09", Take());
        foreach (int hat in new[] { 1, 3, 5, 7 }) Tap(0, hat);
        Check("arrows", "keys 26, keys 27, keys 28, keys 25", Take());
        Tap(0, 1, 1); Tap(0, 5, 1); Check("LT + D-pad is the volume", "keys AF, keys AE", Take());
        Report(0, 5, trigger: 1); Report(0, 5); Report(0); Check("letting LT go first is not an arrow", "keys AE", Take());
        Report(0, 5); Wait(700); Report(0); int repeats = log.Count; log.Clear(); Wait(300);
        Check("a held arrow repeats, then stops", repeats >= 4 && log.Count == 0); Take();

        Report(Engine.B); Wait(1600); Report(0); Check("B for 1.6 s does nothing", "", Take());
        Report(Engine.B); Wait(2100); Check("B for 2 s closes the app", "keys 12+73", Take());
        Wait(2500); Report(0); Check("only once", "", Take());

        Func<int, int> speed = trigger => { Report(0, 0, 1, trigger: trigger); Wait(200); Report(0); int sum = 0; foreach (string s in log) sum += int.Parse(s.Split(' ')[1]); log.Clear(); return sum; };
        int slow = speed(1), normal = speed(0), fast = speed(-1);
        Check("LT slows and RT speeds the cursor", slow > 0 && slow < normal && normal < fast);
        Report(0, 0, 0.1, 0.1); Wait(300); Report(0); Check("the dead zone is ignored", "", Take());
        Report(0, 0, 0, 0, 1); Wait(200); Report(0); Check("right stick down scrolls down", Take().Contains("mouse 800 -"));

        Report(Engine.A); Report(Engine.A | Engine.VIEW); Report(Engine.VIEW); Report(0); Check("View during a drag keeps the click whole", "mouse 2 0, mouse 4 0, keys 1B", Take());
        Report(Engine.VIEW); Report(Engine.VIEW | Engine.A); Report(0); Check("View + A is a shortcut, not a click", "keys 5B+09", Take());

        Report(Engine.R3); Report(Engine.R3, 1); Report(Engine.R3); Report(Engine.R3, 3); Report(0); Check("R3 + up is only the NVIDIA overlay", "keys 12+52", Take());
        Engine.Config.Nvidia = false; Report(Engine.R3); Report(Engine.R3, 1); Report(0); Check("and it can be turned off", "", Take()); Engine.Config.Nvidia = true;

        ui = true; Report(Engine.A); Report(0); Report(0, 5); Wait(700); Report(0); Report(0, 0, -1); Report(0);
        Check("the menu gets the buttons", uiKeys[0] == Engine.A && uiKeys[1] == Engine.DOWN && uiKeys.Count >= 5 && uiKeys[uiKeys.Count - 1] == Engine.LEFT);
        Report(Engine.B); ui = false; Report(0); Check("a button that closed the menu does not go back too", "", Take());

        Report(Engine.A); Engine.Disconnected(pad); Check("disconnecting lets the click go and turns off", "mouse 2 0, mouse 4 0", Take()); Check("mouse mode is off", !Engine.MouseOn);

        Report(Engine.VIEW); Report(Engine.VIEW | Engine.Y); Report(0); Check("notifications", "keys 5B+4E", Take()); Check("turn mouse mode on", Engine.MouseOn); Engine.SetMouse(false, false);
        Report(Engine.VIEW); Report(Engine.VIEW | Engine.X); Report(0); Check("the keyboard turns mouse mode on", Engine.MouseOn);
        Report(Engine.VIEW); Report(Engine.VIEW | Engine.X); Report(0); Check("and off when it closes", !Engine.MouseOn); Take();

        Report(Engine.VIEW | Engine.MENU); Wait(1050); Report(0); Wait(50); Report(Engine.A); Take();
        launcher = true; front = new IntPtr(11); Wait(50); Check("a launcher in front lets the click go", "mouse 4 0", Take()); Report(0);
        Report(0, 0, 1); Wait(300); Report(0); Tap(Engine.A); Tap(Engine.VIEW); Tap(0, 1); Report(Engine.B); Wait(2200); Report(0);
        Check("and gets the controller for itself", "", Take()); Check("with mouse mode waiting", Engine.MouseOn);
        Report(Engine.VIEW); Report(Engine.VIEW | Engine.RB); Report(0); Check("shortcuts still work there", "app 0", Take());
        launcher = false; front = new IntPtr(12); Tap(Engine.A); Check("the cursor is back in the next app", "mouse 2 0, mouse 4 0", Take());
        Check("the cursor is visible in mouse mode", cursor); Engine.SetMouse(false, false); Check("and hidden without it", !cursor);
        Wait(200); Check("while nobody moves it", !cursor); cursorAt = 5; Wait(100); Check("a real mouse brings it back", cursor);
        Take(); Report(Engine.VIEW); Report(Engine.VIEW | Engine.A); Report(0); Take(); Check("open apps turn mouse mode on", Engine.MouseOn);
        launcher = true; front = new IntPtr(13); Tap(Engine.A); Check("but not where the controller already works", "", Take());
        Wait(1100); Check("it waits there", Engine.MouseOn && !cursor); launcher = false; front = new IntPtr(14); Wait(100); Check("and comes in the chosen app", Engine.MouseOn && cursor);
        front = new IntPtr(12); Wait(1100); Check("until the first window is back", !Engine.MouseOn);
        needs = true; front = new IntPtr(15); Take(); Tap(Engine.A); Check("a launcher without controller support turns mouse mode on", Engine.MouseOn); Check("without clicking", "", Take());
        Tap(Engine.A); Check("then A clicks", "mouse 2 0, mouse 4 0", Take());
        Report(Engine.VIEW | Engine.MENU); Wait(1050); Report(0); Tap(Engine.A); Check("turned off there, it stays off", !Engine.MouseOn);
        needs = false; front = new IntPtr(12); Tap(Engine.A); needs = true; front = new IntPtr(15); Report(0, 0, 1); Report(0); Check("until the launcher opens again", Engine.MouseOn);
        Engine.RecentsReadController = true; Take(); Tap(Engine.R3); Check("open apps make mouse mode wait at once", !cursor); Take(); Tap(Engine.A); Check("before the screen even shows", "", Take());
        launcher = true; front = new IntPtr(16); Wait(2000); Tap(Engine.A); Check("and while it is open", "", Take()); launcher = false; front = new IntPtr(17); Wait(100); Tap(Engine.A); Check("then A clicks in the chosen app", "mouse 2 0, mouse 4 0", Take());
        Tap(Engine.R3); Take(); Wait(1700); Tap(Engine.A); Check("or here, if the screen did not open", "mouse 2 0, mouse 4 0", Take());
        Engine.SetMouse(false, false); needs = false; front = new IntPtr(12); Take(); Report(Engine.VIEW); Report(Engine.VIEW | Engine.A); Report(0); Check("open apps do not turn mouse mode on", "keys 5B+09", Take()); Check("when the controller works there", !Engine.MouseOn);
        Engine.RecentsReadController = false; Tap(Engine.A); Take();
        Report(Engine.A); Check("a held button counts as pressed", !Engine.Released); Report(0, 0, 1); Check("and so does a tilted stick", !Engine.Released); Report(0); Check("until all is released", Engine.Released);
        Take();
        Check("the version comes from the address of the release", "1.10.2", "" + Updater.VersionIn("https://github.com/a/b/releases/tag/v1.10.2"));
        Check("which may not have one", Updater.VersionIn("https://github.com/a/b/releases") == null && Updater.VersionIn(null) == null && Updater.VersionIn("x/tag/vnext") == null);
        Check("1.10 is newer than 1.9", Updater.VersionIn("/tag/v1.10.0") > Updater.VersionIn("/tag/v1.9.9"));
        Check("the hash is the one of the file", "ab12", Updater.HashIn("ffff  other.exe\nAB12  a.exe\n", "a.exe")); Check("or none", "", Updater.HashIn("ab12  b.exe\n", "a.exe"));
        int captured = -1; Engine.Capture = b => captured = b; Report(Engine.X); Report(0); Check("capture takes one button", captured == Engine.X && Engine.Capture == null);
        Engine.Capture = b => captured = b; Report(0, 1); Report(0); Check("the D-pad cancels it", captured == 0);
        Engine.Config.Assign(Command.Recents, Engine.RB);
        Check("a button does one thing", Engine.Config.Buttons[(int)Command.App1] == 0 && Engine.Config.CommandFor(Engine.RB) == Command.Recents);
        Engine.Config.Pads["AABBCCDDEEFF"] = "Test = pad"; Engine.Config.Speed = 140; Engine.Config.Save(); Config copy = Config.Load();
        Check("settings survive a restart", copy.Speed == 140 && copy.Pads["AABBCCDDEEFF"] == "Test = pad" && copy.Buttons[0] == 0 && copy.CommandFor(Engine.RB) == Command.Recents);
        var window = new SettingsWindow(() => 1);
        window.ShowTab(0);
        Func<int, string> press = key => { window.Press(key); return window.Where; };
        Check("the D-pad moves through the tabs", "mouse, apps, mouse", press(Engine.DOWN) + ", " + press(Engine.DOWN) + ", " + press(Engine.UP));
        Check("A enters the page and the D-pad moves in it", "mouse 0, mouse 1", press(Engine.A) + ", " + press(Engine.DOWN));
        int before = Engine.Config.Scroll; press(Engine.RIGHT); Check("right adjusts a value", Engine.Config.Scroll == before + 10);
        press(Engine.DOWN); Check("left goes back to the tabs when there is nothing to adjust", "mouse", press(Engine.LEFT));
        press(Engine.RIGHT); Check("so does B", "mouse", press(Engine.B));
        press(Engine.A); Check("RB changes the tab from the page too", "apps 0", press(Engine.RB));
        string opened = null; SettingsWindow.Browse = address => opened = address; window.ShowTab(4);
        for (int i = 0; i < 6; i++) press(Engine.DOWN);
        press(Engine.A); Check("View on GitHub opens the project page", "https://github.com/thalissonbarbosas/thumbhop-desk", opened);
        Check("the tests have no package", !Store.Packaged);
        Check("without a package Windows does not lock the startup", !Startup.Locked);
        Store.Packaged = true;
        Updater.Check(false); Check("the Store version never looks for updates", "Idle", Updater.State.ToString());
        StartupTaskState task = StartupTaskState.Disabled; Startup.TaskState = () => task;
        Func<string> startup = () => Startup.On + " " + Startup.Locked;
        Check("the startup task is off", "False False", startup());
        task = StartupTaskState.Enabled; Check("or on", "True False", startup());
        task = StartupTaskState.EnabledByPolicy; Check("or on by policy", "True True", startup());
        task = StartupTaskState.DisabledByPolicy; Check("or off by policy", "False True", startup());
        task = StartupTaskState.DisabledByUser; Check("or off in the settings of Windows", "False True", startup());
        window.ShowTab(4); press(Engine.DOWN); press(Engine.DOWN); press(Engine.A);
        Check("which only Windows can turn on again", "ms-settings:startupapps", opened);
        press(Engine.DOWN); press(Engine.DOWN); press(Engine.A);
        Check("the Store version has no update rows", "https://github.com/thalissonbarbosas/thumbhop-desk", opened);
        File.Delete(Config.File);

        Console.WriteLine(failures == 0 ? "all passed" : failures + " failed");
        return failures == 0 ? 0 : 1;
    }

    static int CheckPackage(string file)
    {
        using (var report = new StreamWriter(file))
        {
            Console.SetOut(report);
            try
            {
                Check("the package is detected", Store.Packaged);
                Check("the startup task starts off", !Startup.On);
                Startup.On = true; Check("it turns on", Startup.On);
                Startup.On = false; Check("and off", !Startup.On);
            }
            catch (Exception e) { failures++; report.WriteLine(e); }
            report.WriteLine(failures == 0 ? "all passed" : failures + " failed");
        }
        return failures;
    }

    static BitmapSource Draw(Visual visual, double width, double height, double scale)
    {
        var bitmap = new RenderTargetBitmap((int)(width * scale), (int)(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }

    static byte[] Png(BitmapSource source)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using (var stream = new MemoryStream()) { encoder.Save(stream); return stream.ToArray(); }
    }

    static byte[] LogoPng(int size)
    {
        var visual = new DrawingVisual();
        using (DrawingContext context = visual.RenderOpen()) context.DrawImage(Ui.Logo, new Rect(0, 0, size, size));
        return Png(Draw(visual, size, size, 1));
    }

    static void WriteAssets(string folder)
    {
        foreach (var logo in new Dictionary<string, int> { { "StoreLogo", 50 }, { "Square44x44Logo", 44 }, { "Square150x150Logo", 150 } })
            foreach (int scale in new[] { 100, 125, 150, 200, 400 })
                File.WriteAllBytes(Path.Combine(folder, logo.Key + ".scale-" + scale + ".png"), LogoPng((int)Math.Round(logo.Value * scale / 100.0, MidpointRounding.AwayFromZero)));
        foreach (int size in new[] { 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256 })
            foreach (string form in new[] { "", "_altform-unplated", "_altform-lightunplated" })
                File.WriteAllBytes(Path.Combine(folder, "Square44x44Logo.targetsize-" + size + form + ".png"), LogoPng(size));
    }

    static void WriteIcon(string file)
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        var images = new List<byte[]>();
        foreach (int size in sizes) images.Add(LogoPng(size));
        using (var writer = new BinaryWriter(File.Create(file)))
        {
            writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                writer.Write((byte)sizes[i]); writer.Write((byte)sizes[i]); writer.Write((short)0);
                writer.Write((short)1); writer.Write((short)32); writer.Write(images[i].Length); writer.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] image in images) writer.Write(image);
        }
    }

    static void Save(Window window, string file, double scale)
    {
        var content = (FrameworkElement)window.Content;
        content.UpdateLayout();
        var visual = new DrawingVisual();
        using (DrawingContext context = visual.RenderOpen()) context.DrawRectangle(new VisualBrush(content), null, new Rect(0, 0, content.ActualWidth, content.ActualHeight));
        File.WriteAllBytes(file, Png(Draw(visual, content.ActualWidth, content.ActualHeight, scale)));
    }

    static void WriteDocs(string folder)
    {
        new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Engine.Config.Language = "en";
        Engine.Config.Nvidia = true;
        Engine.Config.Pads["000000000000"] = "Green Xbox";
        Apps.Suggest(Engine.Config);
        Engine.Config.AppNames[0] = "Playnite";
        Engine.Config.AppNames[1] = "Xbox";
        var menu = new QuickMenu();
        menu.Build();
        menu.Show();
        Save(menu, Path.Combine(folder, "quick-menu.png"), 2);
        menu.Hide();
        var settings = new SettingsWindow(() => 1) { Left = -10000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false, ShowInTaskbar = false };
        settings.Show();
        string[] names = { "controller", "mouse-mode", "apps", "shortcuts", "settings" };
        for (int i = 0; i < 5; i++)
        {
            if (i == 4) Engine.Config.Theme = "Light";
            settings.ShowTab(i);
            if (i == 0) settings.Press(Engine.A);
            Save(settings, Path.Combine(folder, names[i] + ".png"), 1.5);
        }
    }
}
