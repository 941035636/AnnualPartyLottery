using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseFourEnergy
    {
        private const string Artwork = "Assets/Artwork/Energy";
        private const string Prefab = "Assets/Prefabs/LotteryEnergy.prefab";

        public static void WireMain()
        {
            PhaseFour.WireMain();
            EnsureFolder("Assets/Artwork", "Energy");
            EnsureFolder("Assets", "Prefabs");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab) ?? BuildPrefab();
            var sphere = Object.FindObjectOfType<NameSphere>();
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, sphere.transform);
            sphere.BindEnergy(placed.GetComponent<LotteryEnergyEffectController>());
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void BuildWindows() => PhaseOne.BuildWindowsTo("Builds/Phase4.3");

        private static GameObject BuildPrefab()
        {
            var profile = AssetDatabase.LoadAssetAtPath<EnergyChargeProfile>(Artwork + "/Energy Profile.asset");
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<EnergyChargeProfile>();
                AssetDatabase.CreateAsset(profile, Artwork + "/Energy Profile.asset");
            }
            var orbMaterial = MaterialAsset("Energy Core", "AnnualPartyLottery/EnergyOrb", 0);
            var spark = MaterialAsset("Centrifugal Spark", "AnnualPartyLottery/GalaGold", 1);
            var ribbon = MaterialAsset("Gold Energy Ribbon", "AnnualPartyLottery/GalaGold", 2);
            var root = new GameObject("Lottery Energy Stage") { layer = 30 };
            var effect = root.AddComponent<LotteryEnergyEffectController>();
            var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
            core.name = "HDR Plasma and Shockwave";
            core.layer = root.layer;
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0, 0, -.05f);
            core.transform.localScale = Vector3.one * 7.65f;
            var renderer = core.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = orbMaterial;
            renderer.enabled = false;
            var sparks = new GameObject("Tangential Gold Sparks", typeof(ParticleSystem)) { layer = root.layer };
            sparks.transform.SetParent(root.transform, false);
            var stream = sparks.GetComponent<ParticleSystem>();
            ConfigureStream(stream, spark, profile.maxParticles);
            effect.Bind(profile, renderer, stream, ribbon);
            var result = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return result;
        }

        private static void ConfigureStream(ParticleSystem stream, Material spark, int maxParticles)
        {
            stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = stream.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var source = stream.emission;
            source.enabled = false;
            var shape = stream.shape;
            shape.enabled = false;
            var limit = stream.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 12;
            limit.dampen = .16f;
            var noise = stream.noise;
            noise.enabled = true;
            noise.strength = .28f;
            noise.frequency = .6f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var sizes = stream.sizeOverLifetime;
            sizes.enabled = true;
            sizes.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var color = stream.colorOverLifetime;
            color.enabled = true;
            var gold = new Gradient();
            gold.SetKeys(new[] { new GradientColorKey(Color.white, 0),
                new GradientColorKey(new Color(1, .62f, .3f), 1) }, new[] { new GradientAlphaKey(1, 0),
                new GradientAlphaKey(.75f, .39f), new GradientAlphaKey(0, 1) });
            color.color = gold;
            var trails = stream.trails;
            trails.enabled = true;
            trails.worldSpace = true;
            trails.ratio = .69f;
            trails.lifetime = .20f;
            trails.minVertexDistance = .13f;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .06f));
            trails.dieWithParticles = true;
            var output = stream.GetComponent<ParticleSystemRenderer>();
            output.sharedMaterial = spark;
            output.trailMaterial = spark;
            output.renderMode = ParticleSystemRenderMode.Stretch;
            output.lengthScale = 1.7f;
            output.velocityScale = .075f;
        }

        private static Material MaterialAsset(string label, string shader, float mode)
        {
            var path = Artwork + "/" + label + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;
            var material = new Material(Shader.Find(shader)) { name = label };
            if (mode > 0) material.SetFloat("_Particle", mode);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
