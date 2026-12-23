using System;

namespace AnnualPartyLottery
{
    // 五福临门. Three independent, pre-rendered stereo cues. The opening has no
    // reveal samples: a delayed commit can leave the hall quiet indefinitely.
    internal sealed class SecondPrizeScore
    {
        public const int Rate = 44100;
        private const double Tau = 2 * Math.PI;
        private readonly float[] mix;
        private uint state = 0x512ec137u; // Isolated excitation for mallets and silk.
        private static readonly double[] Sine = Table();

        public static float[][] Render()
        {
            var embroidery = new SecondPrizeScore(16);
            embroidery.Prelude();
            embroidery.Panels();
            embroidery.Doors();
            var gong = new SecondPrizeScore(2.14);
            gong.Coronation();
            var winners = new SecondPrizeScore(4.04);
            winners.Names();
            return new[] { embroidery.Hall(.65, .19), gong.Hall(.52, .89), winners.Hall(.47, 1.02) };
        }

        private SecondPrizeScore(double length) => mix = new float[2 * Frames(length)];

        private void Prelude()
        {
            // D gong pentatonic, with a slower answer across the bridges of the zither.
            Bow(0, 4.58, .20, 38, 45, 54, 64);
            Pluck(.02, 50, .235, -.34);
            Pluck(.05, 57, .21, -.27);
            Pluck(.47, 64, .157, -.08);
            Pluck(.88, 66, .203, .23, 1.95);
            Pluck(1.43, 71, .115, .27);
            Pluck(1.51, 69, .18, .16);
            Pluck(1.95, 57, .174, -.13);
            int[] sweep = { 50, 52, 54, 57, 59, 62, 64, 66, 69, 71, 74, 76, 78, 81, 83, 86 };
            for (int i = 0; i < sweep.Length; ++i)
            {
                double u = i / 15.0;
                Pluck(2.22 + 1.16 * u * (1.42 - .42 * u), sweep[i], .116 - .042 * u, -.63 + 1.26 * u);
            }
            Breath(1.83, 1.84, .16, -.69, .69);
            Pluck(3.68, 69, .155, .21);
        }

        private void Panels()
        {
            Bow(3.61, 2.76, .32, 35, 47, 54, 62, 69);
            Bow(5.49, 2.66, .36, 31, 43, 50, 59, 62, 69);
            Drum(4, .54, 76);
            Drum(4.75, .32, 104);
            Drum(5.49, .43, 89);
            Drum(6, .62, 73);
            Drum(6.96, .42, 94);
            Drum(7.57, .24, 104);
            Drum(7.76, .32, 98);
            int[] motif = { 59, 62, 66, 69, 71, 69, 62, 59, 57, 62, 66, 69, 74, 71, 69, 66 };
            for (int i = 0; i < motif.Length; ++i)
                Pluck(4.03 + .24 * i + Noise() * .009, motif[i], i % 4 == 0 ? .165 : .089, .36 * Math.Sin(i * .57));
            Breath(6.89, 1.28, .14, .29, -.32);

            // The five bronze strokes follow the embroidery left to right. Leave
            // the remaining half bar empty before the first pair of doors turns.
            Bow(7.68, 3.71, .177, 38, 45, 52, 59);
            int[] cast = { 62, 69, 66, 71, 74 };
            for (int i = 0; i < cast.Length; i++)
            {
                double at = 8.12 + .71 * i;
                Bell(at, cast[i], .284 + .015 * i, -.52 + .26 * i, 11.51 - at);
            }
        }

        private void Doors()
        {
            Bow(11.83, 1.72, .32, 35, 42, 54, 59, 62);
            Bow(12.86, 1.78, .37, 31, 43, 50, 59, 66);
            Bow(13.97, 1.95, .49, 33, 45, 52, 62, 69, 76);
            for (int gate = 0; gate < 3; ++gate)
            {
                double at = 12 + 1.1 * gate;
                double strength = .74 + gate * .12;
                Drum(at, strength, 71 - 6 * gate);
                Drum(at + .053, strength * .35, 123);
                Latch(at + .011, -.58 + gate * .29, strength);
                Latch(at + .059, .58 - gate * .29, strength * .71);
                Breath(at + .041, 1.1, .149 * strength, -.34, .36);
                Pluck(at + .27, gate == 1 ? 62 : 59 + gate * 5, .144, -.15);
                Pluck(at + .32, gate == 1 ? 74 : 66 + gate * 5, .116, .23);
                Drum(at + .79, .26, 106);
            }
            for (int i = 0; i < 6; i++)
                Drum(15.18 + .103 * i, .128 + .044 * i, 118 - 6 * i);
            Breath(14.66, 1.31, .2, .31, -.41);
        }

        private void Coronation()
        {
            Drum(0, .97, 57);
            Bow(.008, 1.94, .58, 38, 45, 50, 57, 66, 74);
            // Slow flex of a suspended bronze gong after the mallet strike.
            double[] ratios = { 1, 1.52, 2.015, 2.73, 3.98, 5.17, 6.92, 8.1, 11.3, 15.2 };
            for (int i = 0; i < ratios.Length; i++)
                Ring(0, 2.1, 146.83 * ratios[i], .43 / Math.Pow(i + 1, .69), .21 * Noise(),
                    .87 - i * .071, .026 + i * .003, -.037);
            Breath(0, .94, .32, 0, .19);
            int[] flourish = { 50, 54, 57, 62, 66, 69, 74, 81 };
            for (int i = 0; i < flourish.Length; i++)
                Pluck(.027 + .054 * i, flourish[i], .146, -.48 + .129 * i);
        }

        private void Names()
        {
            Bow(0, 3.86, .43, 38, 45, 54, 62, 69, 76);
            double[] beats = { .18, .44, .74, .99, 1.36 };
            int[] notes = { 69, 71, 74, 76, 81 };
            double[] pan = { -.42, .42, -.21, .21, 0 };
            for (int i = 0; i < beats.Length; i++)
            {
                Pluck(beats[i], notes[i] - 12, .168, pan[i]);
                Bell(beats[i], notes[i], .147, pan[i], 2.57);
            }
            Drum(1.36, .5, 74);
            Pluck(1.387, 62, .225, -.04);
            Pluck(1.426, 66, .157, .13);
            Breath(1.38, 1.66, .127, -.23, .24);
        }

        private static int Frames(double seconds) => (int)(seconds * Rate);
        private static double Hz(int note) => 440 * Math.Pow(2, (note - 69) / 12.0);
        private double Noise() => (state = unchecked(state * 1664525u + 1013904223u)) / 2147483648.0 - 1;

        // Linear interpolation avoids pitch stepping, including the short bridge bends.
        private static double[] Table()
        {
            var data = new double[4097];
            for (int i = 0; i <= 4096; i++) data[i] = Math.Sin(i * Tau / 4096);
            return data;
        }

        private static double Osc(double phase)
        {
            int k = (int)phase;
            int u = k & 4095;
            return Sine[u] + (Sine[u + 1] - Sine[u]) * (phase - k);
        }

        private void Write(int index, double sample, double pan)
        {
            mix[index * 2] += (float)(sample * (1 - pan));
            mix[index * 2 + 1] += (float)(sample * (1 + pan));
        }

        // Modal oscillator with an initial pitch deflection. Decay and attack in seconds.
        private void Ring(double at, double seconds, double hz, double level, double pan,
            double decay, double attack, double stretch = 0, double press = 0)
        {
            int start = Frames(at), n = Math.Min(mix.Length / 2 - start, Frames(seconds));
            double increment = 4096 * hz / Rate, phase = 0, loss = Math.Exp(-1 / (Rate * decay));
            double rise = 1 / (Rate * attack), bend = Math.Pow(2, press / 12) - 1;
            for (int i = 0; i < n; i++)
            {
                double gate = Math.Min(1, Math.Min(i * rise, (n - 1 - i) / 2205.0));
                Write(start + i, level * Osc(phase) * gate, pan);
                double lift = 0;
                if (press > 0)
                {
                    double u = Math.Max(0, Math.Min(1, Math.Min((i - .128 * Rate) / (.157 * Rate),
                        (.622 * Rate - i) / (.231 * Rate))));
                    lift = bend * u * u * (3 - 2 * u);
                }
                phase += increment * (1 + stretch + lift);
                stretch *= .99936;
                level *= loss;
            }
        }

        private void Bell(double at, int note, double level, double pan, double length)
        {
            double f = Hz(note);
            Ring(at, length, f, level * .58, pan, .537, .003);
            Ring(at, length, f + 1.32, level * .29, pan * .43, .394, .006);
            Ring(at, length, f * 2.013, level * .382, pan, .347, .0019);
            Ring(at, length, f * 2.736, level * .236, pan, .232, .0027);
            Ring(at, length, f * 4.081, level * .178, pan * .8, .187, .0013);
            Ring(at, length, f * 6.574, level * .166, pan, .064, .0015);
            Ring(at, length, f * 8.372, level * .09, pan, .023, .0007);
            Ring(at, length, f * .501, level * .26, pan * .61, .38, .006);
        }

        private void Latch(double at, double pan, double level)
        {
            // Hollow wood, then the bronze ring strikes its plate a fraction later.
            Ring(at, .31, 216, level * .23, pan, .048, .0008, .047);
            Ring(at, .22, 327, level * .143, pan, .032, .0007);
            Ring(at, .19, 913, level * .096, pan, .018, .00042);
            Ring(at + .094, .81, 659, level * .079, pan, .204, .001);
            Ring(at + .094, .67, 1387, level * .046, pan, .107, .0007);
            Ring(at + .096, .56, 3063, level * .032, pan, .082, .0006);
        }

        private void Drum(double at, double level, double pitch)
        {
            Ring(at, .88, pitch, level * .79, 0, .24, .0034, .64);
            Ring(at, .56, pitch * 1.57, level * .33, -.06, .135, .0011, .79);
            Ring(at, .43, pitch * 2.17, level * .17, .086, .092, .0019, .28);
            int start = Frames(at), end = Math.Min(start + Frames(.1), mix.Length / 2);
            double stick = 0;
            for (int i = start; i < end; i++)
            {
                stick += .22 * (Noise() - stick);
                Write(i, stick * level * Math.Min(1, (i - start) / 38.0), 0);
                level *= .99855;
            }
        }

        private void Pluck(double at, int note, double level, double pan, double press = 0)
        {
            double f = Hz(note), gap = .119 + .026 * Noise();
            for (int h = 1; h <= 12 && h * f < 14500; ++h)
            {
                double weight = level * Math.Sin(gap * h * Math.PI) / (h * Math.Sin(gap * Math.PI));
                double pitch = f * h * (1 + .000118 * h * h);
                Ring(at, Math.Min(2.41, 4.4 / h), pitch, weight, pan, .89 / (h + .4), .0013, .0058, press);
            }
            // The thumb pick strikes the silk and a second bridge responds.
            Ring(at, .051, 2480 + f * .43, level * .23, pan, .011, .0004, .13);
            Ring(at, .114, 783 + 36 * Noise(), level * .18, pan, .029, .0007, -.035);
            Ring(at + .025, 1.69, 1.004 * f, level * .18, -pan * .56, .407, .02, 0, press);
        }

        private void Bow(double at, double seconds, double level, params int[] notes)
        {
            foreach (int note in notes)
            for (int side = -1; side <= 1; side++)
            {
                int start = Frames(at + .027 * (1 + Noise()));
                int count = Math.Min(Frames(seconds), mix.Length / 2 - start);
                double volume = level / (4.15 * Math.Sqrt(notes.Length));
                double pan = side * .45 + Noise() * .089;
                double pitch = Hz(note) * (1 + side * .0037 + .0007 * Noise()) * 4096 / Rate;
                double phase = 2048 * (1 + Noise()), mod = 2048 * (1 + Noise());
                double speed = (4.38 + .63 * Noise()) * 4096 / Rate;
                for (int i = 0; i < count; i++)
                {
                    double trem = Osc(mod + speed * i);
                    phase += pitch * (1 + .0028 * trem);
                    double tone = Osc(phase) + .51 * Osc(phase * 2) + .24 * Osc(phase * 3 + 71)
                        + .15 * Osc(phase * 4) + .091 * Osc(phase * 5) + .062 * Osc(phase * 7);
                    double amp = Math.Min(1, Math.Min(i * 4.9 / count, (count - 1 - i) * 3.1 / count));
                    Write(start + i, tone * volume * amp * amp * (3 - 2 * amp) * (.94 + .06 * trem), pan);
                }
            }
        }

        private void Breath(double at, double length, double level, double from, double to)
        {
            int start = Frames(at), count = Math.Min(Frames(length), mix.Length / 2 - start);
            double low = 0, high = 0;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / count;
                double env = 4 * t * (1 - t);
                high += (.14 + .21 * t) * (Noise() - high);
                low += .071 * (high - low);
                Write(start + i, (high - low) * level * env * env, from + (to - from) * t);
            }
        }

        private float[] Hall(double peak, double release)
        {
            // Off-centre reflections, followed by a gently diffused decay.
            double left = 0, right = 0, maximum = .001;
            for (int i = 0; i < mix.Length; i += 2)
            {
                if (i >= 3102) { left += mix[i - 3101] * .225; right += mix[i - 3102] * .225; }
                if (i >= 5778) { left += mix[i - 5778] * .18; right += mix[i - 5777] * .18; }
                if (i >= 9050) { left += mix[i - 9049] * .125; right += mix[i - 9050] * .125; }
                if (i >= 14914) { left += mix[i - 14913] * .108; right += mix[i - 14914] * .108; }
                mix[i] = (float)Math.Tanh(.84 * (mix[i] + left));
                mix[i + 1] = (float)Math.Tanh(.84 * (mix[i + 1] + right));
                maximum = Math.Max(maximum, Math.Max(Math.Abs(mix[i]), Math.Abs(mix[i + 1])));
                left *= .14;
                right *= .14;
            }
            double gain = peak / maximum;
            for (int i = 0; i < mix.Length; ++i)
                mix[i] *= (float)(gain * Math.Min(1, (mix.Length - 1 - i) / (2.0 * Frames(release))));
            return mix;
        }
    }
}
