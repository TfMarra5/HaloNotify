using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

partial class Halo
{
    void Preview()
    {
        if (showingLive || queue.Count > 0)
            return;
        ShowCard("HaloNotify", DemoTitle, DemoBody, null);
    }

    void ShowCard(string source, string title, string body, ImageSource? icon, Notice? notice = null)
    {
        popup?.Close();
        showingLive = notice != null;
        bool deliveryTest = notice?.TestTitle != null;
        var area = MonitorArea(deliveryTest);
        var card = new BannerView(this, area.Width - 32, source, title, body, icon, notice?.When ?? DateTimeOffset.Now);
        double width = card.Width;
        bool glass = surface.SelectedIndex == 1 && glassAllowed && !SystemParameters.HighContrast;
        var window = new Window
        {
            Width = width,
            MinHeight = 108,
            SizeToContent = SizeToContent.Height,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowActivated = false,
            Opacity = silentTest ? 0 : 1,
            Topmost = true,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize,
            Content = card,
            Top = area.Top + 14,
            Left = position.SelectedIndex == 0 ? area.Left + (area.Width - width) / 2 : area.Right - width - 16
        };
        popup = window;
        double lifetime = Lifetime;
        var elapsed = new System.Diagnostics.Stopwatch();
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        bool exiting = false;
        int style = Motion;
        timeout.Tick += (_, __) =>
        {
            card.Remaining.ScaleX = Math.Max(0, 1 - elapsed.Elapsed.TotalSeconds / lifetime);
            if (card.Remaining.ScaleX > 0)
                return;
            exiting = true;
            timeout.Stop();
            card.Animate(style, false, () => { if (window.IsVisible) window.Close(); });
        };
        window.Closed += (_, __) =>
        {
            timeout.Stop();
            if (popup == window)
            {
                popup = null;
                showingLive = false;
                if (!silentTest && !Dispatcher.HasShutdownStarted)
                    Dispatcher.BeginInvoke((Action)Next);
            }
        };
        window.Cursor = System.Windows.Input.Cursors.Hand;
        window.MouseRightButtonUp += (_, __) => window.Close();
        var normal = card.BorderBrush;
        // Wait for WPF to arrange the final card on its actual monitor. Keep the
        // overlay invisible until the backing pixels have been sampled.
        card.Opacity = 0;
        window.Loaded += (_, __) =>
        {
            if (glass)
            {
                try
                {
                    card.SetGlass(Backdrop(card), Dark);
                    normal = card.BorderBrush;
                }
                catch (Exception ex)
                {
                    status.Text = "Glass unavailable (" + ex.Message + "). Using Translucent.";
                }
            }
            card.Opacity = 1;
            card.Animate(style, true);
            if (!window.IsMouseOver)
            {
                elapsed.Start();
                timeout.Start();
            }
        };
        window.MouseLeftButtonUp += (_, e) =>
        {
            var point = e.GetPosition(window);
            bool dismiss = point.X > window.ActualWidth - 38 && point.Y < 38;
            window.Close();
            if (!dismiss && notice != null)
                OpenSource(notice.App);
        };
        window.MouseEnter += (_, __) =>
        {
            elapsed.Stop();
            timeout.Stop();
            card.CloseHint.Visibility = Visibility.Visible;
            card.BorderBrush = Blue();
            card.BorderThickness = new Thickness(2);
            card.Padding = new Thickness(17, 11, 17, 11);
        };
        window.MouseLeave += (_, __) =>
        {
            card.CloseHint.Visibility = Visibility.Hidden;
            card.BorderBrush = normal;
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(18, 12, 18, 12);
            if (window.IsVisible && !exiting)
            {
                elapsed.Start();
                timeout.Start();
            }
        };
        window.Show();
        if (deliveryTest)
            EndDeliveryCheck("Test passed. HaloNotify received the Windows notification and opened its banner.");
        else
            PlayTone();
    }
}
