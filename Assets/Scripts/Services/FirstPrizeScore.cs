using System;

namespace AnnualPartyLottery
{
    // A short pentatonic score for 三阳开泰. Pure DSP, safe to render off the Unity thread.
    // All timings below are local to their cue. Only the host can trigger the final two cues.
    internal sealed class FirstPrizeScore
    {
        public const int Rate = 44100;
        private const double Tau = 2 * Math.PI;
        private readonly float[] stereo;
        private uint seed = 0x85390au;

        private FirstPrizeScore(double seconds)
        {
            stereo = new float[2 * (int)(Rate * seconds)];
        }

        public static float[][] Render()
        {
            var silk = new FirstPrizeScore(15);
            silk.Landscape();
            var sun = new FirstPrizeScore(1.88);
            sun.Sunrise();
            var name = new FirstPrizeScore(3.65);
            name.Resolve();
            return new[] { silk.Room(.52, .26), sun.Room(.60, .61), name.Room(.46, .72) };
        }

        private void Landscape()
        {
            // G–C–E. Let the first open string ring before the answering grace notes.
            Strings(0, 4.6, .28, 36, 43, 52, 62);
            Pluck(.16, 55, .29, -.24);
            Pluck(.83, 60, .24, -.10, 1.7);
            Pluck(1.30, 64, .25, .18);
            Pluck(2.20, 69, .13, .34);
            Pluck(2.26, 72, .07, .40);
            Pluck(2.31, 67, .26, .14);
            Pluck(3.20, 62, .21, -.21, 1.98);
            Wash(2.9, 1.08, .085, true);

            // The shuttle crosses the embroidered hills in alternating directions.
            Strings(3.64, 2.63, .39, 33, 45, 52, 60, 67);
            Strings(5.68, 2.56, .43, 29, 41, 48, 57, 64);
            Drum(4, .54, 73);
            Drum(6, .59, 73);
            int[] weave = { 57, 60, 64, 67, 69, 67, 64, 60, 53, 57, 60, 64, 69, 72, 69, 67 };
            for (int i = 0; i < weave.Length; i++)
                Pluck(4 + .25 * i + .009 * Noise(), weave[i], i % 4 == 0 ? .245 : .15, .48 * Math.Sin(i * .46));

            // Three drum calls, one for each rising sun.
            Strings(7.62, 1.88, .5, 36, 48, 55, 64, 67);
            Strings(9.04, 1.77, .51, 33, 45, 57, 64, 72);
            Strings(10.37, 1.82, .56, 29, 41, 57, 65, 76);
            int[] calls = { 60, 64, 67, 64, 67, 72, 67, 72, 76 };
            for (int i = 0; i < 3; i++)
            {
                double at = 8 + i * 4.0 / 3;
                Drum(at, .77 + .06 * i, 65);
                Drum(at + .87, .33, 105);
                Pluck(at, calls[3 * i], .31, -.24);
                Pluck(at + .34, calls[3 * i + 1], .23, .07);
                Pluck(at + .66, calls[3 * i + 2], .24, .35, i == 0 ? 1.95 : .32);
            }

            // Suspended dominant. The entire mix, including reflections, ends at 15s.
            Strings(11.64, 3.33, .65, 31, 43, 50, 60, 67, 74);
            Wash(11.93, 2.95, .36, true);
            for (int i = 0; i < 15; i++)
            {
                double u = i / 15.0;
                Drum(12 + 2.85 * u * (1.5 - .5 * u), i % 4 == 0 ? .78 : .23 + .23 * u,
                    i % 4 == 0 ? 65 : 104 + Noise() * 5);
            }
            int[] flight = { 55, 57, 60, 62, 64, 67, 69, 72, 74, 76, 79 };
            for (int i = 0; i < flight.Length; i++)
                Pluck(13.56 + i * .106, flight[i], .20, -.5 + i * .10);
        }

        private void Sunrise()
        {
            Drum(0, 1.31, 62);
            Drum(.037, .61, 95);
            Wash(0, 1.78, .58, false);
            Strings(.005, 1.87, .86, 36, 43, 48, 55, 64, 67, 74);
            int[] gliss = { 48, 55, 60, 64, 67, 72, 76, 79 };
            for (int i = 0; i < gliss.Length; i++)
                Pluck(.02 + .04 * i, gliss[i], .41 - .023 * i, -.54 + .14 * i);
        }

        private void Resolve()
        {
            Drum(0, .86, 68);
            Strings(0, 3.59, .55, 36, 48, 55, 64, 69, 72);
            Pluck(.02, 67, .43, -.17);
            Pluck(.54, 72, .36, .09, 1.96);
            Pluck(.99, 76, .34, .31);
            Pluck(1.57, 74, .16, .18);
            Pluck(1.71, 72, .28, -.1);
            Pluck(1.76, 60, .19, -.24);
            Wash(1.72, 1.7, .11, false);
        }

        private double Noise()
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return seed / 2147483648.0 - 1;
        }

        private static double Hz(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);
        private static int Start(double at) => (int)(Rate * at);
        private int Count(int first, double duration) => Math.Min(stereo.Length / 2 - first, Start(duration));

        private void Add(int frame, double value, double pan)
        {
            stereo[2 * frame] += (float)(value * (1 - pan));
            stereo[2 * frame + 1] += (float)(value * (1 + pan));
        }

        // A plucked string delay line with fractional tuning and frequency dependent decay.
        private void Pluck(double at, int note, double level, double pan, double bend = 0)
        {
            double period = Rate / Hz(note);
            int size = (int)Math.Ceiling(period);
            var delay = new double[size + 1];
            double step = Tau / period, displacement = .14 + .028 * Noise();
            for (int j = 0; j < size; j++)
            {
                // Pluck position suppresses selected partials. A short, brighter pick attack remains.
                for (int h = 1; h <= 13; h++)
                    delay[j] += Math.Sin(step * h * j) * Math.Sin(h * displacement * Math.PI) / (h * Math.Pow(h, .36));
                delay[j] += Noise() * .086;
            }
            int start = Start(at), length = Count(start, 2.47), write = size;
            double decay = Math.Exp(-period * 2.12 / Rate), previous = 0;
            double press = period * (1 - Math.Pow(2, -bend / 12));
            for (int i = 0; i < length; i++)
            {
                // The string relaxes just after the pick releases.
                double read = write - period + .5 + .003 * period * Math.Max(0, 1 - i / (.088 * Rate));
                // Pressing behind the bridge bends a sustained note up, then releases it.
                if (press > 0)
                {
                    double arm = Math.Max(0, Math.Min(1, Math.Min((i - .17 * Rate) / (.17 * Rate),
                        (.69 * Rate - i) / (.25 * Rate))));
                    read += press * arm * arm * (3 - 2 * arm);
                }
                if (read < 0) read += delay.Length;
                int n = (int)read;
                double next = delay[n] + (read - n) * (delay[(n + 1) % delay.Length] - delay[n]);
                double signal = .5 * decay * (previous + next);
                delay[write] = signal;
                previous = next;
                write = (write + 1) % delay.Length;
                double envelope = Math.Min(1, Math.Min(i / 88.0, (length - 1 - i) / 3700.0));
                Add(start + i, level * signal * envelope, pan);
            }
        }

        // Three slightly independent bows per pitch, with overlapping dynamic swells.
        private void Strings(double at, double duration, double level, params int[] notes)
        {
            foreach (int note in notes)
            for (int voice = -1; voice <= 1; voice++)
            {
                int start = Start(at + .035 * (1 + Noise())), count = Count(start, duration);
                double pitch = Hz(note) * (1 + voice * .0029 + Noise() * .00052);
                double pan = voice * .36 + Noise() * .12;
                double phase = Noise() * Math.PI, bow = Noise() * Math.PI;
                double tremolo = Tau * (4.18 + Noise() * .72) / Rate;
                double attack = .21 * count * (1 + .22 * Noise());
                double gain = level * .25 / Math.Sqrt(notes.Length);
                for (int i = 0; i < count; i++)
                {
                    double wavering = Math.Sin(bow + i * tremolo);
                    phase += Tau * pitch / Rate * (1 + wavering * .0027);
                    double e = Math.Min(1, Math.Min(i / attack, (count - 1 - i) / (.28 * count)));
                    double signal = Math.Sin(phase) + .44 * Math.Sin(phase * 2 + .16) +
                        .24 * Math.Sin(phase * 3 + .31) + .105 * Math.Sin(phase * 5) + .037 * Math.Sin(phase * 8);
                    Add(start + i, gain * e * e * (3 - 2 * e) * signal * (.94 + .06 * wavering), pan);
                }
            }
        }

        private void Drum(double at, double level, double hz)
        {
            int start = Start(at), count = Count(start, .89);
            double phase = 0, stick = 1, bend = .57, skin = 0;
            double decay = Math.Exp(-6.5 / Rate);
            for (int i = 0; i < count; i++)
            {
                phase += Tau * hz / Rate * (1 + bend);
                skin += .31 * (Noise() - skin);
                double body = Math.Sin(phase) + .39 * Math.Sin(1.59 * phase) + .21 * Math.Sin(2.14 * phase);
                double envelope = Math.Min(1, Math.Min(i / 114.0, (count - 1 - i) / 1600.0));
                Add(start + i, level * envelope * (body + stick * skin * 1.73), 0);
                stick *= .9988;
                bend *= .9982;
                level *= decay;
            }
        }

        private void Wash(double at, double duration, double level, bool rise)
        {
            int start = Start(at), count = Count(start, duration);
            double low = 0, high = 0;
            for (int i = 0; i < count; i++)
            {
                double u = i / (double)count, v = rise ? u : 1 - u;
                high += (.15 + v * .38) * (Noise() - high);
                low += .087 * (high - low);
                double edge = Math.Min(1, Math.Min(i / 680.0, (count - 1 - i) / 2600.0));
                Add(start + i, level * v * v * (high - low) * edge, (u - .5) * .6);
            }
        }

        private float[] Room(double peak, double tail)
        {
            // Unequal cross-channel reflections disperse the dry transients.
            double max = .001;
            double[] dc = new double[2];
            for (int i = 0; i < stereo.Length; i++)
            {
                if (i >= 2851) stereo[i] += stereo[i - 2851] * .21f;
                if (i >= 4981) stereo[i] += stereo[i - 4981] * .16f;
                if (i >= 7793) stereo[i] += stereo[i - 7793] * .11f;
                if (i >= 13103) stereo[i] += stereo[i - 13103] * .09f;
                dc[i & 1] += .002 * (stereo[i] - dc[i & 1]);
                stereo[i] = (float)Math.Tanh((stereo[i] - dc[i & 1]) * .82);
                max = Math.Max(max, Math.Abs(stereo[i]));
            }
            for (int i = 0; i < stereo.Length; i++)
                stereo[i] *= (float)(peak / max * Math.Min(1, (stereo.Length - 1 - i) / (Rate * 2 * tail)));
            return stereo;
        }
    }
}
