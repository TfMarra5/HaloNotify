using System;
using System.IO;
using System.Net.Http;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Windows.ApplicationModel;
using Forms = System.Windows.Forms;

partial class Halo
{
    const string Project = "https://github.com/TfMarra5/HaloNotify";
    const string ManifestUrl = "https://raw.githubusercontent.com/TfMarra5/HaloNotify/main/AppxManifest.xml";
    readonly Button updates = new Button { Content = "Check for updates", Height = 32, Margin = new Thickness(0,8,0,0) };
    readonly TextBlock updateInfo = new TextBlock { Foreground = Ink("#78D6FF"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,6,0,0) };

    static Version ReadVersion(Stream input)
    {
        var config = new System.Xml.XmlReaderSettings {
            DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 65536
        };
        using var reader = System.Xml.XmlReader.Create(input,config);
        if (!reader.ReadToFollowing("Identity","http://schemas.microsoft.com/appx/manifest/foundation/windows10") ||
            reader.GetAttribute("Name") != "TfMarra5.HaloNotify" ||
            !Version.TryParse(reader.GetAttribute("Version"),out var version) || version.Revision < 0)
            throw new InvalidDataException();
        return version;
    }

    static Version InstalledVersion()
    {
        using var file = File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AppxManifest.xml"));
        return ReadVersion(file);
    }

    async Task CheckUpdates()
    {
        if (!updates.IsEnabled) return;
        updates.IsEnabled = false;
        updateInfo.Text = "Checking GitHub...";
        try {
            var local = InstalledVersion();
            var remote = await LatestVersion();
            if (remote <= local) {
                updateInfo.Text = $"v{local.ToString(3)} - No newer version found.";
                return;
            }
            updateInfo.Text = $"v{remote.ToString(3)} available. Installed: v{local.ToString(3)}";
            if (MessageBox.Show(this,"An update is available. Open the GitHub project for installation instructions?",
                "HaloNotify " + remote.ToString(3),MessageBoxButton.YesNo,MessageBoxImage.Information) == MessageBoxResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Project + "#updates") { UseShellExecute = true });
        } catch (Exception ex) {
            updateInfo.Text = "Update check: " + ex.Message;
        } finally { updates.IsEnabled = true; }
    }


    static async Task<Version> LatestVersion()
    {
        using var client = new HttpClient { Timeout=TimeSpan.FromSeconds(7), MaxResponseContentBufferSize=65536 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("HaloNotify/" + InstalledVersion());
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github.raw+json");
        string failure = "";
        foreach (var url in new[]{ ManifestUrl, "https://api.github.com/repos/TfMarra5/HaloNotify/contents/AppxManifest.xml?ref=main" }) {
            try {
                using var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) {
                    failure = "HTTP " + (int)response.StatusCode;
                    continue;
                }
                using var data = await response.Content.ReadAsStreamAsync();
                return ReadVersion(data);
            } catch (TaskCanceledException) { failure = "GitHub timed out"; }
              catch (HttpRequestException e) {
                var cause = e.GetBaseException();
                failure = cause is System.Net.WebException web ? web.Status.ToString() : cause.Message;
              }
              catch (Exception e) when (e is System.Xml.XmlException || e is InvalidDataException) {
                failure = "Unexpected manifest format";
              }
        }
        throw new IOException(failure);
    }

}
