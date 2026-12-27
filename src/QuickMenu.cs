using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

// Borderless windows that appear over whatever is on the screen.
class Overlay : Window
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    protected Overlay()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        UseLayoutRounding = true;
        Left = Top = -10000;
    }

    protected IntPtr Handle { get { return new WindowInteropHelper(this).EnsureHandle(); } }

    // Grows with the screen, to be readable from a couch.
    protected static double ScaleFor(System.Drawing.Rectangle screen, double dpi) { return Math.Max(1, Math.Min(3, screen.Height / dpi / 900)); }

    protected double Dpi { get { return HwndSource.FromHwnd(Handle).CompositionTarget.TransformToDevice.M11; } }

    protected void Place(System.Drawing.Rectangle screen, double vertical)
    {
        UpdateLayout();
        int width = (int)(ActualWidth * Dpi), height = (int)(ActualHeight * Dpi);
        SetWindowPos(Handle, new IntPtr(-1), screen.Left + (screen.Width - width) / 2, screen.Top + (int)((screen.Height - height) * vertical), 0, 0, 0x0001 | 0x0010);
    }
}

class QuickMenu : Overlay
{
    static readonly string[] labels = { "", "", "recents", "notifications", "quick_settings", "keyboard", "mouse", "settings" };
    static readonly string[] iconNames = { "apps", "apps", "recents", "notifications", "quick_settings", "keyboard", "mouse", "settings" };

    readonly List<Border> tiles = new List<Border>();
    int index;
    IntPtr before;
    bool focused;

    public static string Label(Command command)
    {
        int i = (int)command;
        if (i > 1) return Strings.Get(command == Command.Mouse && Engine.MouseOn ? "mouse_off" : labels[i]);
        return Engine.Config.AppNames[i] == "" ? Strings.Get(i == 0 ? "app_one" : "app_two") : Engine.Config.AppNames[i];
    }

    public static FrameworkElement IconFor(Command command, double size, Color color)
    {
        ImageSource picture = (int)command < 2 ? Apps.Icon(Engine.Config.AppIds[(int)command]) : null;
        return picture != null ? (FrameworkElement)Ui.Picture(picture, size) : Ui.Icon(iconNames[(int)command], Math.Min(size, 24), color);
    }

    public QuickMenu()
    {
        Title = "ThumbHop Desk";
        Deactivated += delegate { if (IsVisible) Hide(); };
        PreviewKeyDown += (s, e) =>
        {
            int key = e.Key == Key.Up ? Engine.UP : e.Key == Key.Down ? Engine.DOWN : e.Key == Key.Left ? Engine.LEFT : e.Key == Key.Right ? Engine.RIGHT : e.Key == Key.Enter ? Engine.A : e.Key == Key.Escape ? Engine.B : 0;
            if (key != 0) { Press(key); e.Handled = true; }
        };
    }

    public void Build()
    {
        Theme t = Theme.Current;
        tiles.Clear();
        index = 0;
        var panel = new StackPanel { Width = 600 };
        var header = new DockPanel { Margin = new Thickness(16, 12, 16, 0) };
        header.Children.Add(Ui.Picture(Ui.Logo, 24));
        string battery = "";
        var power = System.Windows.Forms.SystemInformation.PowerStatus;
        if ((power.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) == 0) battery = "   " + (int)(power.BatteryLifePercent * 100) + "%";
        var clock = Ui.Text(DateTime.Now.ToShortTimeString() + battery, 13, t.Secondary);
        DockPanel.SetDock(clock, Dock.Right);
        header.Children.Add(clock);
        var direct = Ui.Text(Strings.Get("hint_direct"), 13, t.Secondary);
        direct.Margin = new Thickness(8, 0, 0, 0);
        header.Children.Add(direct);
        panel.Children.Add(header);

        var grid = new Grid { Margin = new Thickness(12, 4, 12, 12) };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (int i = 0; i < 8; i++)
        {
            if (i % 2 == 0) grid.RowDefinitions.Add(new RowDefinition());
            int position = i;
            var tile = new Border { Height = i < 2 ? 64 : 46, Margin = new Thickness(4, 8, 4, 0), CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 0, 12, 0) };
            tile.MouseEnter += delegate { Select(position); };
            tile.MouseLeftButtonUp += delegate { Select(position); Press(Engine.A); };
            Grid.SetRow(tile, i / 2);
            Grid.SetColumn(tile, i % 2);
            tiles.Add(tile);
            grid.Children.Add(tile);
            Paint(i);
        }
        panel.Children.Add(grid);
        panel.Children.Add(new Border { Height = 1, Background = Ui.Faint(0x14) });
        panel.Children.Add(Ui.Hints("A", Strings.Get("hint_open"), "B", Strings.Get("hint_close")));
        Content = new Border { Background = Ui.Brush(t.Ground), BorderBrush = Ui.Faint(0x28), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Child = panel };
    }

    void Paint(int i)
    {
        Theme t = Theme.Current;
        bool active = i == index;
        var command = (Command)i;
        Color color = active ? t.OnAccent : t.Text;
        var row = new DockPanel();
        row.Children.Add(IconFor(command, i < 2 ? 38 : 20, active ? t.OnAccent : t.Secondary));
        string key = Engine.NameOf(Engine.Config.Buttons[i]);
        if (key != "")
        {
            Border glyph = Ui.Key(key, color);
            DockPanel.SetDock(glyph, Dock.Right);
            row.Children.Add(glyph);
        }
        var text = Ui.Text(Label(command), i < 2 ? 18 : 16, color, i < 2);
        text.Margin = new Thickness(12, 0, 8, 0);
        row.Children.Add(text);
        tiles[i].Child = row;
        tiles[i].Background = Ui.Brush(active ? t.Accent : t.Surface);
    }

    void Select(int next)
    {
        int old = index;
        index = next;
        Paint(old);
        Paint(index);
    }

    public void Open()
    {
        before = Output.GetForegroundWindow();
        var screen = System.Windows.Forms.Screen.FromHandle(before).Bounds;
        Build();
        double scale = ScaleFor(screen, Dpi);
        ((FrameworkElement)Content).LayoutTransform = new ScaleTransform(scale, scale);
        // Having the focus also keeps the game or launcher behind from reading the controller,
        // but a game in exclusive full screen would minimize itself.
        focused = !(Engine.IsGame(before) && Output.IsExclusive(before));
        Output.SetNoActivate(Handle, !focused);
        ShowActivated = focused;
        if (!focused && Engine.Config.Pause) GamePause.Start(before);
        Show();
        Place(screen, 0.5);
        if (!focused) return;
        Output.BringToFront(Handle);
        Activate();
    }

    // Without the focus, the menu has to notice by itself that another window came to the front.
    // The game only goes on after every button is up, or it would see the one that closed the menu.
    public void Check()
    {
        if (IsVisible && !focused && Output.GetForegroundWindow() != before) Hide();
        if (GamePause.Active && !IsVisible && Engine.Released) GamePause.End();
    }

    // The first time a window is drawn takes over a second, so do it off the screen when the program starts.
    public void Prepare()
    {
        Build();
        ShowActivated = false;
        Show();
        UpdateLayout();
        Dispatcher.Invoke((Action)delegate { }, System.Windows.Threading.DispatcherPriority.Loaded);
        Hide();
        ShowActivated = true;
    }

    public void Close(bool restore)
    {
        if (!IsVisible) return;
        Hide();
        if (restore && focused) Output.BringToFront(before);
    }

    public void Press(int key)
    {
        if (key == Engine.UP) Select((index + 6) % 8);
        else if (key == Engine.DOWN) Select((index + 2) % 8);
        else if (key == Engine.LEFT || key == Engine.RIGHT) Select(index ^ 1);
        else if (key == Engine.B) Close(true);
        else if (key == Engine.A) Engine.RunFromMenu((Command)index);
    }
}

// A short message near the bottom of the screen. It never takes the focus or a click.
class Toast : Overlay
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);

    readonly System.Windows.Threading.DispatcherTimer timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };

    public Toast()
    {
        ShowActivated = false;
        IsHitTestVisible = false;
        timer.Tick += delegate { timer.Stop(); Hide(); };
        SourceInitialized += delegate { SetWindowLong(Handle, -20, GetWindowLong(Handle, -20) | 0x08000000 | 0x80 | 0x20); };
    }

    public void Build(string message, bool on)
    {
        Theme t = Theme.Current;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Ui.Picture(Ui.Logo, 24));
        var text = Ui.Text(message, 16, on ? t.Accent : t.Text, true);
        text.Margin = new Thickness(12, 0, 0, 0);
        row.Children.Add(text);
        Content = new Border { Background = Ui.Brush(t.Ground), BorderBrush = Ui.Faint(0x28), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 12, 22, 12), Child = row };
    }

    public void Say(string message, bool on)
    {
        var screen = System.Windows.Forms.Screen.FromHandle(Output.GetForegroundWindow()).Bounds;
        Build(message, on);
        double scale = ScaleFor(screen, Dpi);
        ((FrameworkElement)Content).LayoutTransform = new ScaleTransform(scale, scale);
        timer.Stop();
        Show();
        Place(screen, 0.88);
        timer.Start();
    }
}