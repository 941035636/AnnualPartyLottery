using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseThree
    {
        public static void WireMain()
        {
            var scene = EditorSceneManager.OpenScene(PhaseZero.MainScene);
            var stage = GameObject.Find("Canvas/Stage").transform;
            foreach (var node in new[] { "WelcomePanel", "Gala Screens" })
            {
                var prior = stage.Find(node);
                if (prior != null)
                    Object.DestroyImmediate(prior.gameObject);
            }
            Object.FindObjectOfType<EventSystem>().sendNavigationEvents = false;
            var screen = UiKit.Place(stage, "Gala Screens", UiKit.ScreenRect).gameObject.AddComponent<GalaScreens>();
            screen.Build(Object.FindObjectOfType<AppManager>(),
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NotoSansSC SDF.asset"),
                ImportArtwork("Assets/Artwork/GalaBackdrop.png"), ImportArtwork("Assets/Artwork/PrizePlaceholder.png"),
                ImportArtwork("Assets/Artwork/WelcomeBackdrop.png"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void BuildWindows() => PhaseOne.BuildWindowsTo("Builds/Phase3");

        private static Texture2D ImportArtwork(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.npotScale != TextureImporterNPOTScale.None || importer.mipmapEnabled)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
