using System;
using UnityEngine;

namespace AnnualPartyLottery
{
    internal sealed class SphereMotionTrail : IDisposable
    {
        private const int Ghosts = 48;
        private readonly Vector3[] vertices = new Vector3[Ghosts * 4];
        private readonly Color32[] colors = new Color32[Ghosts * 4];
        private readonly Mesh mesh;
        private readonly MeshRenderer output;

        public SphereMotionTrail(Transform parent, Material material, int layer)
        {
            var node = new GameObject("Pooled Card Afterimages", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            node.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Pooled Name Card Motion Trails" };
            mesh.MarkDynamic();
            var indices = new int[Ghosts * 6];
            var uvs = new Vector2[Ghosts * 4];
            for (var i = 0; i < Ghosts; i++)
            {
                int v = i * 4, t = i * 6;
                uvs[v] = Vector2.zero; uvs[v + 1] = Vector2.up;
                uvs[v + 2] = Vector2.one; uvs[v + 3] = Vector2.right;
                indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
                indices[t + 3] = v; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
            }
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = indices;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            output = node.GetComponent<MeshRenderer>();
            output.sharedMaterial = material;
            output.enabled = false;
        }

        public void Draw(Vector3[] sphere, SphereMotionFrame motion, float releaseMask)
        {
            float strength = Mathf.InverseLerp(.19f, .68f, motion.ChargeProgress) * releaseMask;
            output.enabled = sphere.Length > 0 && strength > .005f;
            if (!output.enabled) return;
            for (int sample = 0; sample < 3; sample++)
            {
                var shutter = (sample + 1) * .021f;
                var rotation = motion.PastOrientation(shutter);
                var tail = motion.PastOrientation(shutter + Mathf.Lerp(.006f, .023f, strength));
                for (int i = 0; i < Ghosts / 3; i++)
                {
                    var source = sphere[(i * 5 + sample) % sphere.Length];
                    var point = rotation * source;
                    float depth = Mathf.InverseLerp(1, -2.3f, point.z);
                    var alpha = (byte)(Mathf.Clamp01(strength * depth * (.27f - sample * .045f)) * 255);
                    var tint = new Color32(255, 173, 63, alpha);
                    int v = (sample * Ghosts / 3 + i) * 4;
                    var half = new Vector3(.31f + .17f * depth, .095f + .03f * depth, 0);
                    var past = tail * source;
                    var delta = point - past;
                    var tangent = new Vector2(delta.x, delta.y);
                    var normal = tangent.sqrMagnitude > .0001f ? new Vector3(-delta.y, delta.x).normalized : Vector3.up;
                    var span = normal * Mathf.Lerp(.072f, .019f, strength);
                    vertices[v] = Vector3.Lerp(point - half, past - span, strength);
                    vertices[v + 1] = Vector3.Lerp(point + new Vector3(-half.x, half.y), past + span, strength);
                    vertices[v + 2] = Vector3.Lerp(point + half, point + span, strength);
                    vertices[v + 3] = Vector3.Lerp(point + new Vector3(half.x, -half.y), point - span, strength);
                    colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = tint;
                }
            }
            mesh.vertices = vertices;
            mesh.colors32 = colors;
        }

        internal void DrawGather(NameStarfield field, Vector3[] targets, Quaternion spin)
        {
            float progress = field.GatherProgress;
            output.enabled = field.IsGathering && targets.Length > 0 && progress > .015f;
            if (!output.enabled)
                return;
            float opacity = Mathf.Sin(Mathf.PI * progress) * .37f;
            for (int i = 0; i < Ghosts; i++)
            {
                int index = i * targets.Length / Ghosts;
                var target = spin * targets[index];
                var tip = field.Path(index, target, progress);
                var tail = field.Path(index, target, Mathf.Max(0, progress - .032f - .019f * (i % 3)));
                var delta = tip - tail;
                var across = new Vector3(-delta.y, delta.x, 0).normalized * .022f;
                int v = i * 4;
                vertices[v] = tail;
                vertices[v + 1] = tail + across * .15f;
                vertices[v + 2] = tip + across;
                vertices[v + 3] = tip - across;
                colors[v] = colors[v + 1] = new Color32(255, 181, 83, 0);
                colors[v + 2] = colors[v + 3] = new Color32(255, 212, 129, (byte)(opacity * 255));
            }
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 96);
        }

        public void Dispose() => UnityEngine.Object.Destroy(mesh);
    }
}
