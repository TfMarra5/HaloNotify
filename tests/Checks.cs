using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Halo
{
    static bool CheckRelease()
    {
        if (typeof(Halo).Assembly.GetName().Version != InstalledVersion() ||
            AppVersion.Split('-')[0] != InstalledVersion().ToString(3))
            return false;
        byte[] binary = File.ReadAllBytes(typeof(Halo).Assembly.Location);
        using var sha = System.Security.Cryptography.SHA256.Create();
        string digest = BitConverter.ToString(sha.ComputeHash(binary)).Replace("-", "").ToLowerInvariant();
        string json = @"{""tag_name"":""v0.10.0"",""draft"":false,""prerelease"":false,
            ""assets"":[{""name"":""HaloNotify.exe"",""digest"":""sha256:HASH"",""size"":LENGTH}]}";
        json = json.Replace("HASH", digest).Replace("LENGTH", binary.Length.ToString());
        Release Parse(string text) => Release.Parse(new MemoryStream(Encoding.UTF8.GetBytes(text)));
        var release = Parse(json);
        if (release.Version != new Version(0, 10, 0, 0))
            return false;
        release.Verify(binary);
        binary[100] ^= 1;
        try
        {
            release.Verify(binary);
            return false;
        }
        catch (InvalidDataException) { }
        foreach (var invalid in new[] { json.Replace("false", "true"), json.Replace("v0.10.0", "../invalid"),
            json.Replace("v0.10.0", "v0.10.0-beta.1"),
            json.Replace(@"""prerelease"":false", @"""prerelease"":true"),
            json.Replace(@"""draft"":false", @"""draft"":true") })
            try
            {
                Parse(invalid);
                return false;
            }
            catch (InvalidDataException) { }
        return true;
    }

    static bool CheckLogo()
    {
        byte[] pixels = new byte[64 * 64 * 4];
        BitmapSource Icon() => BitmapSource.Create(64, 64, 96, 96, PixelFormats.Bgra32, null, pixels, 256);
        if (TrimLogo(Icon()) != null)
            return false;
        for (int y = 24; y < 40; y++)
            for (int x = 20; x < 44; x++)
                pixels[(y * 64 + x) * 4 + 3] = 255;
        pixels[3] = 18; // Faint shadows at the edge must not shrink a padded app icon.
        var trimmed = TrimLogo(Icon());
        return trimmed?.PixelWidth == 24 && trimmed.PixelHeight == 16;
    }

    static bool CheckPreviewAudio()
    {
        var tones = new System.Collections.Generic.List<int>();
        var app = new Halo(test: true, toneOutput: tones.Add);
        try
        {
            app.sound.SelectedIndex = 4; // Low tap
            app.preview.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (app.popup == null || !app.playSound.IsEnabled) return false;
            app.popup.Close();

            var stage = (Grid)app.previewFrame!.Child;
            var card = (BannerView)stage.Children[0];
            card.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount,
                System.Windows.Input.MouseButton.Left)
            { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            if (app.popup == null) return false;
            app.popup.Close();

            app.replayStage?.Invoke();
            app.Preview(); // Tray preview
            app.popup?.Close();
            app.ShowCard("Test", "Delivery", "", null, new Notice { TestTitle = "Delivery" });
            app.popup?.Close();
            if (tones.Count != 0) return false;

            app.playSound.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            app.queue.Enqueue(new Notice { Name = "Live" });
            app.Next();
            app.popup?.Close();
            if (tones.Count != 2 || tones[0] != 4 || tones[1] != 4) return false;

            app.sound.SelectedIndex = 1; // Muted
            app.playSound.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            app.queue.Enqueue(new Notice { Name = "Muted" });
            app.Next();
            return !app.playSound.IsEnabled && tones.Count == 2;
        }
        finally { app.popup?.Close(); }
    }

    bool CheckPreview()
    {
        surface.SelectedIndex = 1;
        position.SelectedIndex = 1;
        duration.SelectedIndex = 2;
        size.SelectedIndex = 1;
        var frame = previewFrame!;
        var canvas = (Grid)frame.Child;
        foreach (int appearance in new[] { 0, 1 })
            foreach (int animation in new[] { 0, 1, 2 })
            {
                theme.SelectedIndex = appearance;
                motion.SelectedIndex = animation;
                var mouse = new System.Windows.Input.MouseEventArgs(
                    System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount)
                { RoutedEvent = UIElement.MouseEnterEvent };
                frame.RaiseEvent(mouse);
                var card = (BannerView)canvas.Children[0];
                if (canvas.Children.Count != 1 || card.Width != 460 || card.HorizontalAlignment != HorizontalAlignment.Right ||
                    !card.Remaining.HasAnimatedProperties || Lifetime != 8 || glassAllowed || popup != null)
                    return false;
                if (!SystemParameters.HighContrast && !(card.Background is ImageBrush))
                    return false;
                if (card.HasAnimatedProperties != (Motion != 2))
                    return false;
            }
        foreach (var box in Options())
            box.SelectedIndex = 0;
        return true;
    }
}
