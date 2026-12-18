using System;

namespace RiseToGlory.Core
{
    /// <summary>The sounds a theme can replace. The rest (stat ups, events, near misses) stay the game's own.</summary>
    public enum ThemeSound { Hover, Click, Confirm, Back, Select, Goal, Whistle, FullTime, Fanfare }

    /// <summary>
    /// Each Classics theme's sounds, synthesised from scratch (no audio files) so the harness can test them:
    /// <list type="bullet">
    /// <item>programme (the Classics menu): page turns and the soft thud of a programme put down;</item>
    /// <item>typewriter (the Golden Age): typewriter keys and bell, a pea whistle, a wooden rattle and brass;</item>
    /// <item>synth (the Maradona Era): square-wave bleeps, a muffled terrace and a buzzy horn;</item>
    /// <item>digital (Samba Stars): swooshes, CD-era ticks and synth stabs.</item>
    /// </list>
    /// Pure and deterministic: the same set, sound and variant always give the same samples.
    /// </summary>
    public static class ThemeSounds
    {
        public static readonly string[] Sets = { "programme", "typewriter", "synth", "digital" };

        /// <summary>The longest a sound may run.</summary>
        public static float MaxSeconds(ThemeSound kind) => kind switch
        {
            ThemeSound.Goal => 4f,
            ThemeSound.Fanfare => 2.5f,
            ThemeSound.FullTime => 2f,
            ThemeSound.Whistle => 1f,
            _ => 0.6f,
        };

        /// <summary>
        /// One variant (0, 1, 2...) of a sound in a set, peak-normalised (0.85; hover sounds 0.6), at
        /// <paramref name="sampleRate"/>. Null when the set keeps the game's own sound for it.
        /// </summary>
        public static float[] Make(string set, ThemeSound kind, int variant, int sampleRate)
        {
            var s = new Synth(sampleRate, Seed(set, kind, variant));
            double p = 1 + 0.06 * variant;   // variants differ in pitch
            double[] d = set switch
            {
                "programme" => Programme(s, kind, p),
                "typewriter" => Typewriter(s, kind, p),
                "synth" => Chip(s, kind, p),
                "digital" => Digital(s, kind, p),
                _ => null,
            };
            if (d == null) return null;
            int max = (int)(MaxSeconds(kind) * sampleRate);
            if (d.Length > max) Array.Resize(ref d, max);
            return Normalise(d, kind == ThemeSound.Hover ? 0.6 : 0.85);
        }

        // ------------------------------------------------------------ the sets

        static double[] Programme(Synth s, ThemeSound kind, double p) => kind switch
        {
            ThemeSound.Hover => s.PageTurn(0.12, 2600 * p),
            ThemeSound.Select => s.PageTurn(0.25, 1800 * p),
            ThemeSound.Click => s.Thud(90 * p, 0.12),
            ThemeSound.Confirm => s.Mix(s.Thud(80 * p, 0.16), s.Delay(s.PageTurn(0.22, 2000 * p), 0.06, 0.6)),
            ThemeSound.Back => s.Thud(62 * p, 0.14),
            _ => null,
        };

        static double[] Typewriter(Synth s, ThemeSound kind, double p) => kind switch
        {
            ThemeSound.Hover => s.Tick(0.03, 5200 * p),
            ThemeSound.Click => s.Key(160 * p),
            ThemeSound.Select => s.Key(190 * p),
            ThemeSound.Back => s.Mix(s.Key(150 * p), s.Delay(s.Key(140 * p), 0.07, 0.9)),
            ThemeSound.Confirm => s.Mix(s.Key(170 * p), s.Delay(s.Bell(2100 * p, 0.5), 0.03, 1)),
            ThemeSound.Whistle => s.PeaWhistle(new[] { 0.45 }, 2000 * p),
            ThemeSound.FullTime => s.PeaWhistle(new[] { 0.2, 0.2, 0.6 }, 2000 * p),
            ThemeSound.Goal => s.Mix(s.Crowd(3.2, 4000), s.Delay(s.Rattle(1.4, 1200 * p), 0.15, 0.6)),
            ThemeSound.Fanfare => s.Brass(new[] { 261.63, 329.63, 392.00, 523.25 }, p),
            _ => null,
        };

        static double[] Chip(Synth s, ThemeSound kind, double p) => kind switch
        {
            ThemeSound.Hover => s.Square(new[] { 1760 * p }, 0.015),
            ThemeSound.Click => s.Square(new[] { 880 * p }, 0.04),
            ThemeSound.Select => s.Square(new[] { 1320 * p }, 0.025),
            ThemeSound.Confirm => s.Square(new[] { 660 * p, 990 * p }, 0.07),
            ThemeSound.Back => s.Square(new[] { 660 * p, 440 * p }, 0.07),
            ThemeSound.Goal => s.Mix(s.Crowd(3.2, 1800), s.Delay(s.Horn(new[] { 233.08 * p, 277.18 * p }, 1.2), 0.1, 0.7)),
            ThemeSound.Fanfare => s.FadeIn(s.Square(new[] { 523.25 * p, 659.25 * p, 783.99 * p, 1046.5 * p }, 0.1, hold: 0.5), 0.04),
            _ => null,
        };

        static double[] Digital(Synth s, ThemeSound kind, double p) => kind switch
        {
            ThemeSound.Hover => s.Swoosh(0.18, 800 * p, 4000 * p),
            ThemeSound.Click => s.Mix(s.Tick(0.002, 6000), s.Blip(3000 * p, 3000 * p, 0.03)),
            ThemeSound.Select => s.Mix(s.Tick(0.001, 7000), s.Blip(4000 * p, 4000 * p, 0.015)),
            ThemeSound.Confirm => s.Mix(s.Swoosh(0.35, 600 * p, 3500 * p), s.Delay(s.Blip(1500 * p, 2200 * p, 0.12), 0.25, 0.8)),
            ThemeSound.Back => s.Swoosh(0.25, 4000 * p, 800 * p),
            ThemeSound.Goal => s.Mix(s.Crowd(3.2, 4000), s.Delay(s.Stab(new[] { 261.63, 311.13, 392.00, 523.25 }, p, 0.5), 0.05, 0.8)),
            ThemeSound.Fanfare => s.FadeIn(s.StabRun(new[] { 261.63, 311.13, 392.00, 523.25 }, p), 0.04),
            _ => null,
        };

        // ------------------------------------------------------------ helpers

        static float[] Normalise(double[] d, double target)
        {
            double peak = 0;
            foreach (var x in d) peak = Math.Max(peak, Math.Abs(x));
            var f = new float[d.Length];
            double g = peak > 1e-9 ? target / peak : 0;
            for (int i = 0; i < d.Length; i++) f[i] = (float)(d[i] * g);
            return f;
        }

        // A stable seed (string.GetHashCode differs from run to run).
        static int Seed(string set, ThemeSound kind, int variant)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in set + "/" + kind + "/" + variant) h = (h ^ ch) * 16777619;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>The building blocks, at one sample rate and with one random stream.</summary>
        sealed class Synth
        {
            readonly int sr;
            readonly Random rnd;

            public Synth(int sampleRate, int seed)
            {
                sr = sampleRate;
                rnd = new Random(seed);
            }

            double[] Buf(double seconds) => new double[Math.Max(1, (int)(seconds * sr))];
            double Noise() => rnd.NextDouble() * 2 - 1;
            static double Env(double t, double attack, double decay) =>
                t < 0 ? 0 : t < attack ? t / attack : Math.Exp(-(t - attack) / decay);

            public double[] Mix(double[] a, double[] b)
            {
                var o = new double[Math.Max(a.Length, b.Length)];
                for (int i = 0; i < a.Length; i++) o[i] += a[i];
                for (int i = 0; i < b.Length; i++) o[i] += b[i];
                return o;
            }

            public double[] Delay(double[] a, double seconds, double gain)
            {
                int off = (int)(seconds * sr);
                var o = new double[a.Length + off];
                for (int i = 0; i < a.Length; i++) o[i + off] = a[i] * gain;
                return o;
            }

            // A resonant band-pass (RBJ biquad, 0 dB peak) whose centre can move: f(t) gives it for each sample.
            double[] BandNoise(double seconds, Func<double, double> centre, double q, Func<double, double> env)
            {
                var o = Buf(seconds);
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    double w0 = 2 * Math.PI * Math.Min(centre(t), sr * 0.45) / sr;
                    double alpha = Math.Sin(w0) / (2 * q), a0 = 1 + alpha;
                    double b0 = alpha / a0, b2 = -alpha / a0, a1 = -2 * Math.Cos(w0) / a0, a2 = (1 - alpha) / a0;
                    double x = Noise();
                    double y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                    x2 = x1; x1 = x; y2 = y1; y1 = y;
                    o[i] = y * env(t);
                }
                return o;
            }

            static void LowPass(double[] d, double cutoff, int sr)
            {
                double a = 1 - Math.Exp(-2 * Math.PI * cutoff / sr), y = 0;
                for (int i = 0; i < d.Length; i++) d[i] = y += a * (d[i] - y);
            }

            /// <summary>Ramp the start up over <paramref name="seconds"/> so a sound never opens with a crack.</summary>
            public double[] FadeIn(double[] o, double seconds)
            {
                int n = Math.Min(o.Length, (int)(seconds * sr));
                for (int i = 0; i < n; i++) o[i] *= i / (double)n;
                return o;
            }

            /// <summary>A page turned: a rustle of filtered noise that swells and fades.</summary>
            public double[] PageTurn(double seconds, double centre) =>
                BandNoise(seconds, t => centre * (0.7 + 0.6 * t / seconds), 0.9, t => Math.Sin(Math.PI * t / seconds) * (0.6 + 0.4 * rnd.NextDouble()));

            /// <summary>A soft, low thud with a papery click on top.</summary>
            public double[] Thud(double freq, double decay)
            {
                var o = Buf(decay * 4);
                double phase = 0;
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    phase += 2 * Math.PI * freq * (1 + 0.5 * Math.Exp(-t / 0.02)) / sr;   // the pitch drops as it lands
                    o[i] = Math.Sin(phase) * Env(t, 0.003, decay) + Noise() * 0.25 * Env(t, 0.0005, 0.004);
                }
                LowPass(o, 2500, sr);
                return o;
            }

            /// <summary>A short high click.</summary>
            public double[] Tick(double seconds, double centre) =>
                BandNoise(Math.Max(seconds * 4, 0.01), _ => centre, 2, t => Env(t, 0.0003, seconds));

            /// <summary>A typewriter key: a noise snap, a low thunk and a metallic ring.</summary>
            public double[] Key(double thunk)
            {
                var o = Buf(0.12);
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    o[i] = Noise() * Env(t, 0.0002, 0.004) * 0.8
                         + Math.Sin(2 * Math.PI * thunk * t) * Env(t, 0.001, 0.03)
                         + Math.Sin(2 * Math.PI * 3200 * t) * Env(t, 0.0005, 0.012) * 0.25;
                }
                return o;
            }

            /// <summary>The carriage-return bell: a bright partial and its octave, ringing out.</summary>
            public double[] Bell(double freq, double seconds)
            {
                var o = Buf(seconds);
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    o[i] = (Math.Sin(2 * Math.PI * freq * t) + 0.35 * Math.Sin(2 * Math.PI * freq * 2 * t)) * Env(t, 0.002, 0.18)
                         * (1 - t / seconds);
                }
                return o;
            }

            /// <summary>An old pea whistle: a high tone trilling as the pea rattles. One blast per length given.</summary>
            public double[] PeaWhistle(double[] blasts, double freq)
            {
                const double gap = 0.12;
                double total = 0;
                foreach (var b in blasts) total += b + gap;
                var o = Buf(total);
                double start = 0, phase = 0;
                foreach (var len in blasts)
                {
                    int from = (int)(start * sr), to = Math.Min(o.Length, (int)((start + len) * sr));
                    for (int i = from; i < to; i++)
                    {
                        double t = (i - from) / (double)sr;
                        double fade = Math.Min(1, Math.Min(t / 0.05, (len - t) / 0.06));   // no crack at the start
                        double trill = 0.55 + 0.45 * Math.Sin(2 * Math.PI * 32 * t);
                        phase += 2 * Math.PI * freq * (1 + 0.01 * Math.Sin(2 * Math.PI * 32 * t)) / sr;
                        o[i] = Math.Sin(phase) * trill * fade + Noise() * 0.04 * fade;
                    }
                    start += len + gap;
                }
                return o;
            }

            /// <summary>A terrace roar: band-limited noise that swells and dies away.</summary>
            public double[] Crowd(double seconds, double cutoff)
            {
                var o = Buf(seconds);
                double lp1 = 0, lp2 = 0, hp = 0;
                double a = 1 - Math.Exp(-2 * Math.PI * cutoff / sr), aLow = 1 - Math.Exp(-2 * Math.PI * 250.0 / sr);
                double wobble = rnd.NextDouble() * 6;
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    lp1 += a * (Noise() - lp1);
                    lp2 += a * (lp1 - lp2);
                    hp += aLow * (lp2 - hp);
                    double swell = Math.Min(1, t / 0.35) * (t > seconds * 0.55 ? Math.Exp(-(t - seconds * 0.55) / (seconds * 0.18)) : 1);
                    o[i] = (lp2 - hp) * swell * (0.85 + 0.15 * Math.Sin(2 * Math.PI * 1.3 * t + wobble));
                }
                return o;
            }

            /// <summary>A wooden football rattle: rapid clacks.</summary>
            public double[] Rattle(double seconds, double centre)
            {
                var o = Buf(seconds);
                double rate = 22;
                for (int n = 0; n < seconds * rate; n++)
                {
                    var clack = BandNoise(0.03, _ => centre * (0.9 + 0.2 * rnd.NextDouble()), 3, t => Env(t, 0.0005, 0.008));
                    int at = (int)(n / rate * sr);
                    double level = 1 - 0.5 * n / (seconds * rate);
                    for (int i = 0; i < clack.Length && at + i < o.Length; i++) o[at + i] += clack[i] * level;
                }
                return o;
            }

            static double Saw(double phase) => 2 * (phase / (2 * Math.PI) - Math.Floor(phase / (2 * Math.PI) + 0.5));

            /// <summary>A brass band's chord, built note by note and held.</summary>
            public double[] Brass(double[] notes, double p)
            {
                var o = Buf(2.0);
                for (int n = 0; n < notes.Length; n++)
                {
                    double start = n * 0.15, freq = notes[n] * p, phase = 0;
                    for (int i = (int)(start * sr); i < o.Length; i++)
                    {
                        double t = i / (double)sr - start;
                        phase += 2 * Math.PI * freq * (1 + 0.004 * Math.Sin(2 * Math.PI * 5 * t)) / sr;
                        double env = Math.Min(1, t / 0.05) * (t > 1.2 - start ? Math.Exp(-(t - (1.2 - start)) / 0.25) : 1);
                        o[i] += Saw(phase) * env * 0.5;
                    }
                }
                LowPass(o, 1800, sr);
                LowPass(o, 2400, sr);
                return o;
            }

            /// <summary>Square-wave notes one after another, the last held for <paramref name="hold"/> more seconds.</summary>
            public double[] Square(double[] notes, double each, double hold = 0)
            {
                var o = Buf(notes.Length * each + hold);
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    int n = Math.Min(notes.Length - 1, (int)(t / each));
                    double local = t - n * each;
                    double len = n == notes.Length - 1 ? each + hold : each;
                    double env = local < 0.002 ? local / 0.002 : local > len - 0.004 ? Math.Max(0, (len - local) / 0.004) : 1;
                    o[i] = (Math.Sin(2 * Math.PI * notes[n] * t) >= 0 ? 0.5 : -0.5) * env;
                }
                return o;
            }

            /// <summary>A stadium horn: two buzzy square tones together.</summary>
            public double[] Horn(double[] freqs, double seconds)
            {
                var o = Buf(seconds);
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    double env = Math.Min(1, t / 0.03) * Math.Min(1, (seconds - t) / 0.15);
                    foreach (var f in freqs) o[i] += (Math.Sin(2 * Math.PI * f * t) >= 0 ? 0.3 : -0.3) * env;
                }
                LowPass(o, 3000, sr);
                return o;
            }

            /// <summary>A whoosh: noise whose band sweeps from one frequency to another.</summary>
            public double[] Swoosh(double seconds, double from, double to) =>
                BandNoise(seconds, t => from * Math.Pow(to / from, t / seconds), 1.4, t => Math.Pow(Math.Sin(Math.PI * t / seconds), 1.5));

            /// <summary>A clean sine blip, gliding from one pitch to another.</summary>
            public double[] Blip(double from, double to, double seconds)
            {
                var o = Buf(seconds);
                double phase = 0;
                for (int i = 0; i < o.Length; i++)
                {
                    double t = i / (double)sr;
                    phase += 2 * Math.PI * (from + (to - from) * t / seconds) / sr;
                    o[i] = Math.Sin(phase) * Env(t, 0.002, seconds * 0.35);
                }
                return o;
            }

            /// <summary>A synth stab: a chord of slightly detuned saws, decaying.</summary>
            public double[] Stab(double[] chord, double p, double decay)
            {
                var o = Buf(decay * 2.2);
                foreach (var note in chord)
                    foreach (var cents in new[] { -7.0, 7.0 })
                    {
                        double freq = note * p * Math.Pow(2, cents / 1200), phase = rnd.NextDouble() * 2 * Math.PI;
                        for (int i = 0; i < o.Length; i++)
                        {
                            phase += 2 * Math.PI * freq / sr;
                            o[i] += Saw(phase) * Env(i / (double)sr, 0.004, decay) * 0.25;
                        }
                    }
                LowPass(o, 3500, sr);
                return o;
            }

            /// <summary>Stabs climbing the chord, the last one ringing longer.</summary>
            public double[] StabRun(double[] notes, double p)
            {
                double[] o = new double[0];
                for (int n = 0; n < notes.Length; n++)
                {
                    bool last = n == notes.Length - 1;
                    o = Mix(o, Delay(Stab(new[] { notes[n], notes[n] * 1.5 }, p, last ? 0.6 : 0.12), n * 0.12, 1));
                }
                return o;
            }
        }
    }
}
