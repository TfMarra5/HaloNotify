using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
partial class Halo : Window
{
    readonly ComboBox position = Select("Top center", "Top right");
    readonly ComboBox theme = Select("Dark", "Light", "Auto");
    readonly ComboBox motion = Select("Expand", "Fade", "None");
    readonly ComboBox size = Select("Compact", "Wide", "Automatic");
    readonly ComboBox duration = Select("3 seconds", "5 seconds", "8 seconds");
    readonly TextBlock status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    readonly ComboBox surface = Select("Translucent", "Frosted glass");

    readonly ComboBox sound = Select("Soft ping", "Muted", "Bubble", "Crystal", "Low tap", "Breeze");
    readonly System.Media.SoundPlayer ping = new System.Media.SoundPlayer();
    bool silentTest;

    readonly Button listen = new Button { Content = "Disconnected    |    Connect notifications", Height = 36 };
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    readonly string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HaloNotify", "preferences.txt");
    HashSet<uint>? known;
    Window? popup;
    Action ResumeListening = () => { };
    bool busy;
    static ComboBox Select(params string[] values) => new ComboBox { ItemsSource = values, SelectedIndex = 0, Height = 30, Width = 160, VerticalContentAlignment = VerticalAlignment.Center };
    static SolidColorBrush Ink(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--reopen" && int.TryParse(args[1], out int parent))
            return Reopen(parent);
        bool screenshots = args.Contains("--screenshots");
        bool testing = screenshots || args.Contains("--test");
        string key = testing ? "HaloNotify.Smoke" : "HaloNotify.Main";
        System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.SystemDefault;
        using var mutex = new System.Threading.Mutex(true, "Local\\" + key, out bool first);
        using var activate = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "Local\\" + key + ".Activate");
        if (!first)
        {
            activate.Set();
            return 0;
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var halo = new Halo(testing);
        if (screenshots)
            return Screenshots(halo);
        if (testing)
            return SmokeTest(halo);
        using var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        using var tray = new Forms.NotifyIcon { Icon = appIcon, Text = "HaloNotify", Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip() };
        void CheckAtLaunch() => halo.Dispatcher.BeginInvoke((Action)(() => _ = halo.CheckUpdates(true)));
        void Open()
        {
            halo.Show();
            halo.WindowState = WindowState.Normal;
            halo.Activate();
        }
        void Launch()
        {
            Open();
            CheckAtLaunch();
        }
        var registration = System.Threading.ThreadPool.RegisterWaitForSingleObject(activate, (_, __) => halo.Dispatcher.BeginInvoke((Action)Launch), null, -1, false);
        app.Exit += (_, __) => registration.Unregister(null);
        using var connectedIcon = ConnectedIcon(appIcon);
        halo.setTray = active =>
        {
            tray.Icon = active ? connectedIcon : appIcon;
            tray.Text = active ? "HaloNotify - Connected" : "HaloNotify - Disconnected";
        };
        halo.setTray(false);
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(halo.Dispatcher));
        var skin = new TraySkin();
        tray.ContextMenuStrip.Renderer = skin;
        tray.ContextMenuStrip.Font = new System.Drawing.Font("Segoe UI", 10);
        tray.ContextMenuStrip.Items.Add(new Forms.ToolStripLabel("HaloNotify") { Padding = new Forms.Padding(0, 8, 0, 8) });
        tray.ContextMenuStrip.Items.Add(new Forms.ToolStripSeparator());
        tray.DoubleClick += (_, __) => Open();
        tray.ContextMenuStrip.Items.Add("Settings", null, (_, __) => Open());
        tray.ContextMenuStrip.Items.Add("Preview", null, (_, __) => halo.Preview());
        var menu = tray.ContextMenuStrip.Items;
        halo.FilterMenu(tray.ContextMenuStrip, skin);
        var connect = menu.Add("Connect", null, (_, __) =>
        {
            if (!halo.timer.IsEnabled)
                Open();
            if (halo.listen.IsEnabled)
                halo.listen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        tray.ContextMenuStrip.Opening += (_, __) =>
        {
            connect.Text = halo.timer.IsEnabled ? "Disconnect" : "Connect notifications";
            connect.Enabled = halo.listen.IsEnabled;
        };
        menu.Add(new Forms.ToolStripSeparator());
        var names = OptionLabels;
        int index = 0;
        foreach (var box in halo.Options())
        {
            var group = new Forms.ToolStripMenuItem(names[index++]);
            group.DropDown.Renderer = skin;
            menu.Add(group);
            for (int i = 0; i < box.Items.Count; i++)
            {
                int choice = i;
                var item = new Forms.ToolStripMenuItem(box.Items[i].ToString());
                item.Click += (_, __) => { box.SelectedIndex = choice; if (!halo.IsActive) halo.Preview(); };
                group.DropDownOpening += (_, __) => item.Checked = box.SelectedIndex == choice;
                group.DropDownItems.Add(item);
            }
        }
        menu.Add(new Forms.ToolStripSeparator());

        menu.Add("Check for updates", null, async (_, __) => { Open(); await halo.CheckUpdates(); });
        tray.ContextMenuStrip.Items.Add("Exit", null, (_, __) => app.Shutdown());
        foreach (Forms.ToolStripItem entry in menu)
            if (entry is Forms.ToolStripMenuItem)
                entry.Padding = new Forms.Padding(4, 5, 8, 5);
        halo.Closing += (_, e) => { e.Cancel = true; halo.Hide(); };
        if (halo.minimized.IsChecked == true)
        {
            halo.Dispatcher.BeginInvoke((Action)halo.ResumeListening);
            CheckAtLaunch();
        }
        else
            Launch();
        return app.Run();
    }
}
