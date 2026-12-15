using System;

namespace AnnualPartyLottery
{
    // Offline mono cues in the key of the existing Welcome and Winner tracks.
    // Each cue starts on a presentation event. No musical clock advances the draw.
    internal static class CeremonyScore
    {
        internal enum Cue { Gather, Charge, Burst, Reveal }
        internal const int Rate = 22050;
        private const double Tau = 2 * Math.PI;
        private static readonly double[,] Lengths =
        {
            { 3, 6.8, 1, 1.7 }, { 3.3, 7.6, 1.1, 2 }, { 3.6, 8.2, 1, 3.2 }, { 4, 9.3, 1.3, 3.4 }
        };
        // Semitones from middle C. The opening fragments recur at the reveal.
        private static readonly int[][] Motifs =
        {
            new[] { 0, 4, 7, 9, 12, 7, 9, 12, 16, 19 }, // two groups of five bells
            new[] { 7, 12, 16, 14, 9, 12, 16, 19 },      // rippling harp figure
            new[] { 0, 7, 4, 12, 16 },                  // five antiphonal calls
            new[] { -5, 0, 7, 4, 7, 12 }                // broad rising fanfare
        };

        internal static int Tier(string awardId) =>
            awardId == "first" ? 3 : awardId == "second" ? 2 : awardId == "third" ? 1 : 0;

        internal static float[] Render(int tier, Cue cue)
        {
            double span = Lengths[tier, (int)cue];
            var clip = new float[(int)(Rate * (span + (cue == Cue.Reveal ? .72 : .18)))];
            var motif = Motifs[tier];
            double peak;
            if (cue == Cue.Gather)
            {
                Pad(clip, 0, span, -12, .22);
                int steps = tier == 1 ? 16 : tier == 3 ? 6 : 10;
                for (int i = 0; i < steps; i++)
                {
                    double u = i / (double)steps;
                    Bell(clip, span * (.03 + u * (1.3 - .36 * u)),
                        motif[i % motif.Length], .18 + .16 * u, tier == 1 ? 1.28 : .86);
                }
                Air(clip, span * .29, span * .71, .30, true);
                peak = .31;
            }
            else if (cue == Cue.Charge)
            {
                // Tighten the drum spacing into a roll, then leave room for the impact.
                int hits = tier == 0 ? 24 : tier == 1 ? 30 : tier == 2 ? 25 : 32;
                int meter = tier == 1 ? 3 : tier == 2 ? 5 : 4;
                for (int i = 0; i < hits; i++)
                {
                    double u = i / (double)hits;
                    double at = (span - .38) * (1.58 * u - .58 * u * u);
                    bool downbeat = i % meter == 0;
                    Drum(clip, at, downbeat ? 74 : 118, (downbeat ? .66 : .27) * (.56 + .7 * u));
                    if (tier != 3 || downbeat)
                        Bell(clip, at, motif[i % motif.Length] - (u < .48 ? 12 : 0),
                            (tier == 1 ? .23 : .14) + .09 * u, .53);
                    if (downbeat && tier >= 2)
                        Pad(clip, at, 1.2, u < .55 ? -12 : -17, .24);
                }
                Air(clip, span * .39, span * .61 - .19, .63, true);
                peak = .46;
            }
            else if (cue == Cue.Burst)
            {
                Drum(clip, 0, 60, 1.12);
                Air(clip, 0, span, .85, false);
                Pad(clip, .008, span, -12, .53);
                int count = tier == 3 ? 9 : tier == 1 ? 8 : 5;
                for (int i = 0; i < count; i++)
                    Bell(clip, span * (.05 + i * .61 / count), motif[i % motif.Length], .29, .81);
                peak = tier == 3 ? .73 : .60;
            }
            else
            {
                Pad(clip, 0, span + .55, -12, .34);
                for (int i = 0; i < motif.Length; i++)
                {
                    double at = tier == 2 ? .47*i : span * (.07 + .77 * i / (motif.Length - 1));
                    Bell(clip, at, motif[i], .31, 1.05);
                    if (tier == 2) Bell(clip, at + .14, motif[i] + 7, .14, .59);
                    if (tier == 3)
                    {
                        Drum(clip, at, 84, .41);
                        Pad(clip, at, .84, motif[i] - 12, .28);
                    }
                }
                if (tier == 3)
                {
                    // Final cymbal wash, bass and a three-note major chord.
                    double at = span * .84;
                    Air(clip, at, 1.1, .48, false);
                    Drum(clip, at, 62, .69);
                    Bell(clip, at + .06, 16, .3, 1.2);
                    Bell(clip, at + .13, 19, .31, 1.2);
                }
                peak = .4;
            }

            double maximum = .001;
            for (int i = 0; i < clip.Length; i++)
            {
                if (i >= 3087) clip[i] += clip[i - 3087] * .19f;
                if (i >= 4675) clip[i] += clip[i - 4675] * .11f;
                maximum = Math.Max(maximum, Math.Abs(clip[i]));
            }
            double end = cue == Cue.Charge ? (span - .12) * Rate : clip.Length - 1;
            for (int i = 0; i < clip.Length; i++)
                clip[i] *= (float)(peak / maximum * Math.Min(1, Math.Max(0, end - i) / (Rate * .16)));
            return clip;
        }

        // The slightly stretched overtones decay faster than the resonating body.
        private static void Bell(float[] mix, double at, int note, double level, double length)
        {
            double hz = 261.6256 * Math.Pow(2, note / 12.0);
            Tone(mix, at, length, hz, level, .004, 4.7);
            Tone(mix, at, .63 * length, hz * 2.009, level * .43, .002, 5);
            Tone(mix, at, .27 * length, hz * 3.986, level * .16, .002, 5);
        }

        private static void Pad(float[] mix, double at, double length, int note, double level)
        {
            double hz = 261.6256 * Math.Pow(2, note / 12.0);
            Tone(mix, at, length, hz, level, .081, 1.8);
            Tone(mix, at, length, hz * 1.499, level * .58, .12, 1.7);
            Tone(mix, at, length, hz * 2.006, level * .45, .14, 2);
            Tone(mix, at, length, hz * 3.002, level * .16, .099, 2.7);
        }

        private static void Tone(float[] mix, double at, double length, double hz, double level, double attack, double decay)
        {
            // Recurrence avoids per-sample trigonometry and exponential calls at startup.
            double step = Tau * hz / Rate, k = 2 * Math.Cos(step), prev = 0, value = Math.Sin(step);
            double slope = Math.Exp(-decay / (Rate * length));
            int start = (int)(at * Rate), count = Math.Min(mix.Length - start, (int)(length * Rate));
            for (int i = 0; i < count; i++)
            {
                double envelope = Math.Min(1, Math.Min(i / (attack * Rate), (count - 1 - i) / (.063 * Rate)));
                mix[start + i] += (float)(value * level * envelope);
                double next = k * value - prev;
                prev = value;
                value = next;
                level *= slope;
            }
        }

        private static void Drum(float[] mix, double at, double hz, double level)
        {
            double phase = 0, step = Tau * hz / Rate, bend = step * 2.8;
            int start = (int)(at * Rate), count = Math.Min(mix.Length - start, Rate / 2);
            for (int i = 0; i < count; i++)
            {
                phase += step + bend;
                bend *= .998;
                mix[start + i] += (float)(Math.Sin(phase) * level * Math.Min(1, i / 63.0));
                level *= .99935;
            }
        }

        private static void Air(float[] mix, double at, double length, double level, bool rising)
        {
            // Two filters shape deterministic noise. This never touches the application's random source.
            uint state = 0x68ace55u;
            double low = 0, high = 0;
            int start = (int)(at * Rate), count = Math.Min(mix.Length - start, (int)(length * Rate));
            for (int i = 0; i < count; i++)
            {
                double u = i / (double)count, strength = rising ? u * u : (1 - u) * (1 - u);
                state = unchecked(state * 1664525u + 1013904223u);
                high += (.11 + .39 * strength) * ((state / 2147483648.0 - 1) - high);
                low += .044 * (high - low);
                double edge = Math.Min(1, Math.Min(i / 160.0, (count - 1 - i) / 1840.0));
                mix[start + i] += (float)((high - low) * level * strength * edge);
            }
        }
    }
}
