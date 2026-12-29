using TMPro;
using UnityEngine;

namespace AnnualPartyLottery
{
    internal sealed class NameCard
    {
        private static readonly int Tint = Shader.PropertyToID("_Color");
        private static readonly Color NearGold = new Color32(255, 236, 166, 255);
        private static readonly Color FarGold = new Color32(255, 194, 88, 255);
        private readonly Transform root;
        private readonly TextMeshPro label;
        private readonly MeshRenderer plate;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private Color textColor, plateColor;

        public NameCard(Transform parent, TMP_FontAsset font, Material material, Mesh quad, int layer, bool withPlate = true)
        {
            root = new GameObject("Name Card") { layer = layer }.transform;
            root.SetParent(parent, false);
            if (withPlate)
            {
                var panel = new GameObject("Gold Backplate", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
                panel.transform.SetParent(root, false);
                panel.GetComponent<MeshFilter>().sharedMesh = quad;
                plate = panel.GetComponent<MeshRenderer>();
                plate.sharedMaterial = material;
                plate.sortingOrder = 0;
            }

            var text = new GameObject("Participant Name") { layer = layer };
            text.transform.SetParent(root, false);
            text.transform.localPosition = new Vector3(0, 0, -.018f);
            label = text.AddComponent<TextMeshPro>();
            label.font = font;
            label.fontStyle = FontStyles.Bold;
            // Multiply the depth tint by a soft gold gradient along each glyph.
            var lowerEdge = new Color32(249, 199, 122, 255);
            label.colorGradient = new VertexGradient(Color.white, Color.white, lowerEdge, lowerEdge);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 1.25f;
            label.fontSizeMax = 3.4f;
            label.fontSize = 3.4f;
            label.rectTransform.sizeDelta = new Vector2(1.02f, .37f);
            label.richText = false;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.sortingOrder = 0;
        }

        public string ParticipantId { get; private set; }
        public string DisplayName => label.text;
        public Vector3 Position => root.localPosition;
        internal Vector2 InkSize { get; private set; }
        internal void Turn(float degrees) => root.localRotation = Quaternion.Euler(0,0,degrees);

        internal void Impression(Participant person)
        {
            SetPerson(person);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(1.02f, label.text.Length * .21f), .37f);
        }

        public void SetPerson(Participant participant)
        {
            ParticipantId = participant.Id;
            if (label.text != participant.Name)
                label.text = participant.Name;
        }

        public void Active(bool active) => root.gameObject.SetActive(active);

        // Measure once per roster. The font auto-fits, so equal character counts
        // need not have equal bounds. Leave room for longer unbroken names too.
        internal Vector2 MeasureStar()
        {
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(1.02f, label.text.Length * .21f), .37f);
            label.ForceMeshUpdate(true);
            Vector2 size = label.textBounds.size;
            // Noto Sans SC line metrics include leading above and below the ink.
            InkSize = new Vector2(Mathf.Max(.1f, size.x), Mathf.Max(.1f, size.y * .74f));
            return InkSize;
        }

        internal void PoseStar(Vector3 position, float scale, float inkOpacity, float depth)
        {
            root.localPosition = position;
            root.localScale = Vector3.one * scale;
            if (!label.enableVertexGradient) label.enableVertexGradient = true;
            var ink = Color.Lerp(NearGold, FarGold, depth);
            ink.a = inkOpacity;
            if (ink != textColor)
            {
                textColor = ink;
                label.color = ink;
            }
        }

        internal void PoseThread(Vector3 position, float scale, float opacity, float tint, float fold)
        {
            PoseStar(position, scale, opacity, tint);
            root.localScale = new Vector3(scale, scale * (1 - .83f * fold), scale);
        }

        public void Pose(Vector3 position, float scale, float fade, bool highlight, float textOpacity = 1,
            float cardOpacity = 1, float energy = 0)
        {
            root.localPosition = position;
            root.localScale = Vector3.one * scale;
            if (label.enableVertexGradient) label.enableVertexGradient = false;
            float opacity = highlight ? fade : Mathf.Round(fade * 12) / 12;
            var ink = highlight ? new Color(1, .98f, .85f, opacity) :
                new Color(1, .91f, .72f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, .88f, opacity)) * textOpacity);
            var baseTint = highlight ? new Color(.70f, .36f, .13f, opacity) :
                new Color(.42f + energy * .51f, .15f + energy * .24f, .09f, opacity * .95f * cardOpacity);
            if (textColor != ink)
            {
                textColor = ink;
                label.color = ink;
            }
            SetPlate(baseTint);
        }

        private void SetPlate(Color tint)
        {
            if (plate == null)
                return;
            bool visible = tint.a > .02f;
            if (plate.enabled != visible)
                plate.enabled = visible;
            if (visible && plateColor != tint)
            {
                plateColor = tint;
                properties.SetColor(Tint, tint);
                plate.SetPropertyBlock(properties);
            }
        }
    }
}
