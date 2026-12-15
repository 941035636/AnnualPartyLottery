using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    public sealed class UiKit
    {
        public static readonly Color Gold = new Color32(232, 196, 119, 255);
        public static readonly Color Ivory = new Color32(255, 239, 201, 255);
        public static readonly Color Muted = new Color32(247, 213, 176, 255);
        public static readonly Color Surface = new Color32(54, 13, 21, 239);
        public static readonly Color Insets = new Color32(32, 7, 14, 230);
        public static readonly Color Line = new Color32(174, 122, 75, 170);
        public static readonly Rect ScreenRect = new Rect(0, 0, 1, 1);

        private readonly TMP_FontAsset font;

        public UiKit(TMP_FontAsset font)
        {
            this.font = font;
        }

        public static Rect Area(float x, float y, float width, float height) => new Rect(x / 1920, y / 1080, width / 1920, height / 1080);
        public static Rect Part(float x, float y, float width, float height) => new Rect(x, y, width, height);

        public static RectTransform Place(Transform parent, string name, Rect area)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Fit(rect, area);
            return rect;
        }

        public static void Fit(RectTransform rect, Rect area)
        {
            rect.anchorMin = new Vector2(area.xMin, 1 - area.yMax);
            rect.anchorMax = new Vector2(area.xMax, 1 - area.yMin);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image Fill(Transform parent, string name, Rect area, Color color)
        {
            var image = Place(parent, name, area).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static RectTransform Card(Transform parent, string name, Rect area, Color fill)
        {
            var card = SurfaceImage(parent, name, area, Line).rectTransform;
            var face = SurfaceImage(card, "Surface", ScreenRect, fill).rectTransform;
            face.offsetMin = new Vector2(1, 1);
            face.offsetMax = new Vector2(-1, -1);
            return card;
        }

        public static GalaSurface SurfaceImage(Transform parent, string name, Rect area, Color color)
        {
            var image = Place(parent, name, area).gameObject.AddComponent<GalaSurface>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static void Glow(Transform parent, string name, Rect area, Color tint)
        {
            var glow = Place(parent, name, area).gameObject.AddComponent<GalaGlow>();
            glow.color = tint;
            glow.raycastTarget = false;
        }

        public static TMP_Text Gild(TMP_Text label, float tracking = 2)
        {
            var light = new Color32(255, 249, 221, 255);
            var low = new Color32(234, 170, 73, 255);
            label.color = Color.white;
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(light, new Color32(255, 235, 175, 255), low,
                new Color32(251, 196, 91, 255));
            label.characterSpacing = tracking;
            return label;
        }

        public TMP_Text Label(Transform parent, string name, Rect area, string value, int size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool wrap = false)
        {
            var label = Place(parent, name, area).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.fontSizeMin = Mathf.Max(12, size / 3);
            label.fontSizeMax = size;
            label.fontStyle = size >= 35 ? FontStyles.Bold : FontStyles.Normal;
            label.enableAutoSizing = true;
            label.enableWordWrapping = wrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = align;
            label.color = color;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }

        public Button Button(Transform parent, string name, Rect area, string title, bool primary, out TMP_Text label)
        {
            var border = Card(parent, name, area, Insets);
            var face = border.Find("Surface").GetComponent<GalaSurface>();
            face.Style(13, primary ? new Color(.77f, .56f, .30f) : new Color(.65f, .46f, .47f));
            border.GetComponent<GalaSurface>().color = primary ? Ivory : Line;
            face.color = Color.white;
            face.raycastTarget = true;
            var button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = primary ? new Color(1, .92f, .67f) : new Color(.31f, .095f, .115f);
            colors.highlightedColor = primary ? Ivory : (Color)new Color32(112, 49, 44, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary ? (Color)new Color32(197, 140, 74, 255) : Insets;
            colors.disabledColor = primary ? new Color32(150, 113, 106, 255) : new Color32(56, 30, 35, 255);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            label = Label(border, "Caption", Part(.06f, .05f, .88f, .9f), title, primary ? 39 : 28,
                primary ? (Color)new Color32(51, 12, 17, 255) : Ivory);
            label.fontStyle = FontStyles.Bold;
            return button;
        }

        public Button Button(Transform parent, string name, Rect area, string title, bool primary = false) =>
            Button(parent, name, area, title, primary, out _);

        public RawImage Picture(Transform parent, string name, Rect area) =>
            Place(parent, name, area).gameObject.AddComponent<RawImage>();

        public static void Display(RawImage image, Texture texture, float frameAspect, bool crop = false,
            float horizontalAnchor = .5f)
        {
            image.raycastTarget = false;
            image.texture = texture;
            image.enabled = texture != null;
            if (texture == null)
                return;

            float aspect = texture.width / (float)texture.height;
            if (crop)
            {
                var width = Mathf.Min(1, frameAspect / aspect);
                var height = Mathf.Min(1, aspect / frameAspect);
                image.uvRect = new Rect((1 - width) * horizontalAnchor, (1 - height) / 2, width, height);
                return;
            }

            var fitter = image.GetComponent<AspectRatioFitter>() ?? image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = aspect;
        }
    }
}
