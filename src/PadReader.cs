using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Reads Xbox controllers through Raw Input. XInput reports a centered controller while another program is in front.
sealed class PadReader : NativeWindow
{
    [StructLayout(LayoutKind.Sequential)] struct Device { public ushort Page, Usage; public uint Flags; public IntPtr Window; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Device[] devices, uint count, uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr input, uint command, byte[] data, ref uint size, uint header);
    [DllImport("user32.dll")] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, IntPtr data, ref uint size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, StringBuilder data, ref uint size);
    [DllImport("hid.dll")] static extern int HidP_GetUsages(int type, ushort page, ushort link, [Out] ushort[] usages, ref uint count, IntPtr preparsed, byte[] report, uint size);
    [DllImport("hid.dll")] static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, IntPtr preparsed, byte[] report, uint size);

    const int WM_INPUT = 0xFF, WM_INPUT_DEVICE_CHANGE = 0xFE, HIDP_OK = 0x110000;
    const uint INPUTSINK = 0x100, DEVNOTIFY = 0x2000, HEADER = 24;

    readonly Dictionary<IntPtr, IntPtr> preparsed = new Dictionary<IntPtr, IntPtr>();
    readonly Dictionary<IntPtr, string> addresses = new Dictionary<IntPtr, string>();

    public PadReader()
    {
        CreateHandle(new CreateParams());
        var device = new Device { Page = 1, Usage = 5, Flags = INPUTSINK | DEVNOTIFY, Window = Handle };
        RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf(typeof(Device)));
    }

    public int Count { get { return addresses.Count; } }

    public string NameOf(IntPtr device)
    {
        string address, name;
        if (!addresses.TryGetValue(device, out address)) return "";
        return Engine.Config.Pads.TryGetValue(address, out name) ? name : Strings.Get("controller");
    }

    IntPtr Preparsed(IntPtr device)
    {
        IntPtr data;
        if (preparsed.TryGetValue(device, out data)) return data;
        uint size = 1024;
        var path = new StringBuilder(1024);
        GetRawInputDeviceInfo(device, 0x20000007, path, ref size);
        if (path.ToString().IndexOf("IG_", StringComparison.OrdinalIgnoreCase) >= 0) // Windows' mark for Xbox controllers
        {
            size = 0;
            GetRawInputDeviceInfo(device, 0x20000005, IntPtr.Zero, ref size);
            data = Marshal.AllocHGlobal((int)size);
            GetRawInputDeviceInfo(device, 0x20000005, data, ref size);
            // Only Bluetooth controllers have an address of their own, so only they can have a name.
            Match match = Regex.Match(path.ToString(), "&([0-9A-F]{12})&IG_", RegexOptions.IgnoreCase);
            string address = match.Success ? match.Groups[1].Value.ToUpperInvariant() : "";
            addresses[device] = address;
            if (address != "" && !Engine.Config.Pads.ContainsKey(address))
            {
                Engine.Config.Pads[address] = Strings.Get("controller");
                Engine.Config.Save();
            }
        }
        preparsed[device] = data;
        return data;
    }

    static double Axis(ushort usage, IntPtr data, byte[] report)
    {
        uint value;
        if (HidP_GetUsageValue(0, 1, 0, usage, out value, data, report, (uint)report.Length) != HIDP_OK) return 0;
        return ((int)(value & 0xFFFF) - 32768) / 32768.0;
    }

    void Report(IntPtr device, byte[] report)
    {
        IntPtr data = Preparsed(device);
        if (data == IntPtr.Zero) return;
        var usages = new ushort[64];
        uint count = 64, hat, size = (uint)report.Length;
        if (HidP_GetUsages(0, 9, 0, usages, ref count, data, report, size) != HIDP_OK) return;
        var state = new PadState();
        for (int i = 0; i < count; i++) if (usages[i] >= 1 && usages[i] <= 10) state.Buttons |= 1 << (usages[i] - 1);
        if (HidP_GetUsageValue(0, 1, 0, 0x39, out hat, data, report, size) == HIDP_OK) state.Hat = (int)hat;
        state.LX = Axis(0x30, data, report);
        state.LY = Axis(0x31, data, report);
        state.RX = Axis(0x33, data, report);
        state.RY = Axis(0x34, data, report);
        double triggers = Axis(0x32, data, report); // both share one axis: LT raises it, RT lowers it
        state.Trigger = triggers > 0.25 ? 1 : triggers < -0.25 ? -1 : 0;
        Engine.Report(device, state);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_INPUT_DEVICE_CHANGE)
        {
            if (m.WParam.ToInt64() == 1) Preparsed(m.LParam);
            else
            {
                IntPtr data;
                if (preparsed.TryGetValue(m.LParam, out data) && data != IntPtr.Zero) Marshal.FreeHGlobal(data);
                Engine.Disconnected(m.LParam);
                preparsed.Remove(m.LParam);
                addresses.Remove(m.LParam);
            }
        }
        else if (m.Msg == WM_INPUT)
        {
            uint size = 0;
            GetRawInputData(m.LParam, 0x10000003, null, ref size, HEADER);
            var data = new byte[size];
            if (size > 32 && GetRawInputData(m.LParam, 0x10000003, data, ref size, HEADER) == size && BitConverter.ToUInt32(data, 0) == 2)
            {
                int length = BitConverter.ToInt32(data, 24), count = BitConverter.ToInt32(data, 28);
                for (int i = 0; i < count && 32 + (i + 1) * length <= data.Length; i++)
                {
                    var report = new byte[length];
                    Array.Copy(data, 32 + i * length, report, 0, length);
                    Report(new IntPtr(BitConverter.ToInt64(data, 8)), report);
                }
            }
        }
        base.WndProc(ref m);
    }
}
