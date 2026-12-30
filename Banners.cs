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

partial class Halo
{
    void Preview() { if(showingLive || queue.Count>0) return; ShowCard("HaloNotify","Your workspace is ready","Click this banner to dismiss it.",null); }

    void ShowCard(string source,string title,string body,ImageSource? icon, Notice? notice=null)
    {
        popup?.Close();
        showingLive=notice!=null;
        if(Private) { title="New notification"; body=""; }
        var area = MonitorArea();
        bool dark = Dark;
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
        Line(source + "   " + (notice?.When ?? DateTimeOffset.Now).ToLocalTime().ToString("HH:mm"),12,true,dark ? "#74CCFF" : "#007F79");
        Line(title,16,true,dark ? "#FFFFFF" : "#141727");
        if (body.Length>0) Line(body,13,false,dark ? "#CED1E0" : "#42485A");
        double lifetime=new[]{3,5,8}[duration.SelectedIndex];
        var elapsed=new System.Diagnostics.Stopwatch();
        var timeout=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(50) };
        var remaining=new ScaleTransform(1,1);
        bool exiting=false;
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
        timeout.Tick += (_,__) => {
            remaining.ScaleX=Math.Max(0,1-elapsed.Elapsed.TotalSeconds/lifetime);
            if(remaining.ScaleX>0) return;
            exiting=true;
            timeout.Stop();
            if(style==2) window.Close(); else Animate(false);
        };
        window.Closed += (_,__) => { timeout.Stop(); if (popup==window) {
            popup=null; showingLive=false;
            if(!silentTest && !Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke((Action)Next);
        } };
        window.Cursor=System.Windows.Input.Cursors.Hand;
        window.MouseRightButtonUp += (_,__) => window.Close();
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
        layer.Children.Add(new Border { Background=Blue(),Height=2,CornerRadius=new CornerRadius(1),
            VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(9,0,9,-7),RenderTransform=remaining,IsHitTestVisible=false });
        window.MouseLeftButtonUp += (_,e) => {
            var point=e.GetPosition(window);
            bool dismiss=point.X>window.ActualWidth-38 && point.Y<38;
            window.Close();
            if(!dismiss && notice!=null) OpenSource(notice.App);
        };
        window.MouseEnter += (_,__) => {
            elapsed.Stop();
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
            if(window.IsVisible && !exiting) { elapsed.Start(); timeout.Start(); }
        };
        window.Show();
        PlayTone();
        if (style!=2) Animate(true);
        if(!window.IsMouseOver) { elapsed.Start(); timeout.Start(); }
    }
}
