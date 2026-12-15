using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnnualPartyLottery
{
    // Presentation only. Names keep their own transforms from the first drift to the final orbit.
    internal sealed class PrizeStage : IDisposable
    {
        const float Tau = Mathf.PI * 2;
        const int Capacity = 6500;
        readonly Material output, additive;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Vector3[] vertices = new Vector3[Capacity * 4];
        readonly Color32[] colors = new Color32[Capacity * 4];
        readonly Vector2[] uv = new Vector2[Capacity * 4];
        readonly int[] indices = new int[Capacity * 6];
        readonly Vector3[] nodes = new Vector3[5];
        readonly int[] lanes = new int[5];
        readonly Vector4[] projected = new Vector4[5];
        readonly Vector4[] seed = new Vector4[3600];
        Vector3[] targets = Array.Empty<Vector3>();
        IAwardCeremony cue;
        int count;
        bool released, paused;
        float start, age, arc, enter, charge, focus, burst, size, settlingAngle;
        static readonly Color Amber = new Color(1, .44f, .062f);
        static readonly Color Honey = new Color(1, .73f, .24f);
        static readonly Color Pearl = new Color(1, .965f, .76f);
        public bool Active => cue != null;
        public bool IsSphere => cue.Shape == PrizeShape.Sphere;
        bool Five => cue.Shape == PrizeShape.Constellation;
        bool Grand => cue.Shape == PrizeShape.Vortex;
        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        public PrizeStage(Transform field, Shader goldShader, Material composite, int layer)
        {
            output = composite;
            additive = new Material(goldShader);
            additive.SetFloat("_Particle", 1);
            additive.SetFloat("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            var go = new GameObject("Gala • Starlight", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
            go.transform.SetParent(field, false);
            mesh = new Mesh { name = "Light filaments" };
            mesh.MarkDynamic();
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                indices[t] = v; indices[t+1] = v+1; indices[t+2] = v+2;
                indices[t+3] = v; indices[t+4] = v+2; indices[t+5] = v+3;
            }
            // A private, repeatable distribution for dust only. Never consume the drawing engine's random source.
            var noise = new System.Random(2027);
            for (int i = 0; i < seed.Length; i++)
                seed[i] = new Vector4((float)noise.NextDouble(), (float)noise.NextDouble(),
                    (float)noise.NextDouble(), (float)noise.NextDouble());
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = additive;
            renderer.sortingOrder = -1;
            Reset();
        }

        public void Start(IAwardCeremony value)
        {
            cue = value;
            start = Time.unscaledTime;
            settlingAngle = float.NaN;
            paused = released = false;
        }
        public void Pause() => paused = true;
        public void Release() { paused = false; released = true; }
        public void Reset()
        {
            cue = null;
            renderer.enabled = false;
            output.SetVector("_Cue", Vector4.zero);
            output.SetFloat("_EnergyBloom", 0);
        }

        public void Draw(SphereMotionFrame motion, NameStarfield stars, Vector3[] sphere, List<NameCard> cards,
            Matrix4x4 cameraToField, SphereMotionTrail trails, LotteryEnergyEffectController energy)
        {
            if (paused) return;
            age = Time.unscaledTime - start;
            enter = stars.GatherProgress;
            charge = motion.ChargeProgress;
            var focusAt = cue.GatherSeconds + cue.ChargeSeconds + cue.PeakSeconds;
            focus = Ease(0, cue.FocusSeconds * (Grand ? .76f : 1), age - focusAt);
            burst = released ? motion.ReleaseProgress : -1;
            arc = (float)(motion.RotationAngle * Mathf.Deg2Rad) * (Five ? .085f : Grand ? .225f : .145f);
            size = (1 - (Grand ? .43f : .06f) * charge) * (1 - (Grand ? .974f : .85f) * focus);
            if (Five) PlaceNodes();
            if (IsSphere) energy?.Tick(focus, true);
            else output.SetFloat("_EnergyBloom", enter * (.19f + .56f * charge));
            output.SetVector("_Cue", new Vector4((float)cue.Shape, Ease(0, 1.3f, age), charge, focus));
            output.SetVector("_Flow", new Vector4(arc, burst, age, enter));

            if (targets.Length != sphere.Length) targets = new Vector3[sphere.Length];
            var orientation = motion.Orientation;
            float nameFade = 1 - Ease(.31f, .91f, charge);
            for (int i = 0; i < sphere.Length; i++)
            {
                float u = (i + .5f) / sphere.Length;
                if (IsSphere) targets[i] = (orientation * sphere[i]) * (1 - .77f * focus);
                else if (Five)
                {
                    int group = i % 5;
                    float y = 1 - 2 * ((i / 5 + .5f) / ((sphere.Length - group + 4) / 5));
                    float r = Mathf.Sqrt(1 - y*y);
                    float theta = 2.4f * (i / 5) + group;
                    targets[i] = nodes[group] + orientation * new Vector3(r*Mathf.Cos(theta), y, r*Mathf.Sin(theta)) * .88f;
                }
                else targets[i] = Spiral(.14f + .84f * u, i % (Grand ? 3 : 4), 0, 0);
                float front = Mathf.InverseLerp(2.1f, -1.85f, targets[i].z);
                float scale = (.59f + .28f * front) * (Five ? .89f : 1);
                float opacity = (IsSphere ? .15f + .85f * Ease(.19f,.84f,front) : .49f + .51f * front) * nameFade;
                stars.Pose(cards[i], i, cameraToField, targets[i], scale, opacity);
            }
            if (enter < 1 || !IsSphere) trails?.DrawGather(stars, targets, Quaternion.identity);
            else trails?.Draw(sphere, motion, Ease(.27f,.6f,charge) * (1-focus));

            count = 0;
            float light = Ease(.05f, .96f, enter) * (1 - Ease(0,.32f,burst));
            if (Five) DrawFive(orientation, light);
            else if (IsSphere) DrawShell(orientation, motion.RotationAxis, light * (1-focus));
            else DrawSpiral(light * (1 - .94f * focus));
            if (Grand) DrawInfall(light * (1 - Ease(.5f,1,focus)));
            if (released && !Five) Outburst();
            renderer.enabled = count > 0;
            if (count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0, count * 6, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 42);
        }

        // Four open arms of a tilted disk, or three narrowing helices climbing the walls of a funnel.
        Vector3 Spiral(float u, int arm, float twist, float height)
        {
            float a = arc + twist + (Grand ? arm*Tau/3 - 12.4f*u : arm*Tau/4 - 5.75f*u);
            float r = Grand ? 5.85f*u*(.55f+.45f*u) : 5.12f*u;
            float x = Mathf.Cos(a)*r, z = Mathf.Sin(a)*r;
            if (Grand)
            {
                // The throat of the vortex bends as it descends into the compressed core.
                float bend = Mathf.Sin(5.3f*u + arc*.37f)*(.94f-u*.73f);
                return new Vector3(x+bend, height + 3.23f*u - 1.82f + .187f*z + .066f*x, .48f*z) * size;
            }
            return new Vector3(x, height + .36f*z + .099f*x + .085f, .53f*z) * size;
        }

        void DrawSpiral(float strength)
        {
            if (strength < .001f) return;
            int arms = Grand ? 3 : 4;
            float speed = .025f + charge * .09f;
            for (int i = 0; i < 3100; i++)
            {
                var w = seed[i];
                float u = Mathf.Sqrt(w.x);
                float spread = (.06f + .85f * w.z*w.z);
                float scatter = (w.y-.5f)*spread;
                float tilt = (w.w-.5f)*spread;
                float intensity = strength * (.28f + .69f*w.w) * (.59f + .41f * charge);
                Vector3 point = Spiral(u, i%arms, scatter, tilt);
                float d = (.011f + .029f*w.z*w.z) * (.77f + .45f*w.w);
                var past = Spiral(u, i%arms, scatter - speed*(.22f + w.w), tilt);
                var tint = w.w > .84f ? Pearl : w.z > .52f ? Honey : Amber;
                Glint(point, past, d, tint, intensity, i%83 == 0);
            }
            for (int arm = 0; arm < arms; arm++)
            for (int lane = -2; lane <= 2; lane++)
            {
                float off = lane * .056f;
                var last = Spiral(.03f, arm, off, 0);
                for (int i = 1; i <= 104; i++)
                {
                    float u = i * .0093f + .03f;
                    float beat = .52f + .48f * Mathf.Cos(15*u - arc*1.7f + lane + arm);
                    var p = Spiral(u, arm, off, lane*.034f*Mathf.Sin(u*10+arc));
                    float a = strength * (.28f + charge*.72f) * (.16f + beat*.7f) * (1 - Ease(.72f, 1, u));
                    Ribbon(last, p, lane==0 ? .044f : .016f, lane==0 ? Amber : Honey, a);
                    last = p;
                }
            }
        }

        void DrawInfall(float strength)
        {
            if (strength <= .001f) return;
            for (int i=0; i<940; i++)
            {
                var w = seed[i];
                float t = Mathf.Repeat(w.x + .17f*age + .039f*arc, 1);
                float a = w.y*Tau + arc*.28f + t*t*4;
                var dir = new Vector3(Mathf.Cos(a), .44f*Mathf.Sin(a), w.z-.5f);
                var tangent = new Vector3(-Mathf.Sin(a), .44f*Mathf.Cos(a), 0);
                float r = (1-t*t)*(5.4f+w.z*3);
                var tip = dir*r;
                var tail = tip + .044f*(dir*9*t - tangent*r*(.25f+2*t))*(charge+.22f);
                float opacity = Mathf.Sin(t*Mathf.PI)*strength*(.12f+.8f*charge);
                Glint(tip, tail, .009f+.018f*w.w, w.w>.8f ? Pearl : Honey, opacity, i%71==0);
            }
        }

        void DrawShell(Quaternion spin, Vector3 axis, float strength)
        {
            if (strength < .001f) return;
            for (int i = 0; i < 680; i++)
            {
                var w = seed[i];
                float y = 2*w.x-1;
                float r = Mathf.Sqrt(1-y*y);
                float a = w.y*Tau;
                var point = spin * new Vector3(r*Mathf.Cos(a), y, r*Mathf.Sin(a)) * (2.31f + .31f*w.z*w.z);
                Glint(point, point - Vector3.Cross(axis, point)*(.014f+.09f*charge),
                    .013f+.015f*w.w, w.z > .7f ? Pearl : Honey, strength*(.23f + .54f*w.w), i%71==0);
            }
        }

        void PlaceNodes()
        {
            // Ease out of the orbit, then spread in screen order. This permutation
            // concerns lights only and never sees the winner IDs.
            const float drift = .16f;
            if (focus>0 && float.IsNaN(settlingAngle))
            {
                settlingAngle = arc;
                for (int i=0; i<5; i++)
                {
                    lanes[i] = 0;
                    float x = Mathf.Cos(i*Tau/5 + arc + drift + .23f);
                    for (int j=0; j<5; j++)
                    {
                        float other = Mathf.Cos(j*Tau/5 + arc + drift + .23f);
                        if (other < x || (other == x && j < i)) lanes[i]++;
                    }
                }
            }
            float turn = focus <= 0 ? arc : settlingAngle + drift*(1-Mathf.Exp(-(arc-settlingAngle)/drift));
            for (int i = 0; i < 5; i++)
            {
                float a = i*Tau/5 + turn + .23f;
                var orbit = new Vector3(3.82f*Mathf.Cos(a), 1.44f*Mathf.Sin(a)+.115f, 1.68f*Mathf.Sin(a+.53f));
                int slot = lanes[i]-2;
                float offset = Mathf.Abs(slot);
                var end = new Vector3(slot*336, 207 - 27*offset - 31*Mathf.Max(0,offset-1), 0)/144;
                var p = nodes[i] = Vector3.Lerp(orbit, end, focus);
                float lens = 1525 / (10.6f + p.z);
                projected[i] = new Vector4(p.x*lens, (p.y-.64f)*lens + 92, lens * (.77f-.56f*focus), i*1.52f);
            }
            output.SetVectorArray("_Nodes", projected);
        }

        void DrawFive(Quaternion spin, float strength)
        {
            if (strength < .001f) return;
            for (int i = 0; i < 1570; i++)
            {
                var w = seed[i];
                float a = w.y*Tau;
                float y = 2*w.x-1;
                float r = Mathf.Sqrt(1-y*y);
                var dir = spin * new Vector3(r*Mathf.Cos(a), y, r*Mathf.Sin(a)) * (.8f+.21f*w.z)*(1-.73f*focus);
                var point = nodes[i%5] + dir;
                Glint(point, point - Vector3.Cross(Vector3.up, dir)*(.031f+.21f*charge),
                    .015f+.012f*w.w, i%4==0 ? Pearl : Honey, strength*(.25f+.64f*w.w), i%127==0);
            }
            for (int i = 0; i < 5; i++)
            for (int strand = -1; strand <= 1; strand++)
            {
                var from = nodes[i];
                var to = nodes[(i+1)%5];
                var normal = Vector3.Cross(to-from, Vector3.forward).normalized;
                var prev = from;
                for (int j = 1; j <= 48; j++)
                {
                    float u = j/48f;
                    float wave = u*10 - 2*arc - age*3 + i + strand;
                    var point = Vector3.Lerp(from,to,u) + normal * Mathf.Sin(Mathf.PI*u) * (.45f + strand*.11f + .1f*Mathf.Cos(wave));
                    float a = strength * (1-focus) * (.43f + .28f*Mathf.Cos(wave));
                    Ribbon(prev,point,.045f,Amber,a*.42f);
                    Ribbon(prev,point,.012f, strand==0 ? Pearl : Honey,a);
                    prev = point;
                }
            }
        }

        void Outburst()
        {
            float fade = 1 - Ease(.4f,1,burst);
            for (int i = 0; i < (Grand ? 2600 : 1180); i++)
            {
                var w = seed[i];
                float t = Mathf.Clamp01(burst - w.z*.13f);
                float r = (1 - Mathf.Pow(1-t,3))*(1.4f + w.x*w.x*7.3f);
                var dir = new Vector3(Mathf.Cos(w.y*Tau),Mathf.Sin(w.y*Tau)*.78f, w.w-.5f);
                var p = dir*r - Vector3.up*(t*t*w.w);
                Glint(p,p-dir*(.025f+w.z*.56f*(1-t)*(1-t)),.012f+.029f*w.w,
                    i%5==0 ? Pearl : Honey,fade*(.4f+.6f*w.w)*Ease(0,.11f,t),i%53==0);
            }
        }

        void Glint(Vector3 tip, Vector3 tail, float width, Color tint, float alpha, bool star)
        {
            Vector3 delta = tip-tail;
            delta.z = 0;
            var unit = delta.sqrMagnitude > .000001f ? delta.normalized : Vector3.right;
            Quad((tip+tail)*.5f, delta*.5f + unit*width, new Vector3(-unit.y,unit.x)*width, tint,alpha);
            if (!star) return;
            Quad(tip,Vector3.right*width*5,Vector3.up*width*.46f,Pearl,alpha);
            Quad(tip,Vector3.right*width*.46f,Vector3.up*width*5,Pearl,alpha);
            Quad(tip,Vector3.right*width*4,Vector3.up*width*4,Honey,alpha*.35f);
        }

        void Ribbon(Vector3 a, Vector3 b, float width, Color tint, float opacity)
        {
            var delta = b-a;
            Quad((a+b)*.5f,delta*.505f,new Vector3(-delta.y,delta.x).normalized*width,tint,opacity,true);
        }

        void Quad(Vector3 center, Vector3 dx, Vector3 dy, Color tint, float opacity, bool ribbon=false)
        {
            if (opacity < .002f || count >= Capacity) return;
            int v = count++ * 4;
            vertices[v] = center-dx-dy; vertices[v+1] = center-dx+dy;
            vertices[v+2] = center+dx+dy; vertices[v+3] = center+dx-dy;
            float x = ribbon ? .5f : 0;
            uv[v] = new Vector2(x,0); uv[v+1] = new Vector2(x,1);
            uv[v+2] = new Vector2(1-x,1); uv[v+3] = new Vector2(1-x,0);
            tint.a = opacity;
            colors[v] = colors[v+1] = colors[v+2] = colors[v+3] = tint;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(additive);
        }
    }
}
