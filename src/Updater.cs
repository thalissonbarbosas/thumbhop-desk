using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

enum UpdateState { Idle, Checking, Current, Available, Installing, Failed }

// Looks for a newer release on GitHub. It only replaces the program when asked to.
static class Updater
{
    class Client : WebClient
    {
        protected override WebRequest GetWebRequest(Uri address)
        {
            var request = (HttpWebRequest)base.GetWebRequest(address);
            request.UserAgent = "ThumbHopDesk";
            request.Timeout = 20000;
            return request;
        }
    }

    public const string Page = "https://github.com/thalissonbarbosas/thumbhop-desk";
    public static string Releases = Page + "/releases/";
    public static readonly Version Installed = Short(Assembly.GetExecutingAssembly().GetName().Version);
    public static UpdateState State;
    public static Version Latest;
    public static string Error = "";
    public static bool Announce; // found by itself, so the user does not know yet
    public static Action Changed = delegate { }; // runs on the window thread, like the next ones
    public static Action<Action> OnWindow = action => action();
    public static Action Restart = delegate { };

    static DateTime next = DateTime.MinValue;

    static string Program { get { return Assembly.GetExecutingAssembly().Location; } }
    static Version Short(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }

    // Called every minute.
    public static void Daily()
    {
        if (!Engine.Config.Updates || DateTime.UtcNow < next || State == UpdateState.Available) return;
        Check(true);
    }

    public static void Check(bool quiet)
    {
        if (Store.Packaged || State == UpdateState.Checking || State == UpdateState.Installing) return;
        next = DateTime.UtcNow.AddDays(1);
        Work(UpdateState.Checking, delegate
        {
            Version latest = Find();
            OnWindow(delegate
            {
                Latest = latest;
                State = latest > Installed ? UpdateState.Available : UpdateState.Current;
                Announce = quiet && State == UpdateState.Available;
                Changed();
            });
        }, quiet);
    }

    public static void Install()
    {
        if (State != UpdateState.Available) return;
        Version version = Latest;
        Work(UpdateState.Installing, delegate
        {
            Replace(Download(version));
            OnWindow(delegate { Restart(); });
        }, false);
    }

    static void Work(UpdateState state, Action action, bool quiet)
    {
        State = state;
        Changed();
        ThreadPool.QueueUserWorkItem(delegate
        {
            string error;
            try { action(); return; }
            catch (WebException) { error = "update_no_network"; }
            catch (InvalidDataException) { error = "update_bad_file"; }
            catch (Exception) { error = "update_no_access"; }
            OnWindow(delegate
            {
                if (quiet) next = DateTime.UtcNow.AddHours(1);
                Error = error;
                State = quiet ? UpdateState.Idle : UpdateState.Failed;
                Changed();
            });
        });
    }

    // The address of the latest release redirects to its tag, which holds the version.
    static Version Find()
    {
        var request = (HttpWebRequest)WebRequest.Create(Releases + "latest");
        request.UserAgent = "ThumbHopDesk";
        request.AllowAutoRedirect = false;
        request.Timeout = 20000;
        using (var response = request.GetResponse())
        {
            Version version = VersionIn(response.Headers["Location"]);
            if (version == null) throw new WebException("no version");
            return version;
        }
    }

    public static Version VersionIn(string address)
    {
        int tag = (address ?? "").LastIndexOf("/tag/v", StringComparison.Ordinal);
        Version version;
        return tag >= 0 && Version.TryParse(address.Substring(tag + 6), out version) ? Short(version) : null;
    }

    public static string HashIn(string sums, string name)
    {
        foreach (string line in sums.Split('\n'))
        {
            string[] parts = line.Trim().Split(new[] { ' ', '*' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && parts[1] == name) return parts[0].ToLowerInvariant();
        }
        return "";
    }

    static string Download(Version version)
    {
        string name = "thumbhop-desk-" + version + ".exe", folder = Releases + "download/v" + version + "/", file = Program + ".new";
        using (var client = new Client())
        using (var sha = SHA256.Create())
        {
            byte[] data = client.DownloadData(folder + name);
            string hash = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            if (hash != HashIn(client.DownloadString(folder + "SHA256SUMS"), name)) throw new InvalidDataException();
            File.WriteAllBytes(file, data);
        }
        try { if (Short(AssemblyName.GetAssemblyName(file).Version) == version) return file; }
        catch (BadImageFormatException) { }
        File.Delete(file);
        throw new InvalidDataException();
    }

    // Windows does not let a running program be overwritten, but it can be renamed.
    static void Replace(string file)
    {
        string old = Program + ".old";
        File.Delete(old);
        File.Move(Program, old);
        try { File.Move(file, Program); }
        catch (Exception) { File.Move(old, Program); throw; }
    }

    public static void StartNew(bool background) { Process.Start(Program, "--updated" + (background ? " --background" : "")); }

    public static void CleanUp()
    {
        foreach (string end in new[] { ".old", ".new" })
        {
            try { File.Delete(Program + end); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}