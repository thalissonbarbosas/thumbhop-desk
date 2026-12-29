using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

class SettingsWindow : Window
{
    class Row
    {
        public FrameworkElement Icon;
        public string Title, Detail = "", Keys = "", Value = "";
        public Action Change, Clear;
        public Action<int> Adjust;
        public Border View;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    static readonly string[] tabs = { "control", "mouse", "apps", "shortcuts", "settings" };

    readonly Func<int> controllers;
    readonly Grid root = new Grid();
    readonly ScaleTransform zoom = new ScaleTransform(1, 1);
    List<Row> rows = new List<Row>();
    ScrollViewer scroller;
    ContentControl footer;
    TextBlock status;
    Ellipse dot;
    int tab, index, chooseSlot = -1, capturing = -1;
    string renaming;
    bool confirmReset, onTabs = true; // onTabs: the D-pad is on the tabs, not on the page
    TextBox nameBox;
    List<AppEntry> apps;

    class Ellipse : Border { public Ellipse() { Width = Height = 8; CornerRadius = new CornerRadius(4); VerticalAlignment = VerticalAlignment.Center; } }

    public SettingsWindow(Func<int> controllers)
    {
        this.controllers = controllers;
        Title = "ThumbHop Desk";
        Icon = Ui.Logo;
        Width = 1040;
        Height = 660;
        MinWidth = 760;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        UseLayoutRounding = true;
        root.LayoutTransform = zoom;
        Content = root;
        SizeChanged += delegate { zoom.ScaleX = zoom.ScaleY = Math.Max(1, Math.Min(ActualHeight / 720, ActualWidth / 1040)); };
        PreviewKeyDown += OnKey;
        Closing += (s, e) => { e.Cancel = true; Leave(); Hide(); };
        IsVisibleChanged += delegate { if (IsVisible) { onTabs = true; Render(); } };
        // Coming here means navigating, even if the cursor was what opened the window.
        Activated += delegate { Engine.SetMouse(false, false); UpdateChanged(); };
    }

    public static Action<string> Browse = address => { try { Process.Start(address); } catch (Win32Exception) { } }; // changed by the tests

    public string Where { get { return tabs[tab] + (onTabs ? "" : " " + index); } } // for the tests

    public void ShowTab(int value) { Leave(); tab = value; index = 0; Render(); }

    void Leave()
    {
        chooseSlot = capturing = -1;
        renaming = null;
        confirmReset = false;
        Engine.Capture = null;
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        int key = 0;
        switch (e.Key)
        {
            case Key.Up: key = Engine.UP; break;
            case Key.Down: key = Engine.DOWN; break;
            case Key.Enter: key = Engine.A; break;
            case Key.Escape: key = Engine.B; break;
        }
        if (renaming == null)
        {
            switch (e.Key)
            {
                case Key.Left: key = Engine.LEFT; break;
                case Key.Right: key = Engine.RIGHT; break;
                case Key.Delete: key = Engine.X; break;
                case Key.PageUp: key = Engine.LB; break;
                case Key.PageDown: key = Engine.RB; break;
                case Key.Tab: key = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? Engine.LB : Engine.RB; break;
            }
        }
        if (key == 0) return;
        e.Handled = true;
        Press(key);
    }

    public void Press(int key)
    {
        Row row = index < rows.Count ? rows[index] : null;
        if (key != Engine.A && confirmReset) { confirmReset = false; Render(); }
        if (onTabs && key != Engine.LB && key != Engine.RB)
        {
            if (key == Engine.UP || key == Engine.DOWN) ShowTab((tab + (key == Engine.UP ? tabs.Length - 1 : 1)) % tabs.Length);
            else if (key == Engine.RIGHT || key == Engine.A) { onTabs = false; Render(); }
            else if (key == Engine.B) Close();
            return;
        }
        if (key == Engine.UP || key == Engine.DOWN) { if (rows.Count > 0) Select((index + (key == Engine.UP ? rows.Count - 1 : 1)) % rows.Count); }
        else if (key == Engine.B)
        {
            if (chooseSlot >= 0 || capturing >= 0 || renaming != null)
            {
                index = chooseSlot >= 0 ? chooseSlot : capturing >= 0 ? capturing : 0;
                Leave();
                Render();
            }
            else { onTabs = true; Render(); }
        }
        else if (row != null && key == Engine.A && row.Change != null) row.Change();
        else if (row != null && key == Engine.X && row.Clear != null) row.Clear();
        else if (row != null && (key == Engine.LEFT || key == Engine.RIGHT) && row.Adjust != null) row.Adjust(key == Engine.LEFT ? -1 : 1);
        else if (key == Engine.LEFT && chooseSlot < 0 && capturing < 0 && renaming == null) { onTabs = true; Render(); }
        else if (key == Engine.LB || key == Engine.RB) ShowTab((tab + (key == Engine.LB ? tabs.Length - 1 : 1)) % tabs.Length);
    }

    void Select(int next)
    {
        int old = index;
        index = next;
        if (old < rows.Count) Paint(rows[old], false);
        Paint(rows[index], true);
        rows[index].View.BringIntoView();
        footer.Content = Footer();
    }

    static void Paint(Row row, bool active)
    {
        Theme t = Theme.Current;
        row.View.Background = Ui.Brush(active ? t.Raised : t.Surface);
        row.View.BorderBrush = Ui.Brush(active ? t.Accent : t.Surface);
    }

    void Changed()
    {
        Engine.Config.Save();
        Render();
    }

    static Row Make(string icon, string title) { return new Row { Icon = Ui.Icon(icon, 22, Theme.Current.Secondary), Title = title }; }

    static string OnOff(bool on) { return Strings.Get(on ? "on" : "off"); }

    List<Row> BuildRows()
    {
        var list = new List<Row>();
        Config config = Engine.Config;
        if (chooseSlot >= 0)
        {
            int slot = chooseSlot;
            Row none = Make("none", Strings.Get("none"));
            none.Change = delegate { SetApp(slot, "", ""); };
            list.Add(none);
            foreach (AppEntry entry in apps)
            {
                AppEntry app = entry;
                ImageSource picture = Apps.Icon(app.Id);
                list.Add(new Row { Icon = picture == null ? Ui.Icon("apps", 22, Theme.Current.Secondary) : (FrameworkElement)Ui.Picture(picture, 28), Title = app.Name, Change = delegate { SetApp(slot, app.Id, app.Name); } });
            }
        }
        else if (renaming != null)
        {
            Row save = Make("control", Strings.Get("save"));
            save.Change = delegate
            {
                string name = nameBox.Text.Replace("\r", "").Replace("\n", "").Trim();
                if (name != "") config.Pads[renaming] = name;
                Leave();
                Changed();
            };
            list.Add(save);
        }
        else if (tab == 0)
        {
            Row main = Make("control", Strings.Get("main_button"));
            main.Detail = Strings.Get("main_detail");
            main.Keys = "View";
            list.Add(main);
            foreach (var entry in config.Pads)
            {
                var pad = entry;
                Row row = Make("control", pad.Value);
                row.Detail = Strings.Get("rename_detail");
                row.Change = delegate { renaming = pad.Key; index = 0; Render(); };
                list.Add(row);
            }
            Row nvidia = Make("activity", Strings.Get("nvidia"));
            nvidia.Detail = Strings.Get("nvidia_detail");
            nvidia.Value = OnOff(config.Nvidia);
            nvidia.Change = delegate { config.Nvidia = !config.Nvidia; Changed(); };
            nvidia.Adjust = delegate { nvidia.Change(); };
            list.Add(nvidia);
        }
        else if (tab == 1)
        {
            Row speed = Make("speed", Strings.Get("cursor_speed"));
            speed.Value = config.Speed + "%";
            speed.Adjust = d => { config.Speed = Math.Max(20, Math.Min(300, config.Speed + d * 10)); Changed(); };
            list.Add(speed);
            Row scroll = Make("speed", Strings.Get("scroll_speed"));
            scroll.Value = config.Scroll + "%";
            scroll.Adjust = d => { config.Scroll = Math.Max(20, Math.Min(300, config.Scroll + d * 10)); Changed(); };
            list.Add(scroll);
            Fixed(list, "mouse", "cmd_move", Strings.Get("left_stick"));
            Fixed(list, "mouse", "cmd_scroll", Strings.Get("right_stick"));
            Fixed(list, "speed", "cmd_precise", "LT|RT");
            Fixed(list, "mouse", "cmd_click", "A");
            Fixed(list, "mouse", "cmd_right", "X");
            Fixed(list, "reset", "cmd_back", "B");
            Fixed(list, "close", "cmd_close", "B").Detail = Strings.Get("cmd_close_detail");
            Fixed(list, "keyboard", "keyboard", "Y");
            Fixed(list, "volume", "cmd_volume", "LT|+|↑|↓");
            Fixed(list, "keyboard", "cmd_arrows", Strings.Get("dpad"));
            Fixed(list, "recents", "recents", "R3");
            Fixed(list, "recents", "cmd_switch", "L3");
            Fixed(list, "apps", "cmd_tabs", "LB|RB");
            Fixed(list, "keyboard", "cmd_enter", "Menu");
            Fixed(list, "keyboard", "cmd_escape", "View");
        }
        else if (tab == 2)
        {
            for (int i = 0; i < 2; i++)
            {
                int slot = i;
                bool empty = config.AppIds[i] == "";
                list.Add(new Row
                {
                    Icon = QuickMenu.IconFor((Command)i, 32, Theme.Current.Secondary),
                    Title = Strings.Get(i == 0 ? "app_one" : "app_two"),
                    Value = empty ? Strings.Get("none") : config.AppNames[i],
                    Change = delegate { if (apps == null) apps = Apps.All(); chooseSlot = slot; index = Math.Max(0, 1 + apps.FindIndex(a => a.Id == config.AppIds[slot])); Render(); },
                    Clear = delegate { SetApp(slot, "", ""); }
                });
            }
        }
        else if (tab == 3)
        {
            foreach (Command value in Enum.GetValues(typeof(Command)))
            {
                Command command = value;
                int button = config.Buttons[(int)command];
                bool waiting = capturing == (int)command;
                list.Add(new Row
                {
                    Icon = QuickMenu.IconFor(command, 26, Theme.Current.Secondary),
                    Title = command == Command.Mouse ? Strings.Get("mouse") : QuickMenu.Label(command),
                    Detail = waiting ? Strings.Get("press_button") : button == Engine.MENU ? Strings.Get("hold_one_second") : "",
                    Keys = waiting ? "..." : button == 0 ? "" : "View|+|" + Engine.NameOf(button),
                    Value = button == 0 && !waiting ? Strings.Get("none") : "",
                    Change = delegate { Listen(command); },
                    Clear = delegate { config.Assign(command, 0); Render(); }
                });
            }
        }
        else
        {
            Row theme = Make("theme", Strings.Get("theme"));
            theme.Value = Strings.Get("theme_" + Theme.Current.Name);
            theme.Adjust = d => { config.Theme = Theme.All[(Theme.Index + d + Theme.All.Length) % Theme.All.Length].Name; Changed(); };
            theme.Change = delegate { theme.Adjust(1); };
            list.Add(theme);
            Row language = Make("language", Strings.Get("language"));
            language.Value = Strings.LanguageNames[Strings.Index];
            language.Adjust = d => { config.Language = Strings.Languages[(Strings.Index + d + 3) % 3]; Changed(); };
            language.Change = delegate { language.Adjust(1); };
            list.Add(language);
            Row startup = Make("power", Strings.Get("startup"));
            startup.Detail = Strings.Get(Startup.Locked ? "startup_locked" : "startup_detail");
            startup.Value = OnOff(Startup.On);
            startup.Change = delegate { if (Startup.Locked) Browse("ms-settings:startupapps"); else Startup.On = !Startup.On; Render(); };
            startup.Adjust = delegate { startup.Change(); };
            list.Add(startup);
            Row pause = Make("control", Strings.Get("pause"));
            pause.Detail = Strings.Get("pause_detail");
            pause.Value = OnOff(config.Pause);
            pause.Change = delegate { config.Pause = !config.Pause; Changed(); };
            pause.Adjust = delegate { pause.Change(); };
            list.Add(pause);
            if (!Store.Packaged)
            {
                list.Add(UpdateRow());
                Row daily = Make("update", Strings.Get("update_daily"));
                daily.Detail = Strings.Get("update_daily_detail");
                daily.Value = OnOff(config.Updates);
                daily.Change = delegate { config.Updates = !config.Updates; Changed(); };
                daily.Adjust = delegate { daily.Change(); };
                list.Add(daily);
            }
            Row page = Make("link", Strings.Get("github"));
            page.Detail = Strings.Get("github_detail");
            page.Change = delegate { Browse(Updater.Page); };
            list.Add(page);
            Row reset = Make("reset", Strings.Get("reset"));
            reset.Detail = Strings.Get(confirmReset ? "reset_again" : "reset_detail");
            reset.Change = delegate { if (confirmReset) config.Reset(); confirmReset = !confirmReset; Changed(); };
            list.Add(reset);
        }
        return list;
    }

    static Row UpdateRow()
    {
        UpdateState state = Updater.State;
        Row row = Make("update", state == UpdateState.Available ? string.Format(Strings.Get("update_to"), Updater.Latest) : Strings.Get("update_check"));
        row.Value = Updater.Installed.ToString();
        row.Detail = Strings.Get(state == UpdateState.Checking ? "update_checking" : state == UpdateState.Current ? "update_current" : state == UpdateState.Available ? "update_restart"
            : state == UpdateState.Installing ? "update_installing" : state == UpdateState.Failed ? Updater.Error : "update_idle");
        row.Change = delegate { if (Updater.State == UpdateState.Available) Updater.Install(); else Updater.Check(false); };
        return row;
    }

    public void UpdateChanged() { if (IsVisible && tabs[tab] == "settings") Render(); }

    static Row Fixed(List<Row> list, string icon, string title, string keys)
    {
        Row row = Make(icon, Strings.Get(title));
        row.Keys = keys;
        list.Add(row);
        return row;
    }

    void SetApp(int slot, string id, string name)
    {
        Engine.Config.AppIds[slot] = id;
        Engine.Config.AppNames[slot] = name;
        Leave();
        index = slot;
        Changed();
    }

    void Listen(Command command)
    {
        capturing = (int)command;
        Engine.Capture = button =>
        {
            capturing = -1;
            if (button != 0) Engine.Config.Assign(command, button);
            Render();
        };
        Render();
    }

    UIElement Footer()
    {
        var hints = new List<string>();
        if (onTabs) return Ui.Hints("↑|↓", Strings.Get("hint_tabs"), "A", Strings.Get("hint_open"), "B", Strings.Get("hint_close"));
        Row row = index < rows.Count ? rows[index] : null;
        bool page = chooseSlot < 0 && renaming == null;
        if (page) hints.AddRange(new[] { "LB|RB", Strings.Get("hint_tabs") });
        if (row != null && row.Change != null) hints.AddRange(new[] { "A", Strings.Get(page ? "hint_change" : renaming != null ? "save" : "hint_open") });
        if (row != null && row.Adjust != null) hints.AddRange(new[] { "←|→", Strings.Get("hint_adjust") });
        if (row != null && row.Clear != null) hints.AddRange(new[] { "X", Strings.Get("hint_clear") });
        hints.AddRange(new[] { "B", Strings.Get("hint_back") });
        return Ui.Hints(hints.ToArray());
    }

    public void UpdateStatus()
    {
        if (status == null || !IsVisible) return;
        bool any = controllers() > 0;
        status.Text = Strings.Get(any ? "connected" : "no_controller");
        dot.Background = Ui.Brush(any ? Theme.Rgb(0x2E9E6B) : Theme.Current.Muted);
    }

    public void Render()
    {
        Theme t = Theme.Current;
        double offset = scroller == null ? 0 : scroller.VerticalOffset;
        root.Children.Clear();
        root.ColumnDefinitions.Clear();
        root.RowDefinitions.Clear();
        root.Background = Ui.Brush(t.Ground);
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(244) });
        root.ColumnDefinitions.Add(new ColumnDefinition());
        root.RowDefinitions.Add(new RowDefinition());
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var rail = new StackPanel { Margin = new Thickness(14, 20, 14, 14) };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 0, 0, 16) };
        brand.Children.Add(Ui.Picture(Ui.Logo, 44));
        var name = Ui.Text("ThumbHop Desk", 18, t.Text, true);
        name.Margin = new Thickness(12, 0, 0, 0);
        brand.Children.Add(name);
        rail.Children.Add(brand);
        rail.Children.Add(new Border { Height = 1, Background = Ui.Faint(0x14), Margin = new Thickness(0, 0, 0, 10) });
        for (int i = 0; i < tabs.Length; i++)
        {
            int target = i;
            bool active = i == tab;
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 0, 0, 0) };
            Color ink = !active ? t.Secondary : onTabs ? t.OnAccent : t.Accent;
            item.Children.Add(Ui.Icon(tabs[i], 20, ink));
            var label = Ui.Text(Strings.Get("tab_" + tabs[i]), 16, ink, active);
            label.Margin = new Thickness(14, 0, 0, 1);
            item.Children.Add(label);
            var button = new Border { Height = 44, CornerRadius = new CornerRadius(12), Background = active ? Ui.Brush(onTabs ? t.Accent : t.Surface) : Brushes.Transparent, Child = item, Cursor = Cursors.Hand };
            button.MouseLeftButtonUp += delegate { onTabs = true; ShowTab(target); };
            rail.Children.Add(button);
        }
        var state = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 14, 0, 0) };
        dot = new Ellipse();
        status = Ui.Text("", 13, t.Secondary);
        status.Margin = new Thickness(12, 0, 0, 1);
        state.Children.Add(dot);
        state.Children.Add(status);
        rail.Children.Add(state);
        root.Children.Add(new Border { Background = Ui.Brush(t.Rail), Child = rail });

        var page = new DockPanel { Margin = new Thickness(20, 22, 0, 0) };
        string heading = chooseSlot >= 0 ? "choose_app" : renaming != null ? "rename_detail" : "tab_" + tabs[tab];
        var title = Ui.Text(Strings.Get(heading), 22, t.Text, true);
        title.Margin = new Thickness(4, 0, 0, 4);
        DockPanel.SetDock(title, Dock.Top);
        page.Children.Add(title);
        string hint = chooseSlot >= 0 ? "apps_hint" : renaming != null ? "" : tabs[tab] == "settings" && Store.Packaged ? "settings_hint_store" : tabs[tab] + "_hint";
        if (hint != "")
        {
            var sub = Ui.Text(Strings.Get(hint), 14, t.Secondary);
            sub.Margin = new Thickness(4, 0, 0, 14);
            DockPanel.SetDock(sub, Dock.Top);
            page.Children.Add(sub);
        }
        if (renaming != null)
        {
            nameBox = new TextBox { Text = Engine.Config.Pads[renaming], MaxLength = 40, FontSize = 18, Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 10, 20, 12), Background = Ui.Brush(t.Surface), Foreground = Ui.Brush(t.Text), CaretBrush = Ui.Brush(t.Text), BorderBrush = Ui.Brush(t.Accent), BorderThickness = new Thickness(1.5) };
            nameBox.Loaded += delegate { nameBox.Focus(); nameBox.SelectAll(); };
            DockPanel.SetDock(nameBox, Dock.Top);
            page.Children.Add(nameBox);
        }

        rows = BuildRows();
        index = Math.Max(0, Math.Min(index, rows.Count - 1));
        var column = new StackPanel { Margin = new Thickness(0, 0, 20, 12) };
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            int position = i;
            row.View = View(row);
            row.View.MouseLeftButtonUp += delegate
            {
                bool again = index == position && !onTabs;
                if (onTabs) { index = position; onTabs = false; Render(); }
                else Select(position);
                if (row.Change != null && (again || row.Adjust == null)) row.Change();
            };
            Paint(row, i == index && !onTabs);
            column.Children.Add(row.View);
        }
        scroller = new ScrollViewer { Content = column, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false };
        page.Children.Add(scroller);
        Grid.SetColumn(page, 1);
        root.Children.Add(page);

        footer = new ContentControl { Content = Footer(), Focusable = false };
        var line = new Border { BorderBrush = Ui.Faint(0x14), BorderThickness = new Thickness(0, 1, 0, 0), Background = Ui.Brush(t.Ground), Child = footer };
        Grid.SetRow(line, 1);
        Grid.SetColumnSpan(line, 2);
        root.Children.Add(line);

        UpdateStatus();
        root.UpdateLayout();
        scroller.ScrollToVerticalOffset(offset);
        if (rows.Count > 0) rows[index].View.BringIntoView();
        int dark = t.Light ? 0 : 1;
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, 4);
    }

    static Border View(Row row)
    {
        Theme t = Theme.Current;
        var line = new DockPanel { Margin = new Thickness(16, 0, 14, 0) };
        line.Children.Add(new Border { Width = 34, Child = row.Icon });
        if (row.Keys != "")
        {
            var keys = Ui.Keys(row.Keys, t.Text);
            DockPanel.SetDock(keys, Dock.Right);
            line.Children.Add(keys);
        }
        if (row.Value != "")
        {
            string arrows = row.Adjust == null ? row.Value : "‹  " + row.Value + "  ›";
            var value = Ui.Text(arrows, 15, t.Secondary);
            DockPanel.SetDock(value, Dock.Right);
            line.Children.Add(value);
        }
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 12, 1) };
        words.Children.Add(Ui.Text(row.Title, 16, t.Text));
        if (row.Detail != "") words.Children.Add(Ui.Text(row.Detail, 13, t.Muted));
        line.Children.Add(words);
        return new Border { Height = row.Detail == "" ? 54 : 64, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Margin = new Thickness(0, 0, 0, 6), Child = line, Cursor = row.Change == null ? null : Cursors.Hand };
    }
}
