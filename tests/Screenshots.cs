using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Deterministic UI fixtures. No notification access or desktop capture.
partial class Halo
{
    static int Screenshots(Halo halo)
    {
        void Save(FrameworkElement view, string name)
        {
            view.UpdateLayout();
            int width = (int)Math.Ceiling(view.ActualWidth);
            int height = (int)Math.Ceiling(view.ActualHeight);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                var bounds = new Rect(0, 0, width, height);
                if (name == "wide" || name == "settings")
                    dc.DrawRectangle(Ink("#161827"), null, bounds);
                var brush = new VisualBrush(view) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds };
                if (view == halo.previewFrame) brush = new VisualBrush(view);
                dc.DrawRectangle(brush, null, bounds);
            }
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            Directory.CreateDirectory("docs/screenshots");
            using var file = File.Create("docs/screenshots/" + name + ".png");
            encoder.Save(file);
        }

        halo.duration.SelectedIndex = 1;
        halo.surface.SelectedIndex = 1;
        halo.Width = 1190;
        halo.MaxHeight = 1200;
        halo.Opacity = 0;
        halo.Show();
        halo.UpdateLayout();
        var content = (FrameworkElement)halo.Content;
        Save(content, "wide");
        foreach (bool dark in new[] { true, false })
        {
            halo.theme.SelectedIndex = dark ? 0 : 1;
            halo.size.SelectedIndex = dark ? 0 : 1;
            Save(halo.previewFrame!, dark ? "glass-dark" : "glass-light");
            var card = new BannerView(halo, 620, "HaloNotify", DemoTitle, DemoBody, null, DemoTime);
            var frame = new Border { Background = Ink("#161827"), Padding = new Thickness(10), Child = card };
            frame.Measure(new Size(650, 150));
            frame.Arrange(new Rect(frame.DesiredSize));
            Save(frame, dark ? "midnight" : "pearl");
        }
        halo.theme.SelectedIndex = halo.size.SelectedIndex = halo.surface.SelectedIndex = 0;
        var narrow = new Halo(true) { Width = 514, MaxHeight = 1600, Opacity = 0 };
        narrow.duration.SelectedIndex = 1;
        narrow.Show();
        narrow.UpdateLayout();
        Save((FrameworkElement)narrow.Content, "settings");
        return 0;
    }

    static DateTimeOffset DemoTime => new DateTimeOffset(new DateTime(2026, 1, 1, 9, 41, 0, DateTimeKind.Local));
}
