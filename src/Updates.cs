using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

partial class Halo
{
    readonly CheckBox automatic = new CheckBox { Content = "Update automatically on launch", IsChecked = true };
    readonly Button updates = new Button { Content = "Check for updates", Height = 32, Margin = new Thickness(0, 8, 0, 0) };
    readonly TextBlock updateInfo = new TextBlock { Foreground = Ink("#78D6FF"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };

    internal static Version ReadVersion(Stream input)
    {
        var config = new System.Xml.XmlReaderSettings
        {
            DtdProcessing = System.Xml.DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 65536
        };
        using var reader = System.Xml.XmlReader.Create(input, config);
        if (!reader.ReadToFollowing("Identity", "http://schemas.microsoft.com/appx/manifest/foundation/windows10") ||
            reader.GetAttribute("Name") != "TfMarra5.HaloNotify" ||
            !Version.TryParse(reader.GetAttribute("Version"), out var version) || version.Revision < 0)
            throw new InvalidDataException();
        return version;
    }

    static Version InstalledVersion()
    {
        using var file = File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppxManifest.xml"));
        return ReadVersion(file);
    }

    static bool HasPackageIdentity()
    {
        try { return Package.Current.Id.Name == "TfMarra5.HaloNotify"; }
        catch (Exception) { return false; } // Unregistered source builds have no package identity.
    }

    static bool IsInstalled()
    {
        try
        {
            var package = Package.Current;
            return package.Id.Name == "TfMarra5.HaloNotify" && package.IsDevelopmentMode &&
                string.Equals(package.InstalledLocation.Path.TrimEnd('\\'),
                    AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception) { return false; } // Unregistered preview build.
    }

    DateTime lastCheck;
    bool pendingUpdate;
    async Task CheckUpdates(bool onLaunch = false)
    {
        if (!updates.IsEnabled || pendingUpdate || silentTest)
            return;
        bool installed = IsInstalled();
        if (onLaunch && (!installed || automatic.IsChecked != true ||
            DateTime.UtcNow - lastCheck < TimeSpan.FromMinutes(10)))
            return;
        lastCheck = DateTime.UtcNow;
        updates.IsEnabled = false;
        try
        {
            var local = InstalledVersion();
            if (!onLaunch)
                updateInfo.Text = "Checking GitHub...";
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 8 * 1024 * 1024 };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("HaloNotify/" + local);
            var release = await Release.Latest(client);
            if (release == null || release.Version <= local)
            {
                updateInfo.Text = "HaloNotify v" + local.ToString(3) + (onLaunch ? "" : " - No newer release.");
                return;
            }
            if (!installed)
            {
                updateInfo.Text = "New release available. Launch from Start to update.";
                return;
            }
            if (onLaunch && automatic.IsChecked != true)
                return;
            if (!onLaunch && MessageBox.Show(this, "Install v" + release.Version.ToString(3) + " and restart HaloNotify?",
                "HaloNotify", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                updateInfo.Text = "Update postponed.";
                return;
            }
            updateInfo.Text = "Downloading v" + release.Version.ToString(3) + "...";
            var bytes = await release.Download(client);
            if (onLaunch && automatic.IsChecked != true)
            {
                updateInfo.Text = "Update cancelled.";
                return;
            }
            var folder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
            if (onLaunch && RecentlyRestarted(folder))
            {
                updateInfo.Text = "Update pending. Exit and reopen HaloNotify.";
                return;
            }
            string manifest = PrepareUpdate(folder, release.Version, bytes);
            var options = new RegisterPackageOptions { DeveloperMode = true, DeferRegistrationWhenPackagesAreInUse = true };
            var result = await new PackageManager().RegisterPackageByUriAsync(new Uri(manifest), options);
            if (result.ExtendedErrorCode != null)
                throw result.ExtendedErrorCode;
            pendingUpdate = true;
            updateInfo.Text = "Update ready for the next launch.";
            // Do not discard live messages or interrupt a permission prompt.
            if (popup == null && queue.Count == 0 && !busy && listen.IsEnabled && IsEnabled)
                RestartAfterUpdate(folder);
        }
        catch (Exception ex)
        {
            updateInfo.Text = pendingUpdate ? "Update ready. Exit and reopen HaloNotify." :
                onLaunch ? "Update unavailable. Try again later." : "Update failed: " + ex.Message;
        }
        finally { updates.IsEnabled = !pendingUpdate; }
    }

    static string PrepareUpdate(string root, Version version, byte[] bytes)
    {
        if (version <= InstalledVersion())
            throw new InvalidDataException("Expected a newer version.");
        string source = AppDomain.CurrentDomain.BaseDirectory;
        string folder = Path.Combine(root, "Releases", version + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string binary = Path.Combine(folder, "HaloNotify.exe");
        File.WriteAllBytes(binary, bytes);
        var assembly = AssemblyName.GetAssemblyName(binary);
        if (assembly.Name != "HaloNotify" || assembly.Version != version)
            throw new InvalidDataException("Release and executable versions differ.");
        foreach (var logo in new[] { "Logo44.png", "Logo50.png", "Logo150.png" })
            File.Copy(Path.Combine(source, logo), Path.Combine(folder, logo));
        var manifest = new System.Xml.XmlDocument { XmlResolver = null };
        manifest.Load(Path.Combine(source, "AppxManifest.xml"));
        var identity = (System.Xml.XmlElement)manifest.GetElementsByTagName("Identity")[0];
        identity.SetAttribute("Version", version.ToString());
        string path = Path.Combine(folder, "AppxManifest.xml");
        manifest.Save(path);
        return path;
    }

    static bool RecentlyRestarted(string folder) =>
        DateTime.UtcNow - File.GetLastWriteTimeUtc(Path.Combine(folder, "last-restart")) < TimeSpan.FromMinutes(10);

    void RestartAfterUpdate(string folder)
    {
        // If Windows defers the switch past this activation, avoid a restart loop.
        string stamp = Path.Combine(folder, "last-restart");
        if (RecentlyRestarted(folder))
            return;
        File.WriteAllText(stamp, "");
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var info = new System.Diagnostics.ProcessStartInfo(process.MainModule.FileName,
            "--reopen " + process.Id)
        {
            UseShellExecute = false
        };
        if (System.Diagnostics.Process.Start(info) != null)
            Application.Current.Shutdown();
    }

    static int Reopen(int parent)
    {
        try
        {
            string id = Package.Current.Id.FamilyName + "!Halo";
            try
            {
                using var process = System.Diagnostics.Process.GetProcessById(parent);
                if (process.ProcessName != "HaloNotify" || !process.WaitForExit(15000))
                    return 1;
            }
            catch (ArgumentException) { /* Already closed. */ }
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            System.Diagnostics.Process.Start(explorer, "shell:AppsFolder\\" + id);
            return 0;
        }
        catch (Exception) { return 1; }
    }
}
