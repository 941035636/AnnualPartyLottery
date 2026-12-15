using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace AnnualPartyLottery.Editor
{
    public static class PhaseZero
    {
        public const string MainScene = "Assets/Scenes/Main.unity";
        private const string FontPath = "Assets/Fonts/NotoSansSC.ttf";
        private const string FontAssetPath = "Assets/Fonts/NotoSansSC SDF.asset";
        private static readonly Color Gold = new Color32(232, 196, 119, 255);
        private static readonly Color PaleGold = new Color32(255, 240, 181, 255);

        [MenuItem("AnnualPartyLottery/Create Main Scene")]
        public static void CreateMain()
        {
            if (File.Exists(MainScene))
                throw new InvalidOperationException("Main already exists. Open the saved scene to edit it.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                if (source == null)
                    throw new InvalidOperationException("Noto Sans SC font import is missing.");

                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA,
                    1024, 1024, AtlasPopulationMode.Dynamic, true);
                if (font == null)
                    throw new InvalidOperationException("The Chinese TMP font could not be created.");

                font.name = "NotoSansSC SDF";
                font.material.name = font.name + " Material";
                font.atlasTexture.name = font.name + " Atlas";
                AssetDatabase.CreateAsset(font, FontAssetPath);
                AssetDatabase.AddObjectToAsset(font.material, font);
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
                AssetDatabase.SaveAssets();
            }

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(21, 4, 9, 255);
            camera.transform.position = new Vector3(0, 0, -10);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var stage = Place("Stage", canvas.transform, Vector2.zero, Vector2.zero);
            var fitter = stage.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;

            var welcome = Place("WelcomePanel", stage, Vector2.zero, Vector2.zero);
            welcome.anchorMin = Vector2.zero;
            welcome.anchorMax = Vector2.one;
            var background = welcome.gameObject.AddComponent<Image>();
            background.color = new Color32(101, 8, 16, 255);
            background.raycastTarget = false;

            Rule("Top Rule", welcome, new Vector2(0.5f, 0.83f), new Vector2(1520, 2));
            Rule("Title Rule", welcome, new Vector2(0.5f, 0.485f), new Vector2(200, 2));
            Rule("Bottom Rule", welcome, new Vector2(0.5f, 0.17f), new Vector2(1520, 2));
            Label("Annual Title", welcome, new Vector2(0.5f, 0.59f), new Vector2(1450, 168),
                font, "2027年会盛典", 112, PaleGold);
            Label("Lottery Title", welcome, new Vector2(0.5f, 0.412f), new Vector2(720, 92),
                font, "幸运大抽奖", 52, Gold);
            Label("Rehearsal", welcome, new Vector2(0.84f, 0.775f), new Vector2(140, 50),
                font, "彩排", 29, Gold);

            if (!EditorSceneManager.SaveScene(scene, MainScene))
                throw new InvalidOperationException("Could not save Main.");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            PlayerSettings.productName = "AnnualPartyLottery";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            AssetDatabase.SaveAssets();
        }

        public static void BuildWindows()
        {
            var output = Path.GetFullPath("Builds/Phase0/年会抽奖.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new[] { MainScene }, output,
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build failed ({report.summary.totalErrors} errors).");

            File.Copy("Assets/Fonts/OFL.txt", Path.Combine(Path.GetDirectoryName(output), "NotoSansSC-OFL.txt"), true);
            Debug.Log($"Phase 0 Windows build succeeded: {output}");
        }

        private static RectTransform Place(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Rule(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            var rule = PlaceOnStage(name, parent, anchor, size).gameObject.AddComponent<Image>();
            rule.color = new Color32(232, 196, 119, 120);
            rule.raycastTarget = false;
        }

        private static void Label(string name, Transform parent, Vector2 anchor, Vector2 size,
            TMP_FontAsset font, string value, float fontSize, Color color)
        {
            var text = PlaceOnStage(name, parent, anchor, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMin = 1;
            text.fontSizeMax = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
        }

        private static RectTransform PlaceOnStage(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            var rect = Place(name, parent, anchor, Vector2.zero);
            var half = new Vector2(size.x / 1920, size.y / 1080) * 0.5f;
            rect.anchorMin = anchor - half;
            rect.anchorMax = anchor + half;
            return rect;
        }
    }
}
