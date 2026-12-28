using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

class Theme
{
    public string Name;
    public bool Light;
    public Color Ground, Rail, Surface, Raised, Text, Secondary, Muted, Accent, OnAccent;

    static Theme Make(string name, bool light, params uint[] c)
    {
        return new Theme { Name = name, Light = light, Ground = Rgb(c[0]), Rail = Rgb(c[1]), Surface = Rgb(c[2]), Raised = Rgb(c[3]), Text = Rgb(c[4]), Secondary = Rgb(c[5]), Muted = Rgb(c[6]), Accent = Rgb(c[7]), OnAccent = Rgb(c[8]) };
    }

    public static Color Rgb(uint c) { return Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c); }

    // The same five themes as ThumbHop for Android, but all except Sand use the indigo of this logo.
    public static readonly Theme[] All = {
        Make("Night", false, 0x101319, 0x0B0D12, 0x1A1E27, 0x262B37, 0xF1F2F5, 0xB3B9C6, 0x8F96A6, 0x7F95EC, 0x10131F),
        Make("OneDark", false, 0x282C34, 0x21252B, 0x31363F, 0x3E4451, 0xE6E9EF, 0xBCC3CF, 0xAAB1BF, 0x8FA3F0, 0x16202B),
        Make("Nord", false, 0x2E3440, 0x272C36, 0x3B4252, 0x465063, 0xECEFF4, 0xD0D7E3, 0xBAC3D3, 0xA5B5F4, 0x1F2630),
        Make("Light", true, 0xF5F6F8, 0xE9EBEF, 0xFFFFFF, 0xE1E5EC, 0x1B1F27, 0x4A5160, 0x5E6675, 0x4657AF, 0xFFFFFF),
        Make("Sand", true, 0xFAF4E8, 0xF0E7D6, 0xFFFCF5, 0xEBDFC8, 0x3A3128, 0x5C5142, 0x6B5F4E, 0x0F766E, 0xFFFFFF) };

    public static int Index { get { return Math.Max(0, Array.FindIndex(All, t => t.Name == Engine.Config.Theme)); } }
    public static Theme Current { get { return All[Index]; } }
}

static class Ui
{
    // Lucide icons, https://lucide.dev, except the logo.
    static readonly Dictionary<string, string> icons = new Dictionary<string, string>
    {
        { "keyboard", "M10 8h.01 M12 12h.01 M14 8h.01 M16 12h.01 M18 8h.01 M6 8h.01 M7 16h10 M8 12h.01 M4,4h16a2,2 0 0,1 2,2v12a2,2 0 0,1 -2,2h-16a2,2 0 0,1 -2,-2v-12a2,2 0 0,1 2,-2z" },
        { "language", "M5 8l6 6 M4 14l6-6 2-3 M2 5h12 M7 2h1 M22 22l-5-10-5 10 M14 18h6" },
        { "notifications", "M10.268 21a2 2 0 0 0 3.464 0 M3.262 15.326A1 1 0 0 0 4 17h16a1 1 0 0 0 .74-1.673C19.41 13.956 18 12.499 18 8A6 6 0 0 0 6 8c0 4.499-1.411 5.956-2.738 7.326" },
        { "update", "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4 M7 10l5 5 5-5 M12 15V3" },
        { "power", "M12 2v10 M18.4 6.6a9 9 0 1 1-12.77 .04" },
        { "quick_settings", "M21,4L14,4 M10,4L3,4 M21,12L12,12 M8,12L3,12 M21,20L16,20 M12,20L3,20 M14,2L14,6 M8,10L8,14 M16,18L16,22" },
        { "recents", "M12.83 2.18a2 2 0 0 0-1.66 0L2.6 6.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0l8.58-3.9a1 1 0 0 0 0-1.83z M2 12a1 1 0 0 0 .58 .91l8.6 3.91a2 2 0 0 0 1.65 0l8.58-3.9A1 1 0 0 0 22 12 M2 17a1 1 0 0 0 .58 .91l8.6 3.91a2 2 0 0 0 1.65 0l8.58-3.9A1 1 0 0 0 22 17" },
        { "link", "M15 3h6v6 M10 14 21 3 M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6" },
        { "reset", "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8 M3 3v5h5" },
        { "speed", "M12 14l4-4 M3.34 19a10 10 0 1 1 17.32 0" },
        { "apps", "M4,3h5a1,1 0 0,1 1,1v5a1,1 0 0,1 -1,1h-5a1,1 0 0,1 -1,-1v-5a1,1 0 0,1 1,-1z M15,3h5a1,1 0 0,1 1,1v5a1,1 0 0,1 -1,1h-5a1,1 0 0,1 -1,-1v-5a1,1 0 0,1 1,-1z M15,14h5a1,1 0 0,1 1,1v5a1,1 0 0,1 -1,1h-5a1,1 0 0,1 -1,-1v-5a1,1 0 0,1 1,-1z M4,14h5a1,1 0 0,1 1,1v5a1,1 0 0,1 -1,1h-5a1,1 0 0,1 -1,-1v-5a1,1 0 0,1 1,-1z" },
        { "control", "M6,11L10,11 M8,9L8,13 M15,12L15.01,12 M18,10L18.01,10 M17.32 5H6.68a4 4 0 0 0-3.978 3.59c-.006 .052-.01 .101-.017 .152C2.604 9.416 2 14.456 2 16a3 3 0 0 0 3 3c1 0 1.5-.5 2-1l1.414-1.414A2 2 0 0 1 9.828 16h4.344a2 2 0 0 1 1.414 .586L17 18c.5 .5 1 1 2 1a3 3 0 0 0 3-3c0-1.545-.604-6.584-.685-7.258-.007-.05-.011-.1-.017-.151A4 4 0 0 0 17.32 5z" },
        { "mouse", "M4.037 4.688a.495 .495 0 0 1 .651-.651l16 6.5a.5 .5 0 0 1-.063 .947l-6.124 1.58a2 2 0 0 0-1.438 1.435l-1.579 6.126a.5 .5 0 0 1-.947 .063z" },
        { "settings", "M9.671 4.136a2.34 2.34 0 0 1 4.659 0 2.34 2.34 0 0 0 3.319 1.915 2.34 2.34 0 0 1 2.33 4.033 2.34 2.34 0 0 0 0 3.831 2.34 2.34 0 0 1-2.33 4.033 2.34 2.34 0 0 0-3.319 1.915 2.34 2.34 0 0 1-4.659 0 2.34 2.34 0 0 0-3.32-1.915 2.34 2.34 0 0 1-2.33-4.033 2.34 2.34 0 0 0 0-3.831A2.34 2.34 0 0 1 6.35 6.051a2.34 2.34 0 0 0 3.319-1.915 M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0" },
        { "shortcuts", "M4 14a1 1 0 0 1-.78-1.63l9.9-10.2a.5 .5 0 0 1 .86 .46l-1.92 6.02A1 1 0 0 0 13 10h7a1 1 0 0 1 .78 1.63l-9.9 10.2a.5 .5 0 0 1-.86-.46l1.92-6.02A1 1 0 0 0 11 14z" },
        { "theme", "M12 22a1 1 0 0 1 0-20 10 9 0 0 1 10 9 5 5 0 0 1-5 5h-2.25a1.75 1.75 0 0 0-1.4 2.8l.3 .4a1.75 1.75 0 0 1-1.4 2.8z M13.5 6.5h.01 M17.5 10.5h.01 M6.5 12.5h.01 M8.5 7.5h.01" },
        { "close", "M18 6L6 18 M6 6l12 12" },
        { "volume", "M11 4.702a.705 .705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997 .413l3.383 3.384A.705 .705 0 0 0 11 19.298z M16 9a5 5 0 0 1 0 6 M19.364 18.364a9 9 0 0 0 0-12.728" },
        { "activity", "M22 12h-2.48a2 2 0 0 0-1.93 1.46l-2.35 8.36a.25 .25 0 0 1-.48 0L9.24 2.18a.25 .25 0 0 0-.48 0l-2.35 8.36A2 2 0 0 1 4.49 12H2" },
        { "none", "M2 12a10 10 0 1 0 20 0a10 10 0 1 0-20 0 M4.9 4.9l14.2 14.2" },
    };

    public static SolidColorBrush Brush(Color color) { return new SolidColorBrush(color); }
    public static SolidColorBrush Faint(byte alpha) { Color c = Theme.Current.Text; return Brush(Color.FromArgb(alpha, c.R, c.G, c.B)); }

    public static TextBlock Text(string value, double size, Color color, bool strong = false)
    {
        return new TextBlock { Text = value, FontSize = size, Foreground = Brush(color), FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    }

    public static FrameworkElement Icon(string name, double size, Color color)
    {
        var path = new Path { Data = Geometry.Parse(icons[name]), Stroke = Brush(color), StrokeThickness = 1.75, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(path);
        return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
    }

    public static Image Picture(ImageSource source, double size)
    {
        var image = new Image { Source = source, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        return image;
    }

    public static Border Key(string glyph, Color color)
    {
        bool round = glyph.Length == 1 || glyph == "L3" || glyph == "R3";
        var text = Text(glyph, 12, color, true);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border { MinWidth = round ? 28 : 36, Height = 28, CornerRadius = new CornerRadius(round ? 14 : 8), BorderThickness = new Thickness(1), Padding = new Thickness(round ? 0 : 8, 0, round ? 0 : 8, 1), BorderBrush = color == Theme.Current.Text ? Faint(0x52) : Brush(color), Child = text, VerticalAlignment = VerticalAlignment.Center };
    }

    // "LT + ↑ ↓" becomes three keys with a plain plus sign.
    public static StackPanel Keys(string glyphs, Color color)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (string glyph in glyphs.Split('|'))
        {
            FrameworkElement part = glyph == "+" ? (FrameworkElement)Text("+", 13, color) : Key(glyph, color);
            part.Margin = new Thickness(panel.Children.Count == 0 ? 0 : 5, 0, 0, 0);
            panel.Children.Add(part);
        }
        return panel;
    }

    public static StackPanel Hints(params string[] pairs)
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 9, 16, 9) };
        for (int i = 0; i < pairs.Length; i += 2)
        {
            var keys = Keys(pairs[i], Theme.Current.Text);
            if (i > 0) keys.Margin = new Thickness(20, 0, 0, 0);
            bar.Children.Add(keys);
            var text = Text(pairs[i + 1], 13, Theme.Current.Secondary);
            text.Margin = new Thickness(8, 0, 0, 0);
            bar.Children.Add(text);
        }
        return bar;
    }

    static DrawingImage logo;

    // The thumbstick of the ThumbHop logo, in indigo. Same drawing as docs/icon.svg.
    public static DrawingImage Logo
    {
        get
        {
            if (logo != null) return logo;
            var group = new DrawingGroup();
            var glyph = new DrawingGroup { Transform = new MatrixTransform(0.99, 0, 0, 0.99, 0.5, 0) };
            Action<uint, string> add = (fill, data) => group.Children.Add(new GeometryDrawing(Brush(Theme.Rgb(fill)), null, Geometry.Parse(data)));
            Action<uint, string> addGlyph = (fill, data) => glyph.Children.Add(new GeometryDrawing(Brush(Theme.Rgb(fill)), null, Geometry.Parse(data)));
            add(0xBFD0DA, "M26,0h52a26,26 0 0 1 26,26v52a26,26 0 0 1 -26,26h-52a26,26 0 0 1 -26,-26v-52a26,26 0 0 1 26,-26z");
            add(0xFFFFFF, "M26,1.5h52a24.5,24.5 0 0 1 24.5,24.5v52a24.5,24.5 0 0 1 -24.5,24.5h-52a24.5,24.5 0 0 1 -24.5,-24.5v-52a24.5,24.5 0 0 1 24.5,-24.5z");
            addGlyph(0x7F95EC, "M30,21h44a9,9 0 0 1 0,18h-44a9,9 0 0 1 0,-18z");
            addGlyph(0x4657AF, "M43,43h18v14a5,5 0 0 1 -5,5h-8a5,5 0 0 1 -5,-5z");
            addGlyph(0x4657AF, "M27,84a25,16 0 0 1 50,0z");
            group.Children.Add(glyph);
            group.Freeze();
            logo = new DrawingImage(group);
            logo.Freeze();
            return logo;
        }
    }
}