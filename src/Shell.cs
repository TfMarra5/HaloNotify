using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Threading.Tasks;
using Windows.ApplicationModel;

partial class Halo
{
    static LinearGradientBrush Blue() => new LinearGradientBrush(Ink("#70E1FF").Color, Ink("#4263FF").Color, 60);
    static Border Ring(double diameter) => new Border
    {
        Height = diameter,
        Width = diameter,
        CornerRadius = new CornerRadius(diameter / 2),
        BorderBrush = Blue(),
        BorderThickness = new Thickness(diameter * .135),
        VerticalAlignment = VerticalAlignment.Center
    };

    FrameworkElement ThemeSwitch()
    {
        var row = new ThemeGrid();
        var auto = new Button { Content = "Auto" };
        var light = new Button { Content = "\u263C  Light" };
        var dark = new Button { Content = "\u263E  Dark" };
        void Paint()
        {
            foreach (var b in new[] { light, dark, auto })
            {
                bool active = theme.SelectedIndex == (b == auto ? 2 : b == light ? 1 : 0);
                b.Background = Ink(active ? "#395A99" : "#222B44");
                b.Foreground = Ink(active ? "#FFFFFF" : "#B8C6E3");
            }
        }
        foreach (var b in new[] { light, dark, auto })
        {
            StyleAction(b);
            b.Click += (_, __) => theme.SelectedIndex = b == auto ? 2 : b == light ? 1 : 0;
            row.Children.Add(b);
        }
        theme.SelectionChanged += (_, __) => Paint();
        Paint();
        return row;
    }
    class ThemeGrid : System.Windows.Controls.Primitives.UniformGrid
    {
        public ThemeGrid()
        {
            Columns = 3;
            Width = 198;
            Height = 32;
        }
    }

    async Task StartupState(CheckBox button, bool change)
    {
        if (!button.IsEnabled)
            return;
        button.IsEnabled = false;
        try
        {
            var task = await StartupTask.GetAsync("HaloStartup");
            if (change)
            {
                if (task.State == StartupTaskState.Enabled)
                    task.Disable();
                else if (task.State == StartupTaskState.Disabled)
                    await task.RequestEnableAsync();
                else
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });
            }
            button.IsChecked = task.State == StartupTaskState.Enabled || task.State == StartupTaskState.EnabledByPolicy;
            button.Content = task.State switch
            {
                StartupTaskState.Enabled => "Start at sign-in",
                StartupTaskState.Disabled => "Start at sign-in",
                _ => "Start at sign-in (managed)"
            };
        }
        catch (Exception) { button.IsChecked = false; button.Content = "Startup unavailable"; }
        finally { button.IsEnabled = true; }
    }

    string ReconnectPath => Path.Combine(Path.GetDirectoryName(settings), "reconnect");
    string GlassConsent => Path.Combine(Path.GetDirectoryName(settings), "glass-opt-in-v1");
}
