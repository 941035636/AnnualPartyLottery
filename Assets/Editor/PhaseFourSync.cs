using UnityEditor;
using UnityEngine;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseFourSync
    {
        public static void WireMain()
        {
            PhaseFourEnergy.WireMain();
            var profile = AssetDatabase.LoadAssetAtPath<EnergyChargeProfile>("Assets/Artwork/Energy/Energy Profile.asset");
            if (profile.rotation.length == 4 && Mathf.Approximately(profile.chargeSeconds, 5))
            {
                var defaults = ScriptableObject.CreateInstance<EnergyChargeProfile>();
                profile.chargeSeconds = defaults.chargeSeconds;
                profile.rotationAxis = defaults.rotationAxis;
                profile.rotation = defaults.rotation;
                profile.energy = defaults.energy;
                profile.text = defaults.text;
                profile.card = defaults.card;
                profile.orb = defaults.orb;
                profile.emission = defaults.emission;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }

            const string prefabPath = "Assets/Prefabs/LotteryEnergy.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var sparks = root.GetComponentInChildren<ParticleSystem>(true);
                var main = sparks.main;
                var trails = sparks.trails;
                var velocity = sparks.velocityOverLifetime;
                if (main.simulationSpace != ParticleSystemSimulationSpace.World || !trails.worldSpace || velocity.enabled)
                {
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    trails.worldSpace = true;
                    velocity.enabled = false;
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void BuildWindows() => PhaseOne.BuildWindowsTo("Builds/Phase4.4");
    }
}
