using UnityEngine;

namespace AnnualPartyLottery
{
    public sealed class GalaRing : MonoBehaviour
    {
        private Quaternion tilt;
        private LineRenderer path;
        private float strength;

        public void Initialize(Material material, float radius, Vector3 inclination, float strength)
        {
            tilt = Quaternion.Euler(inclination);
            path = gameObject.AddComponent<LineRenderer>();
            this.strength = strength;
            path.useWorldSpace = false;
            path.positionCount = 97;
            path.widthMultiplier = .046f;
            path.sharedMaterial = material;
            var color = new Gradient();
            color.SetKeys(new[]
            {
                new GradientColorKey(new Color(.93f, .39f, .11f), 0),
                new GradientColorKey(new Color(1, .84f, .48f), .69f),
                new GradientColorKey(new Color(1, .95f, .75f), .82f),
                new GradientColorKey(new Color(.93f, .39f, .11f), 1)
            }, new[]
            {
                new GradientAlphaKey(.16f * strength, 0),
                new GradientAlphaKey(.22f * strength, .56f),
                new GradientAlphaKey(strength, .82f),
                new GradientAlphaKey(.16f * strength, 1)
            });
            path.colorGradient = color;
            for (int i = 0; i < path.positionCount; i++)
            {
                float angle = Mathf.PI * 2 * i / (path.positionCount - 1);
                path.SetPosition(i, radius * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
            }
            SetPose(Quaternion.identity, 1);
        }

        public void SetPose(Quaternion pose, float glow, float expansion = 1)
        {
            transform.localRotation = pose * tilt;
            transform.localScale = Vector3.one * expansion;
            path.widthMultiplier = .018f + strength * glow * .059f;
        }
    }
}
