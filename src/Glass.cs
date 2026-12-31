using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;

partial class Halo
{
    // Only the opt-in still-glass mode reads pixels. Never persist or send a frame.
    bool glassAllowed;
    void ChooseGlass()
    {
        if (surface.SelectedIndex != 1 || glassAllowed || silentTest)
            return;
        glassAllowed = MessageBox.Show(
            "Blur a still image of the area behind each banner? HaloNotify reads only that rectangle when the banner opens. The image stays in memory and is never saved or sent. The blur does not follow moving content. Switch to Translucent to stop.",
            "Frosted glass", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
        if (!glassAllowed)
            surface.SelectedIndex = 0;
    }

    static ImageBrush BlurTile(Drawing.Bitmap source, bool dark)
    {
        // Area average to a small texture, then smooth nearby cells before upsampling.
        int w = Math.Max(2, source.Width / 8), h = Math.Max(2, source.Height / 8);
        using var small = new Drawing.Bitmap(w, h);
        using (var g = Drawing.Graphics.FromImage(small))
        {
            g.InterpolationMode = Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(source, 0, 0, w, h);
        }
        var rgb = new byte[w * h * 3];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var c = small.GetPixel(x, y);
            int i = (y * w + x) * 3;
            rgb[i] = c.R;
            rgb[i + 1] = c.G;
            rgb[i + 2] = c.B;
        }
        var next = new byte[rgb.Length];
        for (int pass = 0; pass < 6; pass++)
        {
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            for (int c = 0; c < 3; c++)
            {
                int i = (y * w + x) * 3 + c;
                int before = pass % 2 == 0 ? (x > 0 ? 3 : 0) : (y > 0 ? 3 * w : 0);
                int after = pass % 2 == 0 ? (x + 1 < w ? 3 : 0) : (y + 1 < h ? 3 * w : 0);
                next[i] = (byte)((rgb[i - before] + 2 * rgb[i] + rgb[i + after] + 2) / 4);
            }
            var swap = rgb;
            rgb = next;
            next = swap;
        }
        // Preserve hue, compress very bright or very dark regions for legible text.
        // A soft highlight keeps the glass edge visible on flat desktop backgrounds.
        int[] tint = dark ? new[] { 15, 25, 45 } : new[] { 245, 249, 255 };
        for (int i = 0; i < rgb.Length; i += 3)
        {
            double luma = (.21 * rgb[i] + .72 * rgb[i + 1] + .07 * rgb[i + 2]) / 255;
            double mix = dark ? .61 - .35 * luma : .18 + .38 * luma;
            // Cool edge reflections give pale glass definition even over neutral apps.
            double u = (i / 3 % w) / (double)(w - 1);
            double v = (i / 3 / w) / (double)(h - 1);
            double reflection = (1 - luma) * (.5 + .5 * Math.Cos(Math.PI * (u + .24 * v)));
            double sheen = Math.Exp(-5.0 * (i / (3 * w)) / h) * (dark ? 18 : 13);
            for (int c = 0; c < 3; c++)
            {
                double value = mix * rgb[i + c] + (1 - mix) * tint[c] + sheen;
                if (!dark) {
                    if (c == 0) value += 9 - 18 * reflection;
                    if (c == 1) value += 14 * reflection - 4;
                    if (c == 2) value += 22;
                    value += 5 * (1 - v);
                }
                rgb[i + c] = (byte)Math.Min(255, value);
            }
        }
        var texture = BitmapSource.Create(w, h, 96, 96, PixelFormats.Rgb24, null, rgb, w * 3);
        texture.Freeze();
        return new ImageBrush(texture) { Stretch = Stretch.Fill };
    }


    // A GDI desktop copy does not guarantee a meaningful alpha channel.
    // Use 24-bit RGB so downsampling cannot turn valid pixels into transparent black.
    ImageBrush Backdrop(BannerView card)
    {
        var start = card.PointToScreen(new Point(0, 0));
        var end = card.PointToScreen(new Point(card.ActualWidth, card.ActualHeight));
        int x = (int)Math.Round(start.X), y = (int)Math.Round(start.Y);
        int width = (int)Math.Round(end.X) - x, height = (int)Math.Round(end.Y) - y;
        using var buffer = new Drawing.Bitmap(width, height, Drawing.Imaging.PixelFormat.Format24bppRgb);
        using (var graphics = Drawing.Graphics.FromImage(buffer))
            graphics.CopyFromScreen(x, y, 0, 0, buffer.Size);
        return BlurTile(buffer, Dark);
    }
}
