using System;
using System.IO;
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

class Halo : Window
{
    readonly ComboBox position = Select("Top center", "Top right");
    readonly ComboBox theme = Select("Midnight", "Pearl");
    readonly ComboBox motion = Select("Expand", "Fade", "None");
    readonly ComboBox size = Select("Compact", "Wide", "Automatic");
    readonly ComboBox duration = Select("3 seconds", "5 seconds", "8 seconds");
    readonly TextBlock status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,12,0,0) };
    readonly ComboBox surface = Select("Translucent", "Frosted glass");

    [StructLayout(LayoutKind.Sequential)]
    struct Margins { public int Left, Right, Top, Bottom; }
    [DllImport("dwmapi.dll")]
    static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // Desktop Acrylic requires a non-layered window with a transparent client area.
    static bool Frost(Window window, bool dark)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var source = HwndSource.FromHwnd(hwnd);
        source.CompositionTarget.BackgroundColor = Colors.Transparent;
        var frame = new Margins { Left=-1, Right=-1, Top=-1, Bottom=-1 };
        int mode = dark ? 1 : 0, rounded = 2, transient = 3;
        DwmSetWindowAttribute(hwnd,20,ref mode,sizeof(int));
        DwmSetWindowAttribute(hwnd,33,ref rounded,sizeof(int));
        return DwmExtendFrameIntoClientArea(hwnd,ref frame) == 0 &&
               DwmSetWindowAttribute(hwnd,38,ref transient,sizeof(int)) == 0;
    }
    static void StyleChoice(ComboBox box)
    {
        box.Foreground = Brushes.White;
        box.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBox'>
          <Grid>
            <ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border Background='#303852' CornerRadius='7'><Path Data='M0 0 L4 4 L8 0' Stroke='#64E8D4' StrokeThickness='1.5' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' Margin='10,0,26,0' VerticalAlignment='Center' IsHitTestVisible='False'/>
            <Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True'>
              <Border Background='#282F46' Width='160' CornerRadius='8' Padding='4' BorderBrush='#44516E' BorderThickness='1'>
                <ItemsPresenter/>
              </Border>
            </Popup>
          </Grid>
        </ControlTemplate>");
        var style = new Style(typeof(ComboBoxItem));
        style.Setters.Add(new Setter(ForegroundProperty,Brushes.White));
        style.Setters.Add(new Setter(TemplateProperty,System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBoxItem'>
          <Border Name='Row' Background='Transparent' Padding='9,6' CornerRadius='5'><ContentPresenter/></Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='#58E3D0'/></Trigger>
            <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#414D69'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>")));
        box.ItemContainerStyle = style;
    }

    static double MeasureLine(string value, int font, bool bold)
    {
        var line = new TextBlock { Text=value, FontSize=font, FontWeight=bold ? FontWeights.SemiBold : FontWeights.Normal };
        line.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        return line.DesiredSize.Width;
    }


    const string Project = "https://github.com/TfMarra5/HaloNotify";
    const string ManifestUrl = "https://raw.githubusercontent.com/TfMarra5/HaloNotify/main/AppxManifest.xml";
    readonly Button updates = new Button { Content = "Check for updates", Height = 32, Margin = new Thickness(0,8,0,0) };
    readonly TextBlock updateInfo = new TextBlock { Foreground = Brushes.Turquoise, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,6,0,0) };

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
            using var client = new System.Net.Http.HttpClient {
                Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 65536
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("HaloNotify/" + local);
            using var data = new MemoryStream(await client.GetByteArrayAsync(ManifestUrl));
            var remote = ReadVersion(data);
            if (remote <= local) {
                updateInfo.Text = $"v{local.ToString(3)} - No newer version found.";
                return;
            }
            updateInfo.Text = $"v{remote.ToString(3)} available. Installed: v{local.ToString(3)}";
            if (MessageBox.Show(this,"An update is available. Open the GitHub project for installation instructions?",
                "HaloNotify " + remote.ToString(3),MessageBoxButton.YesNo,MessageBoxImage.Information) == MessageBoxResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Project + "#updates") { UseShellExecute = true });
        } catch (Exception) {
            updateInfo.Text = "Update check failed. Check your connection and try again.";
        } finally { updates.IsEnabled = true; }
    }


    static void StyleAction(Button button,bool primary=false)
    {
        button.Background = Ink(primary ? "#58E3D0" : "#292E44");
        button.Foreground = Ink(primary ? "#101725" : "#EDF2FF");
        button.FontWeight = FontWeights.SemiBold;
        button.Cursor = System.Windows.Input.Cursors.Hand;
        button.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
          <Border Name='Frame' Background='{TemplateBinding Background}' CornerRadius='10'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Frame' Property='Opacity' Value='0.82'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='Frame' Property='Opacity' Value='0.65'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Frame' Property='Opacity' Value='0.5'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>");
    }

    readonly Button listen = new Button { Content = "Connect notifications", Height = 36 };
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    readonly string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HaloNotify","preferences.txt");
    HashSet<uint>? known;
    Window? popup;
    bool busy;
    int session;
    static ComboBox Select(params string[] values) => new ComboBox { ItemsSource = values, SelectedIndex = 0, Height = 30, Width = 160, VerticalContentAlignment = VerticalAlignment.Center };
    static SolidColorBrush Ink(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

    [STAThread]
    static int Main(string[] args)
    {
        using var mutex = new System.Threading.Mutex(true,"Local\\HaloNotify.Main",out bool first);
        if (!first) return 1;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var halo = new Halo(args.Contains("--test"));
        if (args.Contains("--test"))
        {
            InstalledVersion();
            using var fixture = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<Identity xmlns='http://schemas.microsoft.com/appx/manifest/foundation/windows10' Name='TfMarra5.HaloNotify' Version='0.10.0.0'/>"));
            if (ReadVersion(fixture) <= new Version(0,9,0,0)) return 5;
            foreach (var box in halo.Options()) box.SelectedIndex = 0;
            halo.Preview();
            halo.position.SelectedIndex = halo.theme.SelectedIndex = halo.size.SelectedIndex = 1;
            halo.motion.SelectedIndex = 2; halo.surface.SelectedIndex = 1;
            halo.Preview();
            if (halo.popup?.IsVisible != true) return 2;
            if (halo.status.Text.StartsWith("Windows Acrylic unavailable")) return 3;
            halo.size.SelectedIndex = 2;
            halo.ShowCard("Test","Long notification",new string('W',160),null);
            return halo.popup.Width > 460 && halo.popup.ActualHeight > 108 ? 0 : 4;
        }
        using var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        using var tray = new Forms.NotifyIcon { Icon = appIcon, Text = "HaloNotify", Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip() };
        void Open() { halo.Show(); halo.WindowState = WindowState.Normal; halo.Activate(); }
        tray.DoubleClick += (_,__) => Open();
        tray.ContextMenuStrip.Items.Add("Settings",null,(_,__) => Open());
        tray.ContextMenuStrip.Items.Add("Preview",null,(_,__) => halo.Preview());
        var menu = tray.ContextMenuStrip.Items;
        var connect = menu.Add("Connect",null,(_,__) => {
            if (!halo.timer.IsEnabled) Open();
            if (halo.listen.IsEnabled) halo.listen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        tray.ContextMenuStrip.Opening += (_,__) => {
            connect.Text = halo.timer.IsEnabled ? "Disconnect" : "Connect notifications";
            connect.Enabled = halo.listen.IsEnabled;
        };
        menu.Add(new Forms.ToolStripSeparator());
        var names = new[] { "Position","Theme","Animation","Width","Duration","Surface" };
        int index = 0;
        foreach (var box in halo.Options()) {
            var group = new Forms.ToolStripMenuItem(names[index++]);
            menu.Add(group);
            for (int i=0;i<box.Items.Count;i++) {
                int choice = i;
                var item = new Forms.ToolStripMenuItem(box.Items[i].ToString());
                item.Click += (_,__) => { box.SelectedIndex = choice; halo.Preview(); };
                group.DropDownOpening += (_,__) => item.Checked = box.SelectedIndex == choice;
                group.DropDownItems.Add(item);
            }
        }
        menu.Add(new Forms.ToolStripSeparator());

        menu.Add("Check for updates",null,async (_,__) => { Open(); await halo.CheckUpdates(); });
        tray.ContextMenuStrip.Items.Add("Exit",null,(_,__) => app.Shutdown());
        halo.Closing += (_,e) => { e.Cancel = true; halo.Hide(); };
        Open();
        return app.Run();
    }

    ComboBox[] Options() => new[] { position, theme, motion, size, duration, surface };
    Halo(bool test)
    {
        Title = "HaloNotify";
        using var logo = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        Icon = Imaging.CreateBitmapSourceFromHIcon(logo.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
        MinWidth = 390;
        Width = 460;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ink("#161827");
        Foreground = Brushes.White;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.MaxWidth = 480;
        panel.VerticalAlignment = VerticalAlignment.Center;
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        MaxHeight = SystemParameters.WorkArea.Height;
        panel.Children.Add(new TextBlock { Text = "\u25EF   HaloNotify", FontSize = 26, FontWeight = FontWeights.SemiBold, Foreground = Brushes.Turquoise });
        panel.Children.Add(new TextBlock { Text = "NOTIFICATION STYLE", Margin = new Thickness(0,22,0,10), FontSize = 11 });
        var group = new StackPanel();
        panel.Children.Add(new Border { Background = Ink("#202438"), CornerRadius = new CornerRadius(14), Padding = new Thickness(16,10,16,10), Child = group });
        var labels = new[] { "Position", "Theme", "Animation", "Width", "Duration", "Surface" };
        var boxes = Options();
        foreach (var box in boxes) StyleChoice(box);
        try {
            var values = File.ReadAllLines(settings);
            for (int i=0; i<Math.Min(values.Length,boxes.Length); i++)
                if (int.TryParse(values[i],out int n) && n>=0 && n<boxes[i].Items.Count) boxes[i].SelectedIndex=n;
        } catch (IOException) { }
        for (int i=0;i<boxes.Length;i++)
        {
            var row = new DockPanel { Margin = new Thickness(0,4,0,4) };
            DockPanel.SetDock(boxes[i],Dock.Right);
            row.Children.Add(boxes[i]);
            row.Children.Add(new TextBlock { Text = labels[i], VerticalAlignment = VerticalAlignment.Center });
            group.Children.Add(row);
            if (test) continue;
            boxes[i].SelectionChanged += (_,__) => {
                try {
                    Directory.CreateDirectory(Path.GetDirectoryName(settings));
                    File.WriteAllLines(settings,Options().Select(b => b.SelectedIndex.ToString()));
                } catch (Exception) { status.Text = "Could not save preferences."; }
            };
        }
        var preview = new Button { Content = "Preview notification", Background = Brushes.Turquoise, Height = 40, Margin = new Thickness(0,18,0,10) };
        preview.Click += (_,__) => Preview();
        if (!test) surface.SelectionChanged += (_,__) => { if (IsVisible) Preview(); };
        panel.Children.Add(preview);
        panel.Children.Add(listen);
        listen.Click += async (_,__) => {
            if (timer.IsEnabled) { Stop("Disconnected"); return; }
            listen.IsEnabled = false;
            try {
                var access = await UserNotificationListener.Current.RequestAccessAsync();
                if (access == UserNotificationListenerAccessStatus.Allowed) {
                    known = null;
                    timer.Start();
                    listen.Content = "Disconnect";
                    status.Text = "Listening locally. Windows controls native banners.";
                    await Poll();
                } else status.Text = "Allow notification access in Windows privacy settings.";
            } catch (Exception) { Stop("Register the package and launch from Start to connect."); }
            finally { listen.IsEnabled = true; }
        };
        timer.Tick += async (_,__) => await Poll();
        var boot = new Button { Content = "Toggle start at sign-in", Height = 32, Margin = new Thickness(0,10,0,0) };
        boot.Click += async (_,__) => {
            try {
                var task = await StartupTask.GetAsync("HaloStartup");
                if (task.State == StartupTaskState.Enabled) task.Disable();
                else await task.RequestEnableAsync();
                status.Text = "Startup: " + task.State;
            } catch (Exception) { status.Text = "Startup requires package registration."; }
        };
        StyleAction(preview,true);
        StyleAction(listen);
        StyleAction(boot);
        status.Foreground = Ink("#B6BFD7");
        status.FontSize = 13;
        panel.Children.Add(boot);
        status.Text = "Preview works offline. Connect only if you want HaloNotify to read notification content.";
        var banners = new Button { Content = "Manage duplicate banners in Windows", Height = 32, Margin = new Thickness(0,8,0,0) };
        StyleAction(banners);
        banners.Click += (_,__) => {
            status.Text = "Select the sending app. Turn off banners and keep Notification Center enabled.";
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:notifications") { UseShellExecute = true }); }
            catch (Exception) { status.Text = "Open Settings > System > Notifications."; }
        };
        panel.Children.Add(banners);
        StyleAction(updates);
        updates.Click += async (_,__) => await CheckUpdates();
        panel.Children.Add(updates);
        try { updateInfo.Text = "HaloNotify v" + InstalledVersion().ToString(3); }
        catch (Exception) { updateInfo.Text = "Local version unavailable."; }
        panel.Children.Add(updateInfo);
        panel.Children.Add(status);
    }

    void Stop(string message)
    {
        session++;
        timer.Stop();
        popup?.Close();
        popup = null;
        known = null;
        listen.Content = "Connect notifications";
        status.Text = message;
    }

    async Task Poll()
    {
        if (busy) return;
        busy = true;
        int token = session;
        try {
            var listener = UserNotificationListener.Current;
            if (listener.GetAccessStatus()!=UserNotificationListenerAccessStatus.Allowed) { Stop("Access revoked."); return; }
            var items = await listener.GetNotificationsAsync(NotificationKinds.Toast);
            if (token != session) return;
            var latest = known == null ? null : items.Where(x => !known.Contains(x.Id)).OrderByDescending(x => x.CreationTime).FirstOrDefault();
            known = new HashSet<uint>(items.Select(x => x.Id));
            if (latest == null) return;
            var binding = latest.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
            if (binding == null) return;
            var lines = binding.GetTextElements().Select(x => x.Text).ToArray();
            BitmapImage? icon = null;
            try {
                using var stream = await latest.AppInfo.DisplayInfo.GetLogo(new Windows.Foundation.Size(48,48)).OpenReadAsync();
                using var input = stream.AsStreamForRead();
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = input;
                bitmap.EndInit();
                icon = bitmap;
            } catch (Exception) { /* Apps without logos use the ring. */ }
            if (session == token) ShowCard(latest.AppInfo.DisplayInfo.DisplayName,lines.FirstOrDefault() ?? "",string.Join(" ",lines.Skip(1)),icon);
        } catch (Exception) { Stop("Could not read notifications. Check access and reconnect."); }
        finally { busy = false; }
    }

    void Preview() => ShowCard("HaloNotify","Your workspace is ready","Click this banner to dismiss it.",null);

    void ShowCard(string source,string title,string body,ImageSource? icon)
    {
        popup?.Close();
        var area = SystemParameters.WorkArea;
        bool dark = theme.SelectedIndex == 0;
        bool auto = size.SelectedIndex == 2;
        double width = size.SelectedIndex == 0 ? 356 : 460;
        if (auto) {
            double text = Math.Max(MeasureLine(source,12,true),Math.Max(MeasureLine(title,16,true),MeasureLine(body,13,false)));
            width = Math.Max(356,Math.Min(620,Math.Ceiling(text)+96));
        }
        width = Math.Min(width,area.Width-32);
        var scale = new ScaleTransform();
        var card = new Border {
            Background = Ink(dark ? "#F0151722" : "#F0FAFAFF"), CornerRadius = new CornerRadius(26),
            BorderBrush = Ink(dark ? "#485064" : "#CAD0DE"), BorderThickness = new Thickness(1),
            Padding = new Thickness(18,12,18,12), RenderTransform = scale, RenderTransformOrigin = new Point(.5,0)
        };
        bool glass = surface.SelectedIndex == 1 && !SystemParameters.HighContrast;
        var window = new Window {
            Width = width, MinHeight = 108, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.None, AllowsTransparency = !glass,
            Background = Brushes.Transparent, ShowActivated = false, Topmost = true, ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize, Content = card, Top = area.Top+14,
            Left = position.SelectedIndex == 0 ? area.Left+(area.Width-width)/2 : area.Right-width-16
        };
        popup = window;
        var layout = new DockPanel();
        card.Child = layout;
        if (icon != null) layout.Children.Add(new Image { Width = 36, Height = 36, Source = icon });
        else layout.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(5), BorderBrush = Ink(dark ? "#58E3D0" : "#007F79") });
        var copy = new StackPanel { Margin = new Thickness(14,0,0,0), VerticalAlignment = VerticalAlignment.Center };
        layout.Children.Add(copy);
        void Line(string value,int font,bool bold,string color) => copy.Children.Add(new TextBlock {
            Text = value.Replace('\n',' ').Replace('\r',' '), FontSize = font, Foreground = Ink(color),
            TextWrapping = auto ? TextWrapping.Wrap : TextWrapping.NoWrap,
            MaxHeight = auto ? font*4.3 : double.PositiveInfinity,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0,1,0,1)
        });
        Line(source,12,true,dark ? "#58E3D0" : "#007F79");
        Line(title,16,true,dark ? "#FFFFFF" : "#141727");
        if (body.Length>0) Line(body,13,false,dark ? "#CED1E0" : "#42485A");
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(new[]{3,5,8}[duration.SelectedIndex]) };
        int style = SystemParameters.ClientAreaAnimation ? motion.SelectedIndex : 2;
        void Animate(bool enter)
        {
            double from = enter ? 0 : 1;
            double to = 1-from;
            var fade = new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(enter ? 240 : 160));
            if (!enter) fade.Completed += (_,__) => { if (window.IsVisible) window.Close(); };
            card.BeginAnimation(OpacityProperty,fade);
            if (style == 0) {
                var grow = new DoubleAnimation(.72+.28*from,.72+.28*to,fade.Duration) { EasingFunction = new CubicEase() };
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,grow);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty,grow);
            }
        }
        timeout.Tick += (_,__) => { timeout.Stop(); if (style==2) window.Close(); else Animate(false); };
        window.Closed += (_,__) => { timeout.Stop(); if (popup==window) popup=null; };
        window.MouseLeftButtonUp += (_,__) => window.Close();
        if (glass) {
            card.CornerRadius = new CornerRadius(8);
            window.SourceInitialized += (_,__) => {
                if (Frost(window,dark))
                {
                    card.Background = new LinearGradientBrush(Ink(dark ? "#60435B78" : "#70D1FAFF").Color, Ink(dark ? "#45101730" : "#50FFFFFF").Color, 120);
                    card.BorderBrush = Ink("#90C3F7FF");
                }
                else {
                    card.Background = Ink(dark ? "#151722" : "#FAFAFF");
                    status.Text = "Windows Acrylic unavailable. Using a solid background.";
                }
            };
        }
        window.Show();

        if (style!=2) Animate(true);
        timeout.Start();
    }
}
