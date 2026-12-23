using System;
namespace AnnualPartyLottery.Editor
{
    public static class StageBuild
    {
        public static void Build() => PhaseOne.BuildWindowsTo(Environment.GetEnvironmentVariable("GOLDEN_PLAYER"));
    }
}
