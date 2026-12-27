using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

class Config
{
    public static string File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThumbHop Desk", "config.ini");

    public string Language = "", Theme = "Night";
    public int Speed = 100, Scroll = 100;
    public bool Nvidia, Pause, Updates;
    public readonly string[] AppIds = { "", "" }, AppNames = { "", "" };
    public readonly int[] Buttons = new int[8]; // by Command, 0 for none
    public readonly SortedDictionary<string, string> Pads = new SortedDictionary<string, string>(); // Bluetooth address to name

    public Config() { Reset(); }

    // Keeps the controller names and the apps.
    public void Reset()
    {
        Language = "";
        Theme = "Night";
        Speed = Scroll = 100;
        Pause = Updates = true;
        Nvidia = System.IO.File.Exists(Path.Combine(Environment.SystemDirectory, "nvapi64.dll"));
        var defaults = new[] { Engine.RB, Engine.LB, Engine.A, Engine.Y, Engine.B, Engine.X, Engine.MENU, Engine.L3 };
        defaults.CopyTo(Buttons, 0);
    }

    public Command? CommandFor(int button)
    {
        int index = Array.IndexOf(Buttons, button);
        return index < 0 ? (Command?)null : (Command)index;
    }

    // Each button does one thing, so the shortcut that had it loses it.
    public void Assign(Command command, int button)
    {
        int other = button == 0 ? -1 : Array.IndexOf(Buttons, button);
        if (other >= 0) Buttons[other] = 0;
        Buttons[(int)command] = button;
        Save();
    }

    public static Config Load()
    {
        var config = new Config();
        if (!System.IO.File.Exists(File)) return config;
        foreach (string line in System.IO.File.ReadAllLines(File))
        {
            int split = line.IndexOf('=');
            if (split < 0) continue;
            string key = line.Substring(0, split).Trim(), value = line.Substring(split + 1).Trim();
            int number;
            int.TryParse(value, out number);
            if (key == "language") config.Language = value;
            else if (key == "theme") config.Theme = value;
            else if (key == "speed") config.Speed = Clamp(number);
            else if (key == "scroll") config.Scroll = Clamp(number);
            else if (key == "nvidia") config.Nvidia = number == 1;
            else if (key == "pause") config.Pause = number == 1;
            else if (key == "updates") config.Updates = number == 1;
            else if (key == "app1.id") config.AppIds[0] = value;
            else if (key == "app1.name") config.AppNames[0] = value;
            else if (key == "app2.id") config.AppIds[1] = value;
            else if (key == "app2.name") config.AppNames[1] = value;
            else if (key.StartsWith("pad.")) config.Pads[key.Substring(4)] = value;
            else if (key.StartsWith("button."))
            {
                Command command;
                int name = Array.IndexOf(Engine.Names, value);
                if (Enum.TryParse(key.Substring(7), out command) && Enum.IsDefined(typeof(Command), command)) config.Buttons[(int)command] = name < 0 ? 0 : 1 << name;
            }
        }
        return config;
    }

    static int Clamp(int value) { return Math.Max(20, Math.Min(300, value)); }

    public void Save()
    {
        var text = new StringBuilder();
        text.AppendLine("language=" + Language);
        text.AppendLine("theme=" + Theme);
        text.AppendLine("speed=" + Speed);
        text.AppendLine("scroll=" + Scroll);
        text.AppendLine("nvidia=" + (Nvidia ? 1 : 0));
        text.AppendLine("pause=" + (Pause ? 1 : 0));
        text.AppendLine("updates=" + (Updates ? 1 : 0));
        for (int i = 0; i < 2; i++)
        {
            text.AppendLine("app" + (i + 1) + ".id=" + AppIds[i]);
            text.AppendLine("app" + (i + 1) + ".name=" + AppNames[i]);
        }
        foreach (Command command in Enum.GetValues(typeof(Command))) text.AppendLine("button." + command + "=" + Engine.NameOf(Buttons[(int)command]));
        foreach (var pad in Pads) text.AppendLine("pad." + pad.Key + "=" + pad.Value);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File));
            System.IO.File.WriteAllText(File, text.ToString(), Encoding.UTF8);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
