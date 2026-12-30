using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Threading.Tasks;
using Windows.ApplicationModel;

using Drawing = System.Drawing;

partial class Halo
{
    static LinearGradientBrush Blue() => new LinearGradientBrush(Ink("#70E1FF").Color,Ink("#4263FF").Color,60);
    static Border Ring(double diameter) => new Border {
        Height=diameter, Width=diameter, CornerRadius=new CornerRadius(diameter/2),
        BorderBrush=Blue(), BorderThickness=new Thickness(diameter*.135), VerticalAlignment=VerticalAlignment.Center
    };

    FrameworkElement ThemeSwitch()
    {
        var row = new ThemeGrid();
        var auto = new Button { Content = "Auto" };
        var light = new Button { Content = "\u263C  Light" };
        var dark = new Button { Content = "\u263E  Dark" };
        void Paint() {
            foreach(var b in new[]{light,dark,auto}) {
                bool active = theme.SelectedIndex == (b == auto ? 2 : b == light ? 1 : 0);
                b.Background = Ink(active ? "#395A99" : "#222B44");
                b.Foreground = Ink(active ? "#FFFFFF" : "#B8C6E3");
            }
        }
        foreach(var b in new[]{light,dark,auto}) {
            StyleAction(b);
            b.Click += (_,__) => theme.SelectedIndex = b == auto ? 2 : b == light ? 1 : 0;
            row.Children.Add(b);
        }
        theme.SelectionChanged += (_,__) => Paint();
        Paint();
        return row;
    }
    class ThemeGrid : System.Windows.Controls.Primitives.UniformGrid {
        public ThemeGrid() { Columns=3; Width=198; Height=32; }
    }

    async Task StartupState(CheckBox button, bool change)
    {
        if (!button.IsEnabled) return;
        button.IsEnabled = false;
        try {
            var task = await StartupTask.GetAsync("HaloStartup");
            if (change) {
                if (task.State == StartupTaskState.Enabled) task.Disable();
                else if (task.State == StartupTaskState.Disabled) await task.RequestEnableAsync();
                else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:startupapps") {UseShellExecute=true});
            }
            button.IsChecked = task.State==StartupTaskState.Enabled || task.State==StartupTaskState.EnabledByPolicy;
            button.Content = task.State switch {
                StartupTaskState.Enabled => "Start at sign-in",
                StartupTaskState.Disabled => "Start at sign-in",
                _ => "Start at sign-in (managed)"
            };
        } catch (Exception) { button.IsChecked=false; button.Content = "Startup unavailable"; }
        finally { button.IsEnabled=true; }
    }

    // Only the opt-in still-glass mode reads pixels. Never persist or send a frame.
    bool glassAllowed;
    void ChooseGlass()
    {
        if(surface.SelectedIndex != 1 || glassAllowed || silentTest) return;
        glassAllowed = MessageBox.Show(
            "Blur a still image of the area behind each banner? HaloNotify reads only that rectangle when the banner opens. The image stays in memory and is never saved or sent. The blur does not follow moving content. Switch to Translucent to stop.",
            "Frosted glass", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)==MessageBoxResult.Yes;
        if(!glassAllowed) surface.SelectedIndex=0;
    }

    static ImageBrush BlurTile(Drawing.Bitmap source,bool dark)
    {
        // Area average to a small texture, then smooth nearby cells before upsampling.
        int w=Math.Max(2,source.Width/8), h=Math.Max(2,source.Height/8);
        using var small=new Drawing.Bitmap(w,h);
        using(var g=Drawing.Graphics.FromImage(small)) {
            g.InterpolationMode=Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(source,0,0,w,h);
        }
        var rgb=new byte[w*h*3];
        for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
            var c=small.GetPixel(x,y);
            int i=(y*w+x)*3;
            rgb[i]=c.R; rgb[i+1]=c.G; rgb[i+2]=c.B;
        }
        var next=new byte[rgb.Length];
        for(int pass=0;pass<6;pass++) {
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) for(int c=0;c<3;c++) {
                int i=(y*w+x)*3+c;
                int before=pass%2==0 ? (x>0?3:0) : (y>0?3*w:0);
                int after=pass%2==0 ? (x+1<w?3:0) : (y+1<h?3*w:0);
                next[i]=(byte)((rgb[i-before]+2*rgb[i]+rgb[i+after]+2)/4);
            }
            var swap=rgb; rgb=next; next=swap;
        }
        int[] tint=dark ? new[]{13,21,36} : new[]{238,246,255};
        for(int i=0;i<rgb.Length;i++) rgb[i]=(byte)(.39*rgb[i]+.61*tint[i%3]);
        var texture=BitmapSource.Create(w,h,96,96,PixelFormats.Rgb24,null,rgb,w*3);
        texture.Freeze();
        return new ImageBrush(texture) {Stretch=Stretch.Fill};
    }

    static ImageBrush Backdrop(Window window, Border card, bool dark)
    {
        card.Measure(new Size(window.Width,double.PositiveInfinity));
        double dpi=VisualTreeHelper.GetDpi(window).DpiScaleX;
        int w=(int)Math.Round(window.Width*dpi);
        int h=(int)Math.Round(Math.Max(window.MinHeight,card.DesiredSize.Height)*dpi);
        using var source=new Drawing.Bitmap(w,h);
        using(var g=Drawing.Graphics.FromImage(source))
            g.CopyFromScreen((int)Math.Round(window.Left*dpi),(int)Math.Round(window.Top*dpi),0,0,source.Size);
        return BlurTile(source,dark);
    }

    string ReconnectPath => Path.Combine(Path.GetDirectoryName(settings),"reconnect");
    string GlassConsent => Path.Combine(Path.GetDirectoryName(settings),"glass-opt-in-v1");
    void BuildStage(StackPanel stage)
    {
        stage.Children.Add(new TextBlock {Text="PREVIEW",FontSize=12,Foreground=Ink("#AABAD8"),Margin=new Thickness(0,0,0,14)});
        var canvas = new Grid { Height=358, ClipToBounds=true };
        var backdrop = new LinearGradientBrush(Ink("#14244A").Color,Ink("#426DD9").Color,55);
        backdrop.GradientStops.Add(new GradientStop(Ink("#176880").Color,.58));
        // Render only the built-in illustration. No desktop access for the inline preview.
        var art=new DrawingVisual();
        using(var dc=art.RenderOpen()) {
            dc.DrawRectangle(backdrop,null,new Rect(0,0,518,358));
            dc.DrawEllipse(Ink("#9076D3FF"),null,new Point(95,65),55,55);
            dc.DrawEllipse(Ink("#884A3CAF"),null,new Point(394,124),89,89);
            for(int i=1;i<=5;i++)
                dc.DrawEllipse(null,new Pen(Ink("#4868ECFF"),2),new Point(307,179),36+i*25,36+i*25);
        }
        var artwork=new RenderTargetBitmap(518,358,96,96,PixelFormats.Pbgra32);
        artwork.Render(art);
        artwork.Freeze();
        var frame=new Border { Background=new ImageBrush(artwork), CornerRadius=new CornerRadius(26), Child=canvas };
        stage.Children.Add(frame);
        var card=new Border { Height=108,Padding=new Thickness(18),CornerRadius=new CornerRadius(24), VerticalAlignment=VerticalAlignment.Top, Margin=new Thickness(16,24,16,0) };
        var row=new DockPanel();
        row.Children.Add(Ring(32));
        var copy=new StackPanel { Margin=new Thickness(14,0,0,0) };
        var app=new TextBlock {Text="HaloNotify",FontSize=12,FontWeight=FontWeights.SemiBold};
        var title=new TextBlock {Text="Your workspace is ready",FontSize=16,FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,3,0,3)};
        var detail=new TextBlock {Text="Click to try a notification.",FontSize=13};
        copy.Children.Add(app); copy.Children.Add(title); copy.Children.Add(detail);
        row.Children.Add(copy); card.Child=row; canvas.Children.Add(card);
        card.Cursor=System.Windows.Input.Cursors.Hand;
        card.MouseLeftButtonUp += (_,__) => Preview();
        var summary=new TextBlock { FontSize=14,Foreground=Ink("#C1CDE6"),Margin=new Thickness(0,16,0,0),TextWrapping=TextWrapping.Wrap };
        stage.Children.Add(summary);
        void Refresh() {
            bool dark=Dark;
            title.Text=Private ? "New notification" : "Your workspace is ready";
            detail.Text=Private ? "Content hidden" : "Click to try a notification.";
            card.HorizontalAlignment=position.SelectedIndex==0?HorizontalAlignment.Center:HorizontalAlignment.Right;
            card.Width=size.SelectedIndex==1 ? 460:356;
            card.Background=Ink(dark?"#F0151722":"#F9FAFAFF");
            if(surface.SelectedIndex==1 && !SystemParameters.HighContrast) {
                int w=(int)card.Width;
                int left=position.SelectedIndex==0 ? (518-w)/2 : 518-w-16;
                var crop=new CroppedBitmap(artwork,new Int32Rect(left,24,w,108));
                using var tile=new Drawing.Bitmap(w,108,Drawing.Imaging.PixelFormat.Format32bppPArgb);
                var bits=tile.LockBits(new Drawing.Rectangle(0,0,w,108),Drawing.Imaging.ImageLockMode.WriteOnly,tile.PixelFormat);
                try { crop.CopyPixels(Int32Rect.Empty,bits.Scan0,bits.Stride*108,bits.Stride); }
                finally { tile.UnlockBits(bits); }
                card.Background=BlurTile(tile,dark);
                card.BorderBrush=Ink("#90C5DDFF");
                card.BorderThickness=new Thickness(1);
            } else card.BorderThickness=new Thickness(0);
            app.Foreground=Ink(dark?"#7CD7FF":"#185C99");
            title.Foreground=Ink(dark?"#FFFFFF":"#141727");
            detail.Foreground=Ink(dark?"#CED1E0":"#42485A");
            summary.Text=string.Join("   /   ",new[]{position.SelectedItem.ToString(),motion.SelectedItem.ToString(),duration.SelectedItem.ToString(),sound.SelectedItem.ToString()});
        }
        foreach(var option in Options()) option.SelectionChanged += (_,__) => Refresh();
        refreshStage=Refresh;
        Refresh();
    }
}
