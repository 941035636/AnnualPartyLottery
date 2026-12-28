namespace AnnualPartyLottery
{
    internal enum CeremonyPhase { Idle, Gathering, Charging, Peak, Compressing, Saving, Burst, Results, Protected }
    internal enum PrizeShape { Sphere = 1, Galaxy, Constellation, Vortex }

    internal interface IAwardCeremony
    {
        string Theme { get; }
        PrizeShape Shape { get; }
        float GatherSeconds { get; }
        float ChargeSeconds { get; }
        float PeakSeconds { get; }
        float FocusSeconds { get; }
        float BurstSeconds { get; }
        float RevealSeconds { get; }
        int ResultColumns { get; }
        float ResultStagger { get; }
    }

    internal static class AwardCeremonies
    {
        // Ten blank plaques finish assembling at 11.1 s. Commit at 12.5 s,
        // then let the live result layer follow the four seconds of flips.
        internal const float PlaqueRevealSeconds = 4f;
        private static readonly IAwardCeremony Fourth = new Cue(PrizeShape.Sphere, "鎏金聚福",
            3.3f, 5, 2.8f, 1.4f, 0, PlaqueRevealSeconds, 5, .215f);
        internal static readonly IAwardCeremony ClassicFourth =
            new Cue(PrizeShape.Sphere, "鎏金聚福", 3, 4.5f, 1.5f, .8f, 1, 1.7f, 5, .075f);
        // RiverJourney is authored at 30 fps. The live lake takes over by 9.25 s.
        // Commit at frame 432 and hand off to the live names at 476.
        // These are elapsed seconds; the decoder never advances the draw.
        private static readonly IAwardCeremony Third = new Cue(PrizeShape.Galaxy, "星河揽运",
            3.3f, 6.7f, 119f / 30, 13f / 30, 44f / 30, 2.7f, 4, .15f);
        private static readonly IAwardCeremony Second = new Cue(PrizeShape.Constellation, "五福临门", 4, 8, 3, 1, 1, 3, 5, .28f);
        private static readonly IAwardCeremony First = new Cue(PrizeShape.Vortex, "三羊开泰", 4, 8, 3, 1, 1, 4, 1, 0);

        internal static IAwardCeremony ForAward(string id) =>
            id == "first" ? First : id == "second" ? Second : id == "third" ? Third : Fourth;

        private sealed class Cue : IAwardCeremony
        {
            public string Theme { get; }
            public PrizeShape Shape { get; }
            public float GatherSeconds { get; }
            public float ChargeSeconds { get; }
            public float PeakSeconds { get; }
            public float FocusSeconds { get; }
            public float BurstSeconds { get; }
            public float RevealSeconds { get; }
            public int ResultColumns { get; }
            public float ResultStagger { get; }

            internal Cue(PrizeShape shape, string theme, float gather, float charge, float peak,
                float focus, float burst, float reveal, int columns, float stagger)
            {
                Shape = shape;
                Theme = theme;
                GatherSeconds = gather;
                ChargeSeconds = charge;
                PeakSeconds = peak;
                FocusSeconds = focus;
                BurstSeconds = burst;
                RevealSeconds = reveal;
                ResultColumns = columns;
                ResultStagger = stagger;
            }
        }
    }
}
