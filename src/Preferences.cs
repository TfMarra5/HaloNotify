using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

partial class Halo
{

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    static System.Drawing.Icon ConnectedIcon(System.Drawing.Icon normal)
    {
        using var bmp = normal.ToBitmap();
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int side = bmp.Width;
            g.FillEllipse(System.Drawing.Brushes.MediumSpringGreen, side * .6f, side * .6f, side * .38f, side * .38f);
        }
        var handle = bmp.GetHicon();
        try
        {
            return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(handle).Clone();
        }
        finally { DestroyIcon(handle); }
    }

    readonly CheckBox quiet = new CheckBox { Content = "Pause for full-screen apps and presentations" };
    readonly ComboBox monitor = Select(new[] { "Primary", "Follow pointer" }.Concat(Forms.Screen.AllScreens.Select(s => s.DeviceName.TrimStart('\\', '.'))).ToArray());

    Rect MonitorArea(bool onSettingsMonitor = false)
    {
        var target = onSettingsMonitor ? Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle)
            : monitor.SelectedIndex == 1 ? Forms.Screen.FromPoint(Forms.Cursor.Position)
            : Forms.Screen.AllScreens.FirstOrDefault(s => s.DeviceName.TrimStart('\\', '.') == monitor.SelectedItem.ToString());
        if (target == null || target.Primary)
            return SystemParameters.WorkArea;
        var r = target.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(new Border());
        return new Rect(r.X / dpi.DpiScaleX, r.Y / dpi.DpiScaleY, r.Width / dpi.DpiScaleX, r.Height / dpi.DpiScaleY);
    }

    readonly CheckBox privacy = new CheckBox { Content = "Private mode" };
    readonly CheckBox minimized = new CheckBox { Content = "Open in tray" };
    readonly Dictionary<string, string> muted = new Dictionary<string, string>();
    readonly TextBlock connection = new TextBlock { VerticalAlignment = VerticalAlignment.Center, FontSize = 14 };
    Action? refreshStage;
    Action<bool>? setTray;
    Notice? lastApp;
    bool Private => privacy.IsChecked == true;
    bool Dark => theme.SelectedIndex == 0 || (theme.SelectedIndex == 2 &&
        !Equals(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1), 1));
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    void Caption()
    {
        if (SystemParameters.HighContrast)
            return;
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
            return;
        // The title bar matches the settings shell. Theme selects the notification palette.
        int dark = 1, color = 0x271816;
        DwmSetWindowAttribute(handle, 20, ref dark, 4);
        DwmSetWindowAttribute(handle, 35, ref color, 4);
    }
    void Connection(bool active)
    {
        testDelivery.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        connection.ToolTip = null;
        connection.Text = active ? "\u25CF  Connected" : "\u25CF  Disconnected";
        connection.Foreground = Ink(active ? "#7DE6CE" : "#B5BDD4");
        setTray?.Invoke(active);
    }
    Dictionary<string, ComboBox> Choices() => new Dictionary<string, ComboBox>
    {
        ["position"] = position,
        ["theme"] = theme,
        ["animation"] = motion,
        ["width"] = size,
        ["duration"] = duration,
        ["surface"] = surface,
        ["sound"] = sound,
        ["monitor"] = monitor
    };

    void Restore(string[] lines)
    {
        var old = Options();
        var choices = Choices();
        for (int i = 0; i < lines.Length; i++)
        {
            var pair = lines[i].Split(new[] { '=' }, 2);
            if (pair.Length == 1)
            {
                if (i < old.Length && int.TryParse(pair[0], out int n) && n >= 0 && n < old[i].Items.Count)
                    old[i].SelectedIndex = n;
                continue;
            }
            if (choices.TryGetValue(pair[0], out var box))
            {
                if (box.Items.Contains(pair[1]))
                    box.SelectedItem = pair[1];
            }
            else if (pair[0] == "private")
                privacy.IsChecked = pair[1] == "True";
            else if (pair[0] == "updates")
                automatic.IsChecked = pair[1] == "True";
            else if (pair[0] == "quiet")
                quiet.IsChecked = pair[1] == "True";
            else if (pair[0] == "tray")
                minimized.IsChecked = pair[1] == "True";
            else if (pair[0] == "mute")
            {
                var app = pair[1].Split('|');
                if (app.Length == 2)
                    muted[Uri.UnescapeDataString(app[0])] = Uri.UnescapeDataString(app[1]);
            }
        }
    }

    void SaveOptions()
    {
        if (silentTest)
            return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settings));
            var lines = Choices().Select(p => p.Key + "=" + p.Value.SelectedItem).ToList();
            lines.Add("private=" + Private);
            lines.Add("updates=" + (automatic.IsChecked == true));
            lines.Add("quiet=" + (quiet.IsChecked == true));
            lines.Add("tray=" + (minimized.IsChecked == true));
            lines.AddRange(muted.Select(p => "mute=" + Uri.EscapeDataString(p.Key) + "|" + Uri.EscapeDataString(p.Value)));
            File.WriteAllLines(settings, lines);
        }
        catch (Exception) { status.Text = "Could not save preferences."; }
    }

    void FilterMenu(Forms.ContextMenuStrip root, TraySkin skin)
    {
        var filters = new Forms.ToolStripMenuItem("Muted apps");
        root.Items.Add(filters);
        filters.DropDown.Renderer = skin;
        filters.DropDownOpening += (_, __) =>
        {
            while (filters.DropDownItems.Count > 0)
            {
                var old = filters.DropDownItems[0];
                filters.DropDownItems.RemoveAt(0);
                old.Dispose();
            }
            var app = lastApp;
            if (app != null && !muted.ContainsKey(app.App))
                filters.DropDownItems.Add("Mute " + app.Name, null, (_, __) =>
                {
                    muted[app.App] = app.Name;
                    if (lastApp == app && showingLive)
                        popup?.Close();
                    SaveOptions();
                });
            foreach (var pair in muted)
                filters.DropDownItems.Add("Unmute " + pair.Value, null, (_, __) => { muted.Remove(pair.Key); SaveOptions(); });
            if (filters.DropDownItems.Count == 0)
                filters.DropDownItems.Add("No recent app").Enabled = false;
        };
        filters.DropDownItems.Add("No recent app");
    }
}
