using System;
using System.IO;

partial class Halo
{
    readonly Action<int>? outputTone;
    bool HasTone => sound.SelectedIndex >= 0 && sound.SelectedIndex != 1;

    void PlayTone()
    {
        if (HasTone) outputTone?.Invoke(sound.SelectedIndex);
    }

    void PlayWave(int tone)
    {
        try
        {
            ping.Stop();
            var old = ping.Stream;
            ping.Stream = PingWave(tone);
            old?.Dispose();
            ping.Play();
        }
        catch (Exception) { status.Text = "Sound unavailable."; }
    }

    static Stream PingWave(int tone)
    {
        const int rate = 44100, count = rate * 38 / 100;
        var stream = new MemoryStream();
        using var w = new BinaryWriter(stream, System.Text.Encoding.ASCII, true);
        w.Write("RIFF".ToCharArray());
        w.Write(36 + count * 2);
        w.Write("WAVEfmt ".ToCharArray());
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(rate);
        w.Write(rate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data".ToCharArray());
        w.Write(count * 2);
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / rate, phase = 2 * Math.PI * 880 * t;
            double env = (1 - Math.Exp(-350 * t)) * Math.Exp(-15 * t) * Math.Min(1, (count - i) / 600.0);
            double wave = tone switch
            {
                2 => Math.Sin(2 * Math.PI * (420 * t + 34 * (1 - Math.Exp(-18 * t)))) * Math.Exp(-7 * t),
                3 => (Math.Sin(phase * 1.35) + .32 * Math.Sin(phase * 3.48)) * Math.Exp(4 * t),
                4 => Math.Sin(phase * .31) * Math.Exp(-19 * t),
                5 => Math.Sin(phase * .67 + 1.6 * Math.Sin(phase * .07)) * Math.Min(1, t * 42),
                _ => Math.Sin(phase) + .18 * Math.Sin(2.03 * phase)
            };
            w.Write((short)(6200 * env * wave));
        }
        stream.Position = 0;
        return stream;
    }
}
