using UnityEngine;

namespace AnnualPartyLottery
{
    // Decorative light behind the real name pool. Coordinates are in the idle
    // camera's local space, so the small camera rise during gathering carries through.
    internal sealed class IdleStarlight : System.IDisposable
    {
        const int Stars = 74, Streams = 5, Segments = 16;
        const int Quads = Stars * 4 + Streams * (Segments * 2 + 4);
        static readonly Color Gold = new Color(1, .66f, .19f);
        static readonly Color Pearl = new Color(1, .91f, .67f);
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Vector3[] points = new Vector3[Quads * 4];
        readonly Color32[] colors = new Color32[Quads * 4];
        readonly Vector2[] uv = new Vector2[Quads * 4];
        readonly int[] indices = new int[Quads * 6];
        Matrix4x4 toField;
        float age, lens, strength;
        int count;

        internal IdleStarlight(Transform parent, Material softLight, int layer)
        {
            var item = new GameObject("Idle • starlight", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            item.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Drifting star glints and fine trails" };
            mesh.MarkDynamic();
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = softLight;
            renderer.sortingOrder = -3;
            renderer.enabled = false;
            for (int n = 0; n < Quads; n++)
            {
                int i = 4*n, j = 6*n;
                indices[j] = i; indices[j+1] = i+1; indices[j+2] = i+2;
                indices[j+3] = i; indices[j+4] = i+2; indices[j+5] = i+3;
            }
        }

        internal void Reset(Matrix4x4 cameraToField, float focal, int candidates)
        {
            toField = cameraToField;
            lens = focal;
            // Add definition in sparse rounds without drawing extra names.
            strength = Mathf.SmoothStep(.22f, 1, Mathf.InverseLerp(92, 24, candidates));
            age = candidates * .37f;
        }

        internal void Draw(float delta, NameStarfield field)
        {
            float opacity = strength * (1 - Mathf.SmoothStep(0, 1, field.GatherProgress / .76f));
            if (opacity < .002f)
            {
                if (renderer.enabled) renderer.enabled = false;
                return;
            }
            age += delta;
            count = 0;
            for (int i = 1; i <= Stars; i++)
            {
                float phase = i * 2.39996f;
                float depth = Mathf.Lerp(9, 35, Mathf.Repeat(i * .75488f, 1));
                float t = phase + age * (4.2f / depth + .039f);
                float x = Mathf.Repeat(i * .61803f, 1) * 1840 - 920;
                float y = Mathf.Repeat(i * .41421f, 1) * 629 - 345;
                var point = new Vector3(x * depth / lens + .84f * Mathf.Cos(t),
                    y * depth / lens + .39f * Mathf.Sin(t + phase), depth + 1.76f * Mathf.Sin(t));
                float wave = .5f + .5f * Mathf.Sin(t * 3 + phase);
                float twinkle = wave * wave * wave;
                float light = opacity * field.FieldClearance(toField.MultiplyPoint3x4(point));
                Glint(point, .042f + .026f * twinkle, light * (.31f + .57f * twinkle), i % 3 == 0);
            }
            for (int i = 0; i < Streams; i++)
            {
                float t = Mathf.Repeat(age / (6.3f + i*.97f) + i*.38197f, 1);
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 head = Path(i, t), prev = head;
                float light = opacity * envelope * field.FieldClearance(toField.MultiplyPoint3x4(head));
                for (int k = 1; k <= Segments; k++)
                {
                    float fade = 1 - (k - .5f) / Segments;
                    var p = Path(i, t - .012f * k);
                    var along = (p - prev) * .513f;
                    var side = new Vector3(-along.y, along.x).normalized;
                    var center = (p + prev) * .5f;
                    float a = light * fade * fade;
                    Quad(center, along, side*.081f, Gold, a*.12f, true);
                    Quad(center, along, side*.019f, Pearl, a*.48f, true);
                    prev = p;
                }
                Glint(head, .064f, light, true);
            }
            renderer.enabled = true;
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0, count*6, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one*85);
        }

        Vector3 Path(int i, float t)
        {
            float angle = t * Mathf.PI + i * 1.37f;
            float z = 14 + i * 2.4f;
            float x = (i % 2 == 0 ? 1 : -1) * (1350*t - 1020);
            float y = -239 + i * 99 + Mathf.Sin(angle*1.42f)*92;
            return new Vector3(x*z/lens, y*z/lens, z + 2.18f * Mathf.Cos(angle));
        }

        void Glint(Vector3 at, float radius, float light, bool cross)
        {
            var dx = Vector3.right * radius;
            var dy = Vector3.up * radius;
            Quad(at, dx*3.1f, dy*3.1f, Gold, light*.21f);
            Quad(at, dx*.71f, dy*.71f, Pearl, light);
            if (!cross) return;
            Quad(at, dx*2.1f, dy*.18f, Gold, light*.86f);
            Quad(at, dx*.18f, dy*2.1f, Gold, light*.86f);
        }

        void Quad(Vector3 at, Vector3 u, Vector3 v, Color ink, float alpha, bool ribbon = false)
        {
            int i = 4*count++;
            at = toField.MultiplyPoint3x4(at);
            u = toField.MultiplyVector(u);
            v = toField.MultiplyVector(v);
            points[i] = at-u-v; points[i+1] = at-u+v;
            points[i+2] = at+u+v; points[i+3] = at+u-v;
            ink.a = alpha;
            colors[i] = colors[i+1] = colors[i+2] = colors[i+3] = ink;
            float x = ribbon ? .5f : 0f;
            uv[i] = new Vector2(x,0); uv[i+1] = new Vector2(x,1);
            uv[i+2] = new Vector2(1-x,1); uv[i+3] = new Vector2(1-x,0);
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
