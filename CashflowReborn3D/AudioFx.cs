using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace CashflowReborn3D
{
    // Tiny procedural sound effects. No wav files, no network, no extra
    // dependencies - every sound is generated into memory at first use.
    public static class AudioFx
    {
        public static bool Enabled = true;

        private const int Rate = 22050;
        private static readonly Dictionary<string, SoundPlayer> Players =
            new Dictionary<string, SoundPlayer>(StringComparer.Ordinal);

        private sealed class Tone
        {
            public double Freq;
            public double Seconds;
            public double Volume;
            public double Slide;

            public Tone(double freq, double seconds, double volume, double slide)
            {
                Freq = freq;
                Seconds = seconds;
                Volume = volume;
                Slide = slide;
            }
        }

        public static void Play(string name)
        {
            if (!Enabled || string.IsNullOrEmpty(name)) return;
            try
            {
                SoundPlayer player;
                if (!Players.TryGetValue(name, out player))
                {
                    byte[] wav = Build(name);
                    if (wav == null) return;
                    player = new SoundPlayer(new MemoryStream(wav));
                    player.Load();
                    Players[name] = player;
                }
                player.Play();
            }
            catch
            {
                // No audio device / locked stream: gameplay must continue.
            }
        }

        private static byte[] Build(string name)
        {
            switch (name)
            {
                case "click": return Wav(new Tone(920, 0.035, 0.16, 0));
                case "buy": return Wav(new Tone(620, 0.055, 0.20, 0), new Tone(930, 0.09, 0.20, 0));
                case "collect": return Wav(new Tone(1046, 0.055, 0.20, 0), new Tone(1318, 0.11, 0.20, 0));
                case "place": return Wav(new Tone(150, 0.07, 0.28, -40), new Tone(520, 0.06, 0.16, 0));
                case "take": return Wav(new Tone(440, 0.05, 0.18, 0), new Tone(660, 0.08, 0.18, 0));
                case "error": return Wav(new Tone(220, 0.11, 0.22, -80), new Tone(170, 0.14, 0.20, -50));
                case "level": return Wav(new Tone(523, 0.07, 0.20, 0), new Tone(659, 0.07, 0.20, 0), new Tone(784, 0.16, 0.22, 0));
                case "prestige": return Wav(new Tone(392, 0.10, 0.20, 0), new Tone(523, 0.10, 0.20, 0), new Tone(659, 0.10, 0.20, 0), new Tone(784, 0.28, 0.24, 0));
                case "save": return Wav(new Tone(880, 0.05, 0.14, 0), new Tone(1174, 0.08, 0.14, 0));
                case "toggle": return Wav(new Tone(740, 0.045, 0.16, 0), new Tone(988, 0.06, 0.16, 0));
                default: return Wav(new Tone(700, 0.04, 0.12, 0));
            }
        }

        private static byte[] Wav(params Tone[] tones)
        {
            if (tones == null || tones.Length == 0) return null;
            int total = 0;
            for (int i = 0; i < tones.Length; i++)
                total += Math.Max(1, (int)(tones[i].Seconds * Rate));
            total += Rate / 80; // small tail

            byte[] data = new byte[total * 2];
            int at = 0;
            for (int t = 0; t < tones.Length; t++)
            {
                Tone tone = tones[t];
                int count = Math.Max(1, (int)(tone.Seconds * Rate));
                for (int i = 0; i < count; i++)
                {
                    double p = (double)i / count;
                    double attack = Math.Min(1.0, p * 28.0);
                    double release = Math.Pow(1.0 - p, 1.7);
                    double freq = tone.Freq * (1.0 + tone.Slide * p);
                    double v = Math.Sin(2.0 * Math.PI * freq * i / Rate) * tone.Volume * attack * release;
                    short s = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, v * 32767.0));
                    data[at++] = (byte)(s & 0xff);
                    data[at++] = (byte)((s >> 8) & 0xff);
                }
            }

            using (MemoryStream ms = new MemoryStream(44 + data.Length))
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                w.Write(36 + data.Length);
                w.Write(new byte[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                w.Write(new byte[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(Rate);
                w.Write(Rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new byte[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                w.Write(data.Length);
                w.Write(data);
                return ms.ToArray();
            }
        }
    }
}
