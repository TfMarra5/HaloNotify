using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

partial class Halo
{
    const string DemoTitle = "Your workspace is ready";
    const string DemoBody = "Click this banner to dismiss it.";
    int Motion => SystemParameters.ClientAreaAnimation ? motion.SelectedIndex : 2;
    int Lifetime => new[] { 3, 5, 8 }[duration.SelectedIndex];

    // Windows logos can have a large transparent safe area around the glyph.
    static BitmapSource? TrimLogo(BitmapSource icon)
    {
        int w = icon.PixelWidth, h = icon.PixelHeight;
        if (w > 1024 || h > 1024)
            return icon;
        var pixels = new byte[w * h * 4];
        new FormatConvertedBitmap(icon, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, w * 4, 0);
        int left = w, top = h, right = -1, bottom = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (pixels[(y * w + x) * 4 + 3] < 32)
                    continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        if (right < 0)
            return null;
        return new CroppedBitmap(icon, new Int32Rect(left, top, right - left + 1, bottom - top + 1));
    }

    sealed class BannerView : Border
    {
        readonly ScaleTransform scale = new ScaleTransform();
        public readonly ScaleTransform Remaining = new ScaleTransform();
        public readonly TextBlock CloseHint = new TextBlock
        {
            Text = "\u00D7",
            FontSize = 20,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -8, -6, 0),
            Visibility = Visibility.Hidden,
            IsHitTestVisible = false
        };

        public BannerView(Halo owner, double maxWidth, string source, string title,
                          string body, ImageSource? icon, DateTimeOffset when)
        {
            bool dark = owner.Dark;
            bool wrap = owner.size.SelectedIndex == 2;
            if (owner.Private)
            {
                title = "New notification";
                body = "";
            }
            string header = source + "   " + when.ToLocalTime().ToString("HH:mm");
            double width = owner.size.SelectedIndex == 1 ? 460 : 356;
            if (wrap)
            {
                double longest = Math.Max(MeasureLine(header, 12, true),
                    Math.Max(MeasureLine(title, 16, true), MeasureLine(body, 13, false)));
                width = Math.Max(356, Math.Min(620, Math.Ceiling(longest) + 100));
            }

            Width = Math.Min(width, maxWidth);
            MinHeight = 108;
            TextBlock.SetFontFamily(this, new FontFamily("Segoe UI"));
            Background = Ink(dark ? "#F0151722" : "#F0FAFAFF");
            CornerRadius = new CornerRadius(26);
            BorderBrush = Ink(dark ? "#7687A7" : "#8292AB");
            BorderThickness = new Thickness(1);
            Padding = new Thickness(18, 12, 18, 12);
            RenderTransform = scale;
            RenderTransformOrigin = new Point(.5, 0);
            var layout = new DockPanel();
            if (icon == null)
                layout.Children.Add(Ring(42));
            else
            {
                var image = new Image { Width = 44, Height = 44, Source = icon, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                layout.Children.Add(image);
            }
            var copy = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            layout.Children.Add(copy);
            void Line(string value, int font, bool bold, string color) => copy.Children.Add(new TextBlock
            {
                Text = value.Replace('\n', ' ').Replace('\r', ' '),
                FontSize = font,
                Foreground = Ink(color),
                TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
                MaxHeight = wrap ? font * 4.3 : double.PositiveInfinity,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 0, 1)
            });
            Line(header, 12, true, dark ? "#93E5FF" : "#004C58");
            Line(title, 16, true, dark ? "#FFFFFF" : "#0B1224");
            if (body.Length > 0)
                Line(body, 13, false, dark ? "#E3EBF9" : "#263348");
            CloseHint.Foreground = Ink(dark ? "#E8F1FF" : "#274679");
            var layer = new Grid();
            layer.Children.Add(layout);
            layer.Children.Add(CloseHint);
            layer.Children.Add(new Border
            {
                Background = Blue(),
                Height = 2,
                CornerRadius = new CornerRadius(1),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(9, 0, 9, -7),
                RenderTransform = Remaining,
                IsHitTestVisible = false
            });
            Child = layer;
        }

        public void SetGlass(ImageBrush texture, bool dark)
        {
            Background = texture;
            BorderBrush = Ink(dark ? "#B3CDE6FF" : "#C4536D95");
        }

        public void Animate(int style, bool enter, Action? finished = null)
        {
            if (style == 2)
            {
                finished?.Invoke();
                return;
            }
            double from = enter ? 0 : 1, to = 1 - from;
            var fade = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(enter ? 240 : 160));
            if (finished != null)
                fade.Completed += (_, __) => finished();
            BeginAnimation(OpacityProperty, fade);
            if (style != 0)
                return;
            var grow = new DoubleAnimation(.72 + .28 * from, .72 + .28 * to, fade.Duration)
            {
                EasingFunction = new CubicEase()
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        }
    }
}
