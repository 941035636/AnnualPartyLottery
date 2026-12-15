using UnityEditor;
using UnityEngine;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseFourStorm
    {
        public static void PrepareProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<EnergyChargeProfile>("Assets/Artwork/Energy/Energy Profile.asset");
            if (profile.orb.length != 7 || !Mathf.Approximately(profile.orb.Evaluate(.4f), .10f)) return;
            var defaults = ScriptableObject.CreateInstance<EnergyChargeProfile>();
            profile.orb = defaults.orb;
            profile.emission = defaults.emission;
            profile.pulseInterval = defaults.pulseInterval;
            profile.pulseDuration = defaults.pulseDuration;
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        public static void BuildWindows() => PhaseOne.BuildWindowsTo("Builds/Phase4.5");
    }
}
