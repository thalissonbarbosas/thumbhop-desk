using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class AppEntry { public string Id, Name; }

// The programs in the Start menu, through the shell's AppsFolder.
static class Apps
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(System.Drawing.Size size, int flags, out IntPtr bitmap); }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IShellItemImageFactory item);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);

    static readonly Dictionary<string, ImageSource> icons = new Dictionary<string, ImageSource>();

    public static List<AppEntry> All()
    {
        var list = new List<AppEntry>();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        foreach (dynamic item in shell.NameSpace("shell:AppsFolder").Items())
        {
            string id = item.Path, name = item.Name;
            if (!id.StartsWith("http", StringComparison.OrdinalIgnoreCase)) list.Add(new AppEntry { Id = id, Name = name });
        }
        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return list;
    }

    // On the first run, the quick menu starts with the game launchers that are installed.
    public static void Suggest(Config config)
    {
        var all = All();
        int slot = 0;
        foreach (string known in new[] { "Playnite.FullscreenApp.exe", "Microsoft.GamingApp_8wekyb3d8bbwe!", "steam.exe", "Microsoft.Windows.Explorer" })
        {
            AppEntry app = all.Find(a => a.Id.IndexOf(known, StringComparison.OrdinalIgnoreCase) >= 0);
            if (app == null || slot == 2) continue;
            config.AppIds[slot] = app.Id;
            config.AppNames[slot++] = app.Name;
        }
    }

    public static ImageSource Icon(string id)
    {
        ImageSource source;
        if (id == "" || icons.TryGetValue(id, out source)) return id == "" ? null : icons[id];
        source = null;
        IntPtr bitmap = IntPtr.Zero;
        try
        {
            IShellItemImageFactory item;
            SHCreateItemFromParsingName("shell:AppsFolder\\" + id, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out item);
            if (item.GetImage(new System.Drawing.Size(96, 96), 4, out bitmap) == 0) // 4: the icon only, no thumbnail
            {
                source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
            }
        }
        catch (Exception) { }
        finally { if (bitmap != IntPtr.Zero) DeleteObject(bitmap); }
        icons[id] = source;
        return source;
    }

    // Brings the app back if it already has a window, or starts it.
    public static bool Open(string id)
    {
        if (id == "") return false;
        try
        {
            if (File.Exists(id))
            {
                foreach (Process process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(id)))
                {
                    if (process.MainWindowHandle == IntPtr.Zero) continue;
                    Output.BringToFront(process.MainWindowHandle);
                    return true;
                }
                Process.Start(new ProcessStartInfo(id) { WorkingDirectory = Path.GetDirectoryName(id) });
            }
            else Process.Start("explorer.exe", "\"shell:AppsFolder\\" + id + "\"");
            return true;
        }
        catch (Exception) { return false; }
    }
}