using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Windows.Management.Deployment;

// Built separately. Only this executable carries an embedded, ready-to-register app.
static class Setup
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--verify")
        {
            Unpack(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "verify"));
            return 0;
        }
        var app = new Application();
        return app.Run(Halo.SetupWindow());
    }

    static string Unpack(string root)
    {
        var embedded = Assembly.GetExecutingAssembly();
        var version = embedded.GetName().Version;
        string folder = Path.Combine(root, version.ToString());
        Directory.CreateDirectory(folder);
        foreach (var name in new[] { "HaloNotify.exe", "Logo44.png", "Logo50.png", "Logo150.png", "AppxManifest.xml" })
        {
            using var input = embedded.GetManifestResourceStream(name) ?? throw new InvalidDataException(name);
            using var output = File.Create(Path.Combine(folder, name));
            input.CopyTo(output);
        }
        var binary = AssemblyName.GetAssemblyName(Path.Combine(folder, "HaloNotify.exe"));
        if (binary.Name != "HaloNotify" || binary.Version != version)
            throw new InvalidDataException("Setup and application versions differ.");
        string manifest = Path.Combine(folder, "AppxManifest.xml");
        using var stream = File.OpenRead(manifest);
        if (Halo.ReadVersion(stream) != version)
            throw new InvalidDataException("Package version mismatch.");
        return manifest;
    }

    internal static async Task Install()
    {
        var manager = new PackageManager();
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        const string family = "TfMarra5.HaloNotify_td4hpyqymdb2e";
        var installed = manager.FindPackagesForUser("", family);
        foreach (var package in installed)
        {
            var id = package.Id.Version;
            var current = new Version(id.Major, id.Minor, id.Build, id.Revision);
            if (current > version) throw new InvalidOperationException("A newer HaloNotify version is already installed.");
            if (current == version) { Open(); return; }
        }

        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HaloNotify", "App");
        var manifest = Unpack(root);
        var options = new RegisterPackageOptions { DeveloperMode = true, ForceTargetAppShutdown = true };
        var result = await manager.RegisterPackageByUriAsync(new Uri(manifest), options);
        if (result.ExtendedErrorCode != null) throw result.ExtendedErrorCode;
        foreach (var package in manager.FindPackagesForUser("", family))
        {
            var id = package.Id.Version;
            if (new Version(id.Major, id.Minor, id.Build, id.Revision) == version)
            {
                Open();
                return;
            }
        }
        throw new InvalidOperationException("Windows did not register the new version.");

        void Open()
        {
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            System.Diagnostics.Process.Start(explorer, "shell:AppsFolder\\" + family + "!Halo");
        }
    }
}

partial class Halo
{
    internal static Window SetupWindow()
    {
        var halo = new Halo(test: true, setup: true) {
            Width = 680, MaxHeight = SystemParameters.WorkArea.Height, Title = "HaloNotify Setup v" + AppVersion
        };
        var stack = new StackPanel { Margin = new Thickness(24,18,24,20), Width = StageWidth + 4 };
        halo.Content = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var header = new DockPanel { Margin = new Thickness(0,0,0,18) };
        header.Children.Add(Ring(35));
        var toggle = halo.ThemeSwitch();
        DockPanel.SetDock(toggle, Dock.Right);
        header.Children.Add(toggle);
        header.Children.Add(new TextBlock { Text = "HaloNotify   v" + AppVersion, FontSize = 23,
            Margin = new Thickness(12,0,0,0), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(header);
        halo.theme.SelectedIndex = 1;
        halo.surface.SelectedIndex = 1;
        halo.duration.SelectedIndex = 1;
        halo.sound.SelectedIndex = 1;
        halo.BuildStage(stack);
        halo.theme.SelectionChanged += (_,__) => halo.replayStage?.Invoke();
        var message = new TextBlock { Text = "Installation restarts HaloNotify and keeps your settings. Requires Windows 11 Developer Mode.",
            TextWrapping = TextWrapping.Wrap, Foreground = Ink("#BDCEED"), FontSize = 13, Margin = new Thickness(0,18,0,12) };
        stack.Children.Add(message);
        var install = new Button { Content = "Install HaloNotify " + AppVersion, Height = 42 };
        StyleAction(install, true);
        stack.Children.Add(install);
        halo.Closing += (_, e) => e.Cancel = !install.IsEnabled;
        install.Click += async (_,__) => {
            install.IsEnabled = false;
            message.Text = "Registering HaloNotify with Windows...";
            try {
                await Setup.Install();
                install.IsEnabled = true;
                halo.Close();
            } catch (Exception ex) {
                message.Text = "Setup failed. " + ex.Message;
                install.IsEnabled = true;
            }
        };
        return halo;
    }
}
