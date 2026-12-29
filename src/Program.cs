using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.Foundation;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("ThumbHop Desk")]
[assembly: AssemblyProduct("ThumbHop Desk")]
[assembly: AssemblyDescription("Control Windows with a gamepad")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Thalisson Barbosa")]
[assembly: AssemblyVersion("1.2.2.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")] // lets WPF follow the scale of each screen

static class Store
{
    const int NO_PACKAGE = 15700;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetCurrentPackageFullName(ref int length, StringBuilder name);

    public static bool Packaged = HasPackage();

    static bool HasPackage()
    {
        int length = 0;
        return GetCurrentPackageFullName(ref length, null) != NO_PACKAGE;
    }
}

static class Startup
{
    const string KEY = @"Software\Microsoft\Windows\CurrentVersion\Run", NAME = "ThumbHop Desk", TASK = "ThumbHopDesk";

    public static Func<StartupTaskState> TaskState = () => PackageTask().State;

    static StartupTask PackageTask() { return Wait(StartupTask.GetAsync(TASK)); }

    static T Wait<T>(IAsyncOperation<T> operation)
    {
        while (operation.Status == AsyncStatus.Started) Thread.Sleep(5);
        return operation.GetResults();
    }

    public static bool Locked
    {
        get
        {
            if (!Store.Packaged) return false;
            StartupTaskState state = TaskState();
            return state != StartupTaskState.Enabled && state != StartupTaskState.Disabled;
        }
    }

    public static bool On
    {
        get
        {
            if (Store.Packaged)
            {
                StartupTaskState state = TaskState();
                return state == StartupTaskState.Enabled || state == StartupTaskState.EnabledByPolicy;
            }
            using (var key = Registry.CurrentUser.OpenSubKey(KEY)) return key != null && key.GetValue(NAME) != null;
        }
        set
        {
            if (Store.Packaged)
            {
                StartupTask task = PackageTask();
                if (value) Wait(task.RequestEnableAsync());
                else task.Disable();
                return;
            }
            using (var key = Registry.CurrentUser.CreateSubKey(KEY))
            {
                if (value) key.SetValue(NAME, "\"" + Assembly.GetExecutingAssembly().Location + "\" --background");
                else key.DeleteValue(NAME, false);
            }
        }
    }
}

static class Program
{
    static PadReader reader;
    static QuickMenu menu;
    static SettingsWindow settings;
    static Toast toast;

    // --background starts without the settings window, --exit closes the running copy.
    // --updated waits for the version that was just replaced to close.
    [STAThread]
    static void Main(string[] args)
    {
        bool updated = Array.IndexOf(args, "--updated") >= 0;
        bool background = Array.IndexOf(args, "--background") >= 0, exit = Array.IndexOf(args, "--exit") >= 0, first;
        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ThumbHopDeskShow"))
        using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ThumbHopDeskQuit"))
        using (var mutex = new Mutex(true, @"Local\ThumbHopDesk", out first))
        {
            if (!first && updated)
            {
                try { first = mutex.WaitOne(15000); }
                catch (AbandonedMutexException) { first = true; }
            }
            if (!first || exit)
            {
                if (exit) { if (!first) quit.Set(); }
                else if (!background) show.Set();
                return;
            }
            Run(show, quit, background, updated);
        }
    }

    static void Run(EventWaitHandle show, EventWaitHandle quit, bool background, bool updated)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        bool firstRun = !File.Exists(Config.File);
        Engine.Config = Config.Load();
        if (firstRun)
        {
            try { Apps.Suggest(Engine.Config); } catch (Exception) { }
            Engine.Config.Save();
        }

        menu = new QuickMenu();
        menu.Prepare();
        toast = new Toast();
        reader = new PadReader();
        settings = new SettingsWindow(() => reader.Count);

        Engine.PadName = reader.NameOf;
        Engine.UiActive = () => menu.IsVisible || (settings.IsActive && !Engine.MouseOn);
        Engine.UiKey = key => { if (menu.IsVisible) menu.Press(key); else settings.Press(key); };
        Engine.OpenMenu = () => { if (!menu.IsVisible) menu.Open(); };
        Engine.Defer = Defer;
        Engine.Notify = toast.Say;
        Engine.OpenSettings = OpenSettings;
        Engine.OpenApp = slot => { if (!Apps.Open(Engine.Config.AppIds[slot])) toast.Say(Strings.Get("not_installed"), false); };
        Engine.Start();
        Updater.CleanUp();
        Updater.OnWindow = action => app.Dispatcher.BeginInvoke(action);
        Updater.Changed = settings.UpdateChanged;
        Updater.Restart = () => { Updater.StartNew(!settings.IsVisible); app.Shutdown(); };

        using (var tray = new Forms.NotifyIcon())
        {
            tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            tray.Text = "ThumbHop Desk";
            tray.ContextMenuStrip = new Forms.ContextMenuStrip();
            tray.ContextMenuStrip.Opening += (s, e) =>
            {
                e.Cancel = false;
                var items = tray.ContextMenuStrip.Items;
                items.Clear();
                items.Add(Strings.Get("settings"), null, delegate { OpenSettings(); });
                items.Add(Strings.Get("quit"), null, delegate { app.Shutdown(); });
            };
            tray.MouseClick += (s, e) => { if (e.Button == Forms.MouseButtons.Left) OpenSettings(); };
            tray.Visible = true;

            int ticks = 0;
            var timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += delegate
            {
                Engine.Tick();
                menu.Check();
                if (++ticks % 10 == 0) settings.UpdateStatus();
                if (ticks % 1200 == 600) { Updater.CleanUp(); Updater.Daily(); }
                if (ticks % 20 == 0 && Updater.Announce && !Engine.IsGame(Output.GetForegroundWindow()))
                {
                    Updater.Announce = false;
                    toast.Say(string.Format(Strings.Get("update_found"), Updater.Latest), true);
                }
                if (show.WaitOne(0)) OpenSettings();
                if (quit.WaitOne(0)) app.Shutdown();
            };
            timer.Start();
            if (updated) toast.Say(string.Format(Strings.Get("update_done"), Updater.Installed), true);
            if (!background) app.Dispatcher.BeginInvoke((Action)OpenSettings);
            app.Run();
            Engine.SetMouse(false, false);
            Output.ShowCursor(true);
            GamePause.End();
            tray.Visible = false;
        }
    }

    // Windows needs a moment to give the focus back before it accepts a shortcut.
    static void Defer(Action action)
    {
        if (!menu.IsVisible) { action(); return; }
        menu.Close(true);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        timer.Tick += delegate { if (GamePause.Active) return; timer.Stop(); action(); };
        timer.Start();
    }

    static void OpenSettings()
    {
        Engine.SetMouse(false, false);
        settings.Show();
        if (settings.WindowState == WindowState.Minimized) settings.WindowState = WindowState.Normal;
        Output.BringToFront(new System.Windows.Interop.WindowInteropHelper(settings).Handle);
        settings.Activate();
    }
}
