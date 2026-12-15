using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseFour
    {
        public static void WireMain()
        {
            PhaseThree.WireMain();
            var scene = EditorSceneManager.GetActiveScene();
            foreach (var name in new[] { "Lottery3DWorld", "Gala Audio" })
            {
                var previous = GameObject.Find(name);
                if (previous != null)
                    Object.DestroyImmediate(previous);
            }
            var world = new GameObject("Lottery3DWorld");
            world.transform.position = new Vector3(1000, 0, 0);
            var camera = new GameObject("Name Sphere Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(world.transform, false);
            camera.transform.localPosition = new Vector3(0, 0, -10.6f);
            camera.depth = -10;
            camera.fieldOfView = 29;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.nearClipPlane = .2f;
            camera.farClipPlane = 30;
            camera.enabled = false;
            Camera.main.cullingMask &= ~(1 << 30);
            var sphere = world.AddComponent<NameSphere>();
            sphere.Bind(camera, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NotoSansSC SDF.asset"),
                Shader.Find("AnnualPartyLottery/GalaGold"), Shader.Find("AnnualPartyLottery/GalaOutput"));

            var audio = new GameObject("Gala Audio").AddComponent<GalaAudio>();
            audio.Bind(Audio("Welcome"), Audio("Rolling"), Audio("Winner"));
            Object.FindObjectOfType<GalaScreens>().BindShowEffects(sphere, audio);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static AudioClip Audio(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + name + ".wav");

        public static void BuildWindows() => PhaseOne.BuildWindowsTo("Builds/Phase4");

        public static void BuildVisualPolishWindows() => PhaseOne.BuildWindowsTo("Builds/Phase4.1");

        public static void BuildFinalVisualWindows() => PhaseOne.BuildWindowsTo("Builds/Phase4.2");
    }
}
