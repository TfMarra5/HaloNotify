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

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
partial class Halo : Window
{
    readonly ComboBox position = Select("Top center", "Top right");
    readonly ComboBox theme = Select("Dark", "Light");
    readonly ComboBox motion = Select("Expand", "Fade", "None");
    readonly ComboBox size = Select("Compact", "Wide", "Automatic");
    readonly ComboBox duration = Select("3 seconds", "5 seconds", "8 seconds");
    readonly TextBlock status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,12,0,0) };
    readonly ComboBox surface = Select("Translucent", "Frosted glass");

    readonly ComboBox sound = Select("Soft ping","Muted","Bubble","Crystal","Low tap","Breeze");
    readonly System.Media.SoundPlayer ping = new System.Media.SoundPlayer();
    bool silentTest;

    void PlayTone() {
        if(silentTest || sound.SelectedIndex==1) return;
        try {
            ping.Stop();
            var old = ping.Stream;
            ping.Stream = PingWave(sound.SelectedIndex);
            old?.Dispose();
            ping.Play();
        } catch (Exception) { status.Text="Sound unavailable."; }
    }

    static Stream PingWave(int tone)
    {
        const int rate=44100, count=rate*38/100;
        var stream=new MemoryStream();
        using var w=new BinaryWriter(stream,System.Text.Encoding.ASCII,true);
        w.Write("RIFF".ToCharArray()); w.Write(36+count*2);
        w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1);
        w.Write((short)1); w.Write(rate); w.Write(rate*2);
        w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(count*2);
        for(int i=0;i<count;i++) {
            double t=(double)i/rate, phase=2*Math.PI*880*t;
            double env=(1-Math.Exp(-350*t))*Math.Exp(-15*t)*Math.Min(1,(count-i)/600.0);
            double wave = tone switch {
                2 => Math.Sin(2*Math.PI*(420*t+34*(1-Math.Exp(-18*t))))*Math.Exp(-7*t),
                3 => (Math.Sin(phase*1.35)+.32*Math.Sin(phase*3.48)) * Math.Exp(4*t),
                4 => Math.Sin(phase*.31)*Math.Exp(-19*t),
                5 => Math.Sin(phase*.67+1.6*Math.Sin(phase*.07))*Math.Min(1,t*42),
                _ => Math.Sin(phase)+.18*Math.Sin(2.03*phase)
            };
            w.Write((short)(6200*env*wave));
        }
        stream.Position=0;
        return stream;
    }

    sealed class TraySkin : Forms.ToolStripProfessionalRenderer
    {
        static readonly System.Drawing.Color Base=System.Drawing.Color.FromArgb(22,24,39);
        static readonly System.Drawing.Color Mint=System.Drawing.Color.FromArgb(112,210,255);
        public TraySkin() { RoundedEdges=false; }
        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e) => e.Graphics.Clear(Base);
        protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e) { }
        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e) {
            if(!e.Item.Selected) return;
            using var brush=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(43,54,78));
            e.Graphics.FillRectangle(brush,0,0,e.Item.Width,e.Item.Height);
            using var stripe=new System.Drawing.SolidBrush(Mint);
            e.Graphics.FillRectangle(stripe,0,0,3,e.Item.Height);
        }
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e) {
            e.TextColor=e.Item.Selected || e.Item is Forms.ToolStripLabel || e.Item is Forms.ToolStripMenuItem { Checked:true }
                ? Mint : System.Drawing.Color.WhiteSmoke;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e) {
            e.ArrowColor=Mint;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e) {
            using var brush=new System.Drawing.SolidBrush(Mint);
            e.Graphics.FillEllipse(brush,e.ImageRectangle.Left+4,e.ImageRectangle.Top+4,8,8);
        }
        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e) {
            using var pen=new System.Drawing.Pen(System.Drawing.Color.FromArgb(53,61,83));
            e.Graphics.DrawLine(pen,10,3,e.Item.Width-10,3);
        }
        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e) {
            using var pen=new System.Drawing.Pen(System.Drawing.Color.FromArgb(62,74,96));
            e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
        }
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
                  <Border Background='#303852' CornerRadius='7'><Path Data='M0 0 L4 4 L8 0' Stroke='#7CD7FF' StrokeThickness='1.5' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border>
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
            <Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='#74CCFF'/></Trigger>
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


    static void StyleAction(Button button,bool primary=false)
    {
        button.Background = Ink(primary ? "#74CCFF" : "#292E44");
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

    readonly Button listen = new Button { Content = "Disconnected    |    Connect notifications", Height = 36 };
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
        bool testing=args.Contains("--test");
        string key=testing ? "HaloNotify.Smoke" : "HaloNotify.Main";
        System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.SystemDefault;
        using var mutex = new System.Threading.Mutex(true,"Local\\"+key,out bool first);
        using var activate = new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\"+key+".Activate");
        if (!first) { activate.Set(); return 0; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var halo = new Halo(args.Contains("--test"));
        if (testing)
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
            using var image = new System.Drawing.Bitmap(360,108);
            using(var g=System.Drawing.Graphics.FromImage(image)) {
                g.Clear(System.Drawing.Color.Black);
                g.FillRectangle(System.Drawing.Brushes.White,180,0,180,108);
            }
            var blurred=(BitmapSource)BlurTile(image,true).ImageSource;
            var bytes=new byte[blurred.PixelWidth*blurred.PixelHeight*3];
            blurred.CopyPixels(bytes,blurred.PixelWidth*3,0);
            int center=blurred.PixelWidth/2*3;
            if (!(bytes[0]<bytes[center] && bytes[center]<bytes[center+15])) return 3;
            foreach(int n in new[]{0,2,3,4,5}) using(var wave=PingWave(n)) if(wave.Length<1000) return 6;
            halo.size.SelectedIndex = 2;
            halo.ShowCard("Test","Long notification",new string('W',160),null);
            return halo.popup.Width > 460 && halo.popup.ActualHeight > 108 ? 0 : 4;
        }
        using var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        using var tray = new Forms.NotifyIcon { Icon = appIcon, Text = "HaloNotify", Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip() };
        void Open() { halo.Show(); halo.WindowState = WindowState.Normal; halo.Activate(); }
        var registration=System.Threading.ThreadPool.RegisterWaitForSingleObject(activate,(_,__)=>halo.Dispatcher.BeginInvoke((Action)Open),null,-1,false);
        app.Exit += (_,__) => registration.Unregister(null);
        var skin = new TraySkin();
        tray.ContextMenuStrip.Renderer = skin;
        tray.ContextMenuStrip.Font = new System.Drawing.Font("Segoe UI",10);
        tray.ContextMenuStrip.Items.Add(new Forms.ToolStripLabel("HaloNotify") { Padding = new Forms.Padding(0,8,0,8) });
        tray.ContextMenuStrip.Items.Add(new Forms.ToolStripSeparator());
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
        var names = new[] { "Position","Theme","Animation","Width","Duration","Surface","Sound" };
        int index = 0;
        foreach (var box in halo.Options()) {
            var group = new Forms.ToolStripMenuItem(names[index++]);
            group.DropDown.Renderer = skin;
            menu.Add(group);
            for (int i=0;i<box.Items.Count;i++) {
                int choice = i;
                var item = new Forms.ToolStripMenuItem(box.Items[i].ToString());
                item.Click += (_,__) => { box.SelectedIndex = choice; if(!halo.IsVisible || (box!=halo.surface && box!=halo.sound)) halo.Preview(); };
                group.DropDownOpening += (_,__) => item.Checked = box.SelectedIndex == choice;
                group.DropDownItems.Add(item);
            }
        }
        menu.Add(new Forms.ToolStripSeparator());

        menu.Add("Check for updates",null,async (_,__) => { Open(); await halo.CheckUpdates(); });
        tray.ContextMenuStrip.Items.Add("Exit",null,(_,__) => app.Shutdown());
        foreach (Forms.ToolStripItem entry in menu)
            if (entry is Forms.ToolStripMenuItem) entry.Padding = new Forms.Padding(4,5,8,5);
        halo.Closing += (_,e) => { e.Cancel = true; halo.Hide(); };
        Open();
        return app.Run();
    }

    ComboBox[] Options() => new[] { position, theme, motion, size, duration, surface, sound };
    Halo(bool test)
    {
        silentTest = test;
        Title = "HaloNotify";
        using var logo = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        Icon = Imaging.CreateBitmapSourceFromHIcon(logo.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
        MinWidth = 390;
        Width = 490;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ink("#161827");
        Foreground = Brushes.White;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.MaxWidth = 512;
        panel.VerticalAlignment = VerticalAlignment.Center;
        var columns = new Grid {MaxWidth=1160, VerticalAlignment=VerticalAlignment.Center};
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
        columns.Children.Add(panel);
        var stage = new StackPanel { Width=518, Margin=new Thickness(22,0,36,0), VerticalAlignment=VerticalAlignment.Center, Visibility=Visibility.Collapsed };
        Grid.SetColumn(stage,1);
        columns.Children.Add(stage);
        Content = new ScrollViewer { Content = columns, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        SizeChanged += (_,__) => stage.Visibility = ActualWidth>=1060 ? Visibility.Visible : Visibility.Collapsed;
        MaxHeight = SystemParameters.WorkArea.Height;
        var brand=new StackPanel { Orientation=Orientation.Horizontal };
        brand.Children.Add(Ring(30));
        brand.Children.Add(new TextBlock { Text="HaloNotify",FontFamily=new FontFamily("Segoe UI Variable Display"),FontWeight=FontWeights.SemiBold, FontSize=26, Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center });
        panel.Children.Add(brand);
        panel.Children.Add(new TextBlock { Text = "NOTIFICATION STYLE", Foreground=Ink("#AABAD8"), Margin = new Thickness(0,20,0,10), FontSize = 11 });
        var group = new StackPanel();
        panel.Children.Add(new Border { Background = Ink("#202438"), CornerRadius = new CornerRadius(14), Padding = new Thickness(16,10,16,10), Child = group });
        var labels = new[] { "Position", "Theme", "Animation", "Width", "Duration", "Surface","Sound" };
        var boxes = Options();
        foreach (var box in boxes) StyleChoice(box);
        try {
            var values = File.ReadAllLines(settings);
            for (int i=0; i<Math.Min(values.Length,boxes.Length); i++)
                if (int.TryParse(values[i],out int n) && n>=0 && n<boxes[i].Items.Count) boxes[i].SelectedIndex=n;
        } catch (IOException) { }
        // Earlier versions did not read the desktop. Never carry that consent forward.
        if(!test && surface.SelectedIndex==1 && !File.Exists(GlassConsent)) surface.SelectedIndex=0;
        glassAllowed = !test && surface.SelectedIndex==1 && File.Exists(GlassConsent);
        BuildStage(stage);
        for (int i=0;i<boxes.Length;i++)
        {
            var row = new DockPanel { Margin = new Thickness(0,4,0,4) };
            FrameworkElement input = boxes[i]==theme ? ThemeSwitch() : boxes[i];
            DockPanel.SetDock(input,Dock.Right);
            row.Children.Add(input);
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
        var preview = new Button { Content = "Preview notification", Background = Ink("#78D6FF"), Height = 40, Margin = new Thickness(0,18,0,10) };
        preview.Click += (_,__) => Preview();
        if (!test) {
            surface.SelectionChanged += (_,__) => {
                if(surface.SelectedIndex==1) ChooseGlass();
                else glassAllowed=false;
                try {
                    if(glassAllowed) File.WriteAllText(GlassConsent,"v1");
                    else if(File.Exists(GlassConsent)) File.Delete(GlassConsent);
                } catch(IOException) { status.Text="Glass preference is temporary."; }
                if(IsVisible && surface.SelectedIndex==1) Preview();
            };
            sound.SelectionChanged += (_,__) => { if(IsVisible) PlayTone(); };
        }
        panel.Children.Add(preview);
        panel.Children.Add(listen);
        var remember = new CheckBox { Content="Reconnect when HaloNotify opens", Foreground=Ink("#C1CDE6"),
            Margin=new Thickness(4,10,0,2), IsChecked=!test && File.Exists(ReconnectPath) };
        remember.Cursor = System.Windows.Input.Cursors.Hand;
        remember.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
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
        panel.Children.Add(remember);
        remember.Click += (_,__) => {
            if (test) return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(settings));
                if (remember.IsChecked==true) File.WriteAllText(ReconnectPath,"on");
                else File.Delete(ReconnectPath);
            } catch (Exception) { remember.IsChecked=false; status.Text="Could not save reconnect preference."; }
        };
        if(!test) Loaded += (_,__) => {
            if(remember.IsChecked != true || timer.IsEnabled) return;
            try {
                if (UserNotificationListener.Current.GetAccessStatus()==UserNotificationListenerAccessStatus.Allowed)
                    listen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            } catch (Exception) { status.Text="Launch from Start to connect."; }
        };
        listen.Click += async (_,__) => {
            if (timer.IsEnabled) { Stop("Disconnected"); if(remember.IsChecked==true) { remember.IsChecked=false; try { File.Delete(ReconnectPath); } catch (Exception) { status.Text="Disconnected. Could not clear reconnect preference."; } } return; }
            listen.IsEnabled = false;
            try {
                var access = await UserNotificationListener.Current.RequestAccessAsync();
                if (access == UserNotificationListenerAccessStatus.Allowed) {
                    known = null;
                    timer.Start();
                    listen.Content = "Connected    |    Disconnect";
                    listen.Foreground=Ink("#7DE6CE");
                    status.Text = "Listening locally. Windows controls native banners.";
                    await Poll();
                } else status.Text = "Allow notification access in Windows privacy settings.";
            } catch (Exception) { Stop("Register the package and launch from Start to connect."); }
            finally { listen.IsEnabled = true; }
        };
        timer.Tick += async (_,__) => await Poll();
        var boot = new Button { Content = "Start at sign-in: Checking...", Height = 34, Margin = new Thickness(0,10,0,0) };
        boot.Click += async (_,__) => await StartupState(boot,true);
        if (!test) Activated += async (_,__) => {
            await StartupState(boot,false);
            if(timer.IsEnabled && !busy) await Poll();
        };
        else boot.Content = "Start at sign-in: Off   /   Enable";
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
        listen.Content = "Disconnected    |    Connect notifications";
        listen.Foreground=Brushes.White;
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
        bool glass = surface.SelectedIndex == 1 && glassAllowed && !SystemParameters.HighContrast;
        var window = new Window {
            Width = width, MinHeight = 108, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.None, AllowsTransparency = true,
            Background = Brushes.Transparent, ShowActivated = false, Topmost = true, ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize, Content = card, Top = area.Top+14,
            Left = position.SelectedIndex == 0 ? area.Left+(area.Width-width)/2 : area.Right-width-16
        };
        popup = window;
        var layout = new DockPanel();
        card.Child = layout;
        if (icon != null) layout.Children.Add(new Image { Width = 36, Height = 36, Source = icon });
        else layout.Children.Add(Ring(32));
        var copy = new StackPanel { Margin = new Thickness(14,0,0,0), VerticalAlignment = VerticalAlignment.Center };
        layout.Children.Add(copy);
        void Line(string value,int font,bool bold,string color) => copy.Children.Add(new TextBlock {
            Text = value.Replace('\n',' ').Replace('\r',' '), FontSize = font, Foreground = Ink(color),
            TextWrapping = auto ? TextWrapping.Wrap : TextWrapping.NoWrap,
            MaxHeight = auto ? font*4.3 : double.PositiveInfinity,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0,1,0,1)
        });
        Line(source,12,true,dark ? "#74CCFF" : "#007F79");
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
        window.Cursor=System.Windows.Input.Cursors.Hand;
        window.MouseLeftButtonUp += (_,__) => window.Close();
        if (glass) {
            try {
                card.Background=Backdrop(window,card,dark);
                card.BorderBrush=Ink("#92C5DDFF");
            } catch (Exception) { status.Text="Background unavailable. Using Translucent."; }
        }
        var normal=card.BorderBrush;
        var closeHint = new TextBlock { Text="\u00D7", FontSize=20, Foreground=Ink(dark?"#E8F1FF":"#315291"),
            HorizontalAlignment=HorizontalAlignment.Right, VerticalAlignment=VerticalAlignment.Top, Margin=new Thickness(0,-8,-6,0),
            Visibility=Visibility.Hidden, IsHitTestVisible=false };
        var layer=new Grid();
        card.Child=layer;
        layer.Children.Add(layout);
        layer.Children.Add(closeHint);
        window.MouseEnter += (_,__) => {
            timeout.Stop();
            closeHint.Visibility=Visibility.Visible;
            card.BorderBrush=Blue();
            card.BorderThickness=new Thickness(2);
            card.Padding=new Thickness(17,11,17,11);
        };
        window.MouseLeave += (_,__) => {
            closeHint.Visibility=Visibility.Hidden;
            card.BorderBrush=normal;
            card.BorderThickness=new Thickness(1);
            card.Padding=new Thickness(18,12,18,12);
            if(window.IsVisible) timeout.Start();
        };
        window.Show();
        PlayTone();
        if (style!=2) Animate(true);
        if(!window.IsMouseOver) timeout.Start();
    }
}
