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
        private static readonly IAwardCeremony Fourth = new Cue(PrizeShape.Sphere, "鎏金聚福", 3, 4.5f, 1.5f, .8f, 1, 1.7f, 5, .075f);
        private static readonly IAwardCeremony Third = new Cue(PrizeShape.Galaxy, "星河揽福", 3.3f, 5.4f, 1.4f, .8f, 1.1f, 2, 4, .11f);
        private static readonly IAwardCeremony Second = new Cue(PrizeShape.Constellation, "五福临门", 3.6f, 5.6f, 1.25f, 1.35f, 1, 3.2f, 5, .47f);
        private static readonly IAwardCeremony First = new Cue(PrizeShape.Vortex, "万众归一", 4, 5.9f, 1.55f, 1.85f, 1.3f, 3.4f, 1, 0);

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
