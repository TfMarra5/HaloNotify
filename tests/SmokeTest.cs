using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Halo
{
    static int SmokeTest(Halo halo)
    {
        int reliability = ReliabilityChecks();
        if (reliability != 0) return reliability;
        if (!CheckRelease())
            return 12;
        if (!CheckLogo())
            return 13;
        if (!CheckPreviewAudio())
            return 41;
        if (!halo.CheckPreview())
            return 14;
        using var fixture = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<Identity xmlns='http://schemas.microsoft.com/appx/manifest/foundation/windows10' Name='TfMarra5.HaloNotify' Version='0.10.0.0'/>"));
        if (ReadVersion(fixture) <= new Version(0, 9, 0, 0))
            return 5;
        halo.Restore(new[] { "1", "0", "2", "1", "1", "0", "1" });
        if (halo.position.SelectedIndex != 1 || halo.sound.SelectedIndex != 1)
            return 7;
        halo.Restore(new[] { "sound=Crystal", "theme=Light", "width=Automatic" });
        if (halo.theme.SelectedIndex != 1 || halo.sound.SelectedIndex != 3 || halo.size.SelectedIndex != 2)
            return 8;
        foreach (var box in halo.Options())
            box.SelectedIndex = 0;
        halo.Preview();
        halo.position.SelectedIndex = halo.theme.SelectedIndex = halo.size.SelectedIndex = 1;
        halo.motion.SelectedIndex = 2;
        halo.surface.SelectedIndex = 1;
        halo.Preview();
        if (halo.popup?.IsVisible != true)
            return 2;
        using var image = new System.Drawing.Bitmap(360, 108);
        using (var g = System.Drawing.Graphics.FromImage(image))
        {
            g.Clear(System.Drawing.Color.Black);
            g.FillRectangle(System.Drawing.Brushes.White, 180, 0, 180, 108);
        }
        var blurred = (BitmapSource)BlurTile(image, true).ImageSource;
        var bytes = new byte[blurred.PixelWidth * blurred.PixelHeight * 3];
        blurred.CopyPixels(bytes, blurred.PixelWidth * 3, 0);
        int center = blurred.PixelWidth / 2 * 3;
        if (!(bytes[0] < bytes[center] && bytes[center] < bytes[center + 15]))
            return 3;
        var light = (BitmapSource)BlurTile(image, false).ImageSource;
        light.CopyPixels(bytes, light.PixelWidth * 3, 0);
        if (bytes.Min() < 175 || bytes[0] >= bytes[center + 15])
            return 15;
        if (((BannerView)halo.popup.Content).Background is ImageBrush)
            return 16;
        foreach (int n in new[] { 0, 2, 3, 4, 5 })
        using (var wave = PingWave(n))
        if (wave.Length < 1000)
            return 6;
        halo.size.SelectedIndex = 2;
        halo.ShowCard("Test", "Long notification", new string('W', 160), null);
        if (halo.popup.Width <= 460 || halo.popup.ActualHeight <= 108)
            return 4;
        halo.popup.Close();
        foreach (var name in new[] { "One", "Two", "Three" })
            halo.queue.Enqueue(new Notice { Name = name });
        foreach (var name in new[] { "One", "Two", "Three" })
        {
            halo.Next();
            halo.Preview();
            if (halo.lastApp?.Name != name || halo.popup == null)
                return 9;
            halo.popup.Close();
        }
        halo.privacy.IsChecked = true;
        halo.queue.Enqueue(new Notice { Name = "Private app", Title = "Invisible" });
        halo.Next();
        if (halo.popup == null || !halo.showingLive)
            return 10;
        halo.popup.Close();
        halo.muted["mute"] = "Mute";
        halo.queue.Enqueue(new Notice { App = "mute" });
        halo.Next();
        if (halo.popup != null)
            return 11;
        return 0;
    }
}
