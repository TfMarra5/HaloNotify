using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;

partial class Halo
{
    const int StageWidth = 598, StageHeight = 404;
    Action? replayStage;
    Border? previewFrame;

    // The preview and documentation always use generated art, never desktop pixels.
    static BitmapSource StageArt()
    {
        var art = new DrawingVisual();
        using (var dc = art.RenderOpen())
        {
            var sky = new LinearGradientBrush(Ink("#14244A").Color, Ink("#426DD9").Color, 55);
            sky.GradientStops.Add(new GradientStop(Ink("#176880").Color, .58));
            dc.DrawRectangle(sky, null, new Rect(0, 0, StageWidth, StageHeight));
            dc.DrawEllipse(Ink("#BA76D3FF"), null, new Point(106, 74), 63, 63);
            dc.DrawEllipse(Ink("#D05E41C8"), null, new Point(429, 128), 101, 101);
            for (int i = 1; i <= 5; i++)
                dc.DrawEllipse(null, new Pen(Ink("#6668ECFF"), 2), new Point(332, 205), 40 + i * 28, 40 + i * 28);
        }
        var artwork = new RenderTargetBitmap(StageWidth, StageHeight, 96, 96, PixelFormats.Pbgra32);
        artwork.Render(art);
        artwork.Freeze();
        return artwork;
    }

    static ImageBrush PreviewGlass(BitmapSource artwork, Int32Rect region, bool dark)
    {
        var crop = new CroppedBitmap(artwork, region);
        using var tile = new Drawing.Bitmap(region.Width, region.Height, Drawing.Imaging.PixelFormat.Format32bppPArgb);
        var bits = tile.LockBits(new Drawing.Rectangle(0, 0, region.Width, region.Height),
            Drawing.Imaging.ImageLockMode.WriteOnly, tile.PixelFormat);
        try
        {
            crop.CopyPixels(Int32Rect.Empty, bits.Scan0, bits.Stride * region.Height, bits.Stride);
        }
        finally { tile.UnlockBits(bits); }
        return BlurTile(tile, dark);
    }

    void BuildStage(StackPanel stage, bool previewOnly = false)
    {
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var play = new Button { Content = "Replay", Width = 78, Height = 28, FontSize = 13 };
        StyleAction(play);
        DockPanel.SetDock(play, Dock.Right);
        heading.Children.Add(play);
        heading.Children.Add(new TextBlock { Text = "PREVIEW", VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Foreground = Ink("#BDCEED") });
        heading.Children.Add(new TextBlock
        {
            Text = "Hover to replay", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,14,0),
            FontSize = 12,
            Foreground = Ink("#BDCEED"),
            HorizontalAlignment = HorizontalAlignment.Right
        });
        stage.Children.Add(heading);
        var canvas = new Grid { Background = Brushes.Transparent, Height = StageHeight, Width = StageWidth, ClipToBounds = true };
        var artwork = StageArt();
        previewFrame = new Border
        {
            Background = new ImageBrush(artwork),
            CornerRadius = new CornerRadius(26),
            Child = canvas,
            BorderBrush = Ink("#A6C6F2"),
            BorderThickness = new Thickness(2)
        };
        stage.Children.Add(previewFrame);
        var summary = new TextBlock
        {
            FontSize = 14,
            Foreground = Ink("#C1CDE6"),
            Margin = new Thickness(0, 16, 0, 0),
            TextWrapping = TextWrapping.Wrap
        };
        stage.Children.Add(summary);

        BannerView Render()
        {
            var card = new BannerView(this, StageWidth - 32, "HaloNotify", DemoTitle, DemoBody, null, silentTest ? DemoTime : DateTimeOffset.Now);
            bool centered = position.SelectedIndex == 0;
            card.HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Right;
            card.VerticalAlignment = VerticalAlignment.Top;
            card.Margin = new Thickness(16, 24, 16, 0);
            if (surface.SelectedIndex == 1 && !SystemParameters.HighContrast)
            {
                int w = (int)card.Width;
                int left = centered ? (StageWidth - w) / 2 : StageWidth - w - 16;
                card.SetGlass(PreviewGlass(artwork, new Int32Rect(left, 24, w, 108), Dark), Dark);
            }
            card.Cursor = System.Windows.Input.Cursors.Hand;
            card.MouseLeftButtonUp += (_, __) => {
                if (previewOnly) replayStage?.Invoke();
                else Preview();
            };
            canvas.Children.Clear();
            canvas.Children.Add(card);
            summary.Text = string.Join("   /   ", position.SelectedItem, motion.SelectedItem, duration.SelectedItem,
                surface.SelectedItem, sound.SelectedItem);
            return card;
        }

        void Replay()
        {
            var current = Render();
            int style = Motion;
            current.Animate(style, true);
            var countdown = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(Lifetime));
            countdown.Completed += (_, __) =>
            {
                if (current.Parent != canvas)
                    return;
                current.Animate(style, false, () => { if (current.Parent == canvas) Render(); });
            };
            current.Remaining.BeginAnimation(ScaleTransform.ScaleXProperty, countdown);
        }

        foreach (var option in Options())
            option.SelectionChanged += (_, __) => Render();
        play.Click += (_, __) => Replay();
        previewFrame.MouseEnter += (_, __) => {
            previewFrame.BorderBrush = Blue();
            Replay();
        };
        previewFrame.MouseLeave += (_, __) => previewFrame.BorderBrush = Ink("#A6C6F2");
        previewFrame.IsVisibleChanged += (_, __) => Render();
        replayStage = Replay;
        refreshStage = () => Render();
        Render();
    }
}
