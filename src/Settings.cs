using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using Windows.UI.Notifications.Management;
using Forms = System.Windows.Forms;

partial class Halo
{
    // Keep this order for compatibility with the first preference file format.
    static readonly string[] OptionLabels = { "Position", "Theme", "Animation", "Width", "Duration", "Surface", "Sound", "Monitor" };
    ComboBox[] Options() => new[] { position, theme, motion, size, duration, surface, sound, monitor };
    static string AppVersion => typeof(Halo).Assembly.GetName().Version.ToString(3);

    Halo(bool test, bool setup = false)
    {
        silentTest = test;
        SourceInitialized += (_, __) => Caption();
        Activated += (_, __) => { Caption(); refreshStage?.Invoke(); };
        Title = "HaloNotify v" + AppVersion;
        using var logo = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        Icon = Imaging.CreateBitmapSourceFromHIcon(logo.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        MinWidth = 434;
        Width = SystemParameters.WorkArea.Width >= 1100 ? Math.Min(1190, SystemParameters.WorkArea.Width - 24) : 530;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ink("#161827");
        Foreground = Brushes.White;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        if (setup) return;
        var panel = new StackPanel { Margin = new Thickness(26, 18, 26, 18) };
        panel.MaxWidth = 512;
        panel.VerticalAlignment = VerticalAlignment.Center;
        var columns = new Grid { MaxWidth = 1230, VerticalAlignment = VerticalAlignment.Center };
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        columns.Children.Add(panel);
        var stage = new StackPanel { Width = StageWidth + 4, Background = Brushes.Transparent };
        var scaledStage = new Viewbox { Child = stage, StretchDirection = StretchDirection.DownOnly,
            Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(scaledStage, 1);
        Content = new ScrollViewer { Content = columns, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        MaxHeight = SystemParameters.WorkArea.Height;
        var brand = new StackPanel { Orientation = Orientation.Horizontal };
        brand.Children.Add(Ring(36));
        brand.Children.Add(new TextBlock { Text = "HaloNotify", FontFamily = new FontFamily("Segoe UI Variable Display"), FontWeight = FontWeights.SemiBold, FontSize = 26, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        brand.Children.Add(new TextBlock { Text = "v" + AppVersion, Foreground = Ink("#9AC4EF"),
            FontSize = 13, Margin = new Thickness(12, 4, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(brand);
        // Keep the entire hover target visible even at high display scaling.
        void PlaceStage(double width)
        {
            bool wide = width >= 1060;
            if (wide == (scaledStage.Parent == columns) && scaledStage.Parent != null) return;
            if (scaledStage.Parent is Panel old) old.Children.Remove(scaledStage);
            if (wide)
            {
                scaledStage.Margin = new Thickness(6, 8, 24, 8);
                scaledStage.Width = Math.Min(StageWidth + 4, width - 494);
                columns.Children.Add(scaledStage);
            }
            else
            {
                scaledStage.Width = double.NaN;
                scaledStage.Margin = new Thickness(0, 16, 0, 6);
                panel.Children.Insert(1, scaledStage);
            }
        }
        PlaceStage(Width);
        SizeChanged += (_, e) => {
            if (e.WidthChanged) {
                PlaceStage(e.NewSize.Width);
                if (scaledStage.Parent == columns)
                    scaledStage.Width = Math.Min(StageWidth + 4, e.NewSize.Width - 494);
            }
        };
        panel.Children.Add(new TextBlock { Text = "NOTIFICATION STYLE", Foreground = Ink("#AABAD8"), Margin = new Thickness(0, 12, 0, 6), FontSize = 11 });
        var group = new StackPanel();
        panel.Children.Add(new Border { Background = Ink("#202438"), CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 10, 16, 10), Child = group });
        var labels = OptionLabels;
        var boxes = Options();
        foreach (var box in boxes)
            StyleChoice(box);
        if (!test)
            try
            {
                Restore(File.ReadAllLines(settings));
            }
            catch (IOException) { }
        // Earlier versions did not read the desktop. Never carry that consent forward.
        if (!test && surface.SelectedIndex == 1 && !File.Exists(GlassConsent))
            surface.SelectedIndex = 0;
        glassAllowed = !test && surface.SelectedIndex == 1 && File.Exists(GlassConsent);
        BuildStage(stage);
        for (int i = 0; i < boxes.Length; i++)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            FrameworkElement input = boxes[i] == theme ? ThemeSwitch() : boxes[i];
            DockPanel.SetDock(input, Dock.Right);
            row.Children.Add(input);
            row.Children.Add(new TextBlock { Text = labels[i], VerticalAlignment = VerticalAlignment.Center });
            group.Children.Add(row);
            if (test)
                continue;
            boxes[i].SelectionChanged += (_, __) => SaveOptions();
        }
        var previewDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
        previewDelay.Tick += (_, __) =>
        {
            previewDelay.Stop();
            if (IsVisible && IsActive && stage.IsVisible)
                replayStage?.Invoke();
            else if (IsVisible && IsActive && !showingLive)
                Preview();
        };
        if (!test)
        {
        foreach (var box in boxes)
            box.SelectionChanged += (_, __) =>
            {
                if (box == sound && IsActive && stage.IsVisible)
                    PlayTone();
                if (IsVisible && IsActive)
                {
                    previewDelay.Stop();
                    previewDelay.Start();
                }
            };
        }
        var preview = new Button { Content = "Preview notification", Background = Ink("#78D6FF"), Height = 40, Margin = new Thickness(0, 12, 0, 4) };
        preview.Click += (_, __) => Preview();
        if (!test)
        {
            surface.SelectionChanged += (_, __) =>
            {
                if (surface.SelectedIndex == 1)
                    ChooseGlass();
                else
                    glassAllowed = false;
                try
                {
                    if (glassAllowed)
                        File.WriteAllText(GlassConsent, "v1");
                    else if (File.Exists(GlassConsent))
                        File.Delete(GlassConsent);
                }
                catch (IOException) { status.Text = "Glass preference is temporary."; }

            };

        }
        panel.Children.Add(preview);
        void Heading(string label) => panel.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Ink("#AABAD8"), Margin = new Thickness(0, 8, 0, 6) });
        Heading("CONNECTION");
        var link = new DockPanel();
        listen.Content = "Connect";
        listen.Width = 144;
        DockPanel.SetDock(listen, Dock.Right);
        link.Children.Add(listen);
        Connection(false);
        link.Children.Add(connection);
        panel.Children.Add(link);
        BuildConnection(panel, test, Heading);
        BuildFooter(panel, preview);
    }

    void BuildConnection(StackPanel panel, bool test, Action<string> Heading)
    {
        var remember = new CheckBox
        {
            Content = "Auto-connect",
            Foreground = Ink("#C1CDE6"),
            Margin = new Thickness(4, 10, 0, 2),
            IsChecked = !test && File.Exists(ReconnectPath)
        };
        remember.Cursor = System.Windows.Input.Cursors.Hand;
        remember.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='CheckBox'>
          <StackPanel Orientation='Horizontal' Background='Transparent'>
            <Border Name='Track' CornerRadius='10' Background='#414B68' Width='32' Height='18'>
              <Ellipse Name='Dot' HorizontalAlignment='Left' Fill='White' Width='12' Height='12' Margin='3,0'/>
            </Border>
            <ContentPresenter VerticalAlignment='Center' Margin='9,0,0,0'/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='Track' Property='Background' Value='#426AE0'/>
              <Setter TargetName='Dot' Property='HorizontalAlignment' Value='Right'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>");
        var boot = new CheckBox { Content = "Start at sign-in" };
        foreach (var b in new[] { privacy, minimized, boot, quiet, automatic })
        {
            b.Template = remember.Template;
            b.Cursor = remember.Cursor;
            b.Foreground = remember.Foreground;
            b.Margin = remember.Margin;
        }
        void Pair(CheckBox left, CheckBox right)
        {
            var pair = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
            pair.Children.Add(left);
            pair.Children.Add(right);
            panel.Children.Add(pair);
        }
        Pair(remember, privacy);
        privacy.ToolTip = "Hide titles and message text on HaloNotify banners. Native Windows banners are separate.";
        privacy.Click += (_, __) =>
        {
            if (Private)
            {
                foreach (var pending in queue)
                    pending.Title = pending.Body = "";
                popup?.Close();
            }
            refreshStage?.Invoke();
            SaveOptions();
        };
        minimized.Click += (_, __) => SaveOptions();
        Heading("SYSTEM");
        Pair(boot, minimized);
        panel.Children.Add(quiet);
        panel.Children.Add(automatic);
        automatic.Click += (_, __) => SaveOptions();
        automatic.ToolTip = "Check stable GitHub releases when opening the installed app and restart to apply updates.";
        quiet.Click += (_, __) => SaveOptions();
        remember.Click += (_, __) =>
        {
            if (test)
                return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settings));
                if (remember.IsChecked == true)
                    File.WriteAllText(ReconnectPath, "on");
                else
                    File.Delete(ReconnectPath);
            }
            catch (Exception) { remember.IsChecked = false; status.Text = "Could not save reconnect preference."; }
        };
        ResumeListening = () =>
        {
            if (remember.IsChecked != true || timer.IsEnabled)
                return;
            try
            {
                if (UserNotificationListener.Current.GetAccessStatus() == UserNotificationListenerAccessStatus.Allowed)
                    listen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            catch (Exception) { status.Text = "Launch from Start to connect."; }
        };
        if (!test)
            Loaded += (_, __) => ResumeListening();
        listen.Click += async (_, __) =>
        {
            if (timer.IsEnabled)
            {
                Stop("Disconnected");
                if (remember.IsChecked == true)
                {
                    remember.IsChecked = false;
                    try
                    {
                        File.Delete(ReconnectPath);
                    }
                    catch (Exception) { status.Text = "Disconnected. Could not clear reconnect preference."; }
                }
                return;
            }
            listen.IsEnabled = false;
            try
            {
                var access = await UserNotificationListener.Current.RequestAccessAsync();
                if (access == UserNotificationListenerAccessStatus.Allowed)
                {
                    known = null;
                    timer.Start();
                    Connection(true);
                    listen.Content = "Disconnect";
                    listen.Foreground = Ink("#7DE6CE");
                    status.Text = "Listening locally. Windows controls native banners.";
                    await Poll();
                }
                else
                    status.Text = "Allow notification access in Windows privacy settings.";
            }
            catch (Exception) { Stop("Register the package and launch from Start to connect."); }
            finally { listen.IsEnabled = true; }
        };
        timer.Tick += async (_, __) => await Poll();
        boot.Click += async (_, __) => await StartupState(boot, true);
        if (!test)
            Activated += async (_, __) =>
            {
                await StartupState(boot, false);
                if (timer.IsEnabled && !busy)
                    await Poll();
            };

    }

    void BuildFooter(StackPanel panel, Button preview)
    {
        StyleAction(preview, true);
        StyleAction(listen);

        status.Foreground = Ink("#B6BFD7");
        status.FontSize = 13;

        status.Text = "Preview works offline. Connect only if you want HaloNotify to read notification content.";
        var banners = new Button { Content = "Manage duplicate banners in Windows", Height = 32, Margin = new Thickness(0, 8, 0, 0) };
        StyleAction(banners);
        banners.Click += (_, __) =>
        {
            status.Text = "Select the sending app. Turn off banners and keep Notification Center enabled.";
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:notifications") { UseShellExecute = true });
            }
            catch (Exception) { status.Text = "Open Settings > System > Notifications."; }
        };
        panel.Children.Add(banners);
        StyleAction(updates);
        updates.Background = Brushes.Transparent;
        updates.Foreground = Ink("#78D6FF");
        updates.HorizontalAlignment = HorizontalAlignment.Right;
        updates.Margin = new Thickness(0);
        updates.Click += async (_, __) => await CheckUpdates();
        var footer = new DockPanel { Margin = new Thickness(0, 5, 0, 0) };
        DockPanel.SetDock(updates, Dock.Right);
        footer.Children.Add(updates);
        try
        {
            updateInfo.Text = "HaloNotify v" + InstalledVersion().ToString(3);
        }
        catch (Exception) { updateInfo.Text = "Local version unavailable."; }
        footer.Children.Add(updateInfo);
        panel.Children.Add(footer);
        panel.Children.Add(status);
    }
}
