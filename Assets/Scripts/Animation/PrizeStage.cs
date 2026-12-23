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
        float start, age, arc, enter, charge, focus, burst, size, settlingAngle, relay;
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
            focus = Ease(0, cue.FocusSeconds * (Grand ? .68f : 1), age - focusAt);
            burst = released ? motion.ReleaseProgress : -1;
            arc = (float)(motion.RotationAngle * Mathf.Deg2Rad) * (Five ? .085f : Grand ? .225f : .145f);
            // Keep the wide silhouette through the fast passage. Only the last beat collapses.
            size = (Grand ? 1 - .18f*Ease(.59f,1,charge) : 1 + .028f*charge)
                * (1 - (Grand ? .986f : .85f) * focus);
            relay = Mathf.Repeat(.93f*age + 1.13f*arc, 5);
            if (Five) PlaceNodes();
            if (IsSphere) energy?.Tick(focus, true);
            else output.SetFloat("_EnergyBloom", enter * (.19f + .56f * charge));
            output.SetVector("_Cue", new Vector4((float)cue.Shape, Ease(0, 1.3f, age), charge, focus));
            output.SetVector("_Flow", new Vector4(arc, burst, age, enter));
            float closeUp = IsSphere ? enter*(.58f + .42f*charge)*(1-Ease(0,.42f,burst)) : 0;
            output.SetVector("_StagePose", new Vector4(1 + .073f*closeUp, 20*closeUp, size, relay));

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
                    targets[i] = nodes[group] + orientation * new Vector3(r*Mathf.Cos(theta), y, r*Mathf.Sin(theta)) * 1.01f;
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
            if (Five)
            {
                DrawFive(orientation, motion.RotationAxis, light);
                if (released) ConductFinale();
            }
            else if (IsSphere)
            {
                DrawShell(orientation, motion.RotationAxis, light * (1-focus));
                DrawSlipstreams((float)(motion.RotationAngle*Mathf.Deg2Rad), light * (1-focus));
            }
            else DrawSpiral(light * (1 - focus));
            if (Grand) DrawInfall(light * (1 - Ease(.76f,1,focus)));
            if (released && !Five) Outburst();
            Upload(42);
        }

        // Reuse this batch for the first-prize handoff. No per-name renderer,
        // particle simulation or extra pass through the full-screen compositor.
        internal void BeginThreads() => count = 0;

        internal void DrawThread(Vector3[] path, float pixel, float halfWidth, float travel, float fold, float transfer)
        {
            float intensity = transfer * (.17f * Ease(.06f, .74f, travel) + .78f * fold);
            var head = path[0];
            // As the strokes flatten, a bead of gold travels in from each end of the name.
            float gild = Ease(.25f, .77f, travel) * (1 - fold) * transfer;
            if (gild > .01f)
            {
                var dx = Vector3.right * pixel;
                var dy = Vector3.up * pixel;
                var edge = dx * (halfWidth * .91f);
                float seam = gild * fold;
                Quad(head, dx * (halfWidth + 2), dy * 2.1f, Honey, seam * 1.5f);
                Quad(head - edge, dx * 6, dy * 3, Honey, gild);
                Quad(head + edge, dx * 6, dy * 3, Honey, gild);
            }

            for (int j = 1; j < path.Length; j++)
            {
                float life = 1 - (j - .5f) / (path.Length - 1);
                float a = intensity * life * life;
                Ribbon(path[j], path[j - 1], pixel * 5.8f, Amber, a * .23f);
                Ribbon(path[j], path[j - 1], pixel * (.72f + life * 1.32f), Honey, a * .86f);
            }
            if (fold <= 0) return;
            var tangent = (head - path[1]).normalized;
            var normal = new Vector3(-tangent.y, tangent.x);
            float tip = fold * transfer;
            Quad(head, Vector3.right * (18 * pixel), Vector3.up * (13 * pixel), Amber, tip * .32f);
            Quad(head, tangent * (10 * pixel), normal * (2.8f * pixel), Honey, tip * .86f);
            Quad(head, Vector3.right * (4 * pixel), Vector3.up * (3.5f * pixel), Pearl, tip);
        }

        internal void EndThreads() => Upload(112);

        private void Upload(float extent)
        {
            renderer.enabled = count > 0;
            if (count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0, count * 6, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * extent);
        }

        // Four open arms of a tilted disk, or three narrowing helices climbing the walls of a funnel.
        Vector3 Spiral(float u, int arm, float twist, float height)
        {
            float a = arc + twist + (Grand ? arm*Tau/3 - 13.5f*u : arm*Tau/4 - 5.75f*u);
            float r = Grand ? 6.2f*u*(.35f+.65f*u) : 5.63f*u;
            float x = Mathf.Cos(a)*r, z = Mathf.Sin(a)*r;
            if (Grand)
            {
                // The lip spreads out ahead of the throat. Perspective carries the near
                // streamers down across the foreground, leaving the title on dark velvet.
                float bend = Mathf.Sin(5.3f*u + arc*.37f)*(1.02f-u*.81f);
                float y = 3.58f*u - 2.12f + .216f*z + .067f*x;
                return new Vector3(x+bend, height+y, .51f*z) * size;
            }
            return new Vector3(x, height + .338f*z + .092f*x + .092f, .48f*z) * size;
        }

        void DrawSpiral(float strength)
        {
            if (strength < .001f) return;
            int arms = Grand ? 3 : 4;
            float speed = .018f + charge * .106f;
            float stream = age*.068f + arc*(Grand ? .025f : .019f);
            for (int i = 0; i < 2860; i++)
            {
                var w = seed[i];
                // Flow along an arm, not just around the disk. The reset is outside
                // the luminous part of the stream at both ends.
                float cycle = Mathf.Repeat(w.x - stream*(.46f+w.w*.54f),1);
                float u = Mathf.Sqrt(cycle);
                float fade = Ease(0,.065f,cycle)*(1-Ease(.87f,1,cycle));
                float spread = .055f + (Grand ? .77f : .96f) * w.z*w.z;
                float scatter = (w.y-.5f)*spread;
                float tilt = (w.w-.5f)*spread*(Grand ? .82f : 1.46f);
                Vector3 point = Spiral(u, i%arms, scatter, tilt);
                float depth = Mathf.InverseLerp(3,-3,point.z);
                float intensity = strength * (.49f + .45f*w.y) * (.58f + .42f * charge)
                    * (.57f+.51f*depth) * fade;
                float d = (.011f + .027f*w.z*w.z) * (.82f + .52f*depth);
                var past = Spiral(u, i%arms, scatter - speed*(.22f + w.w), tilt);
                var tint = w.w > .79f ? Pearl : w.z > .48f ? Honey : Amber;
                Glint(point, past, d, tint, intensity, i%67 == 0);
            }
            for (int arm = 0; arm < arms; arm++)
            for (int lane = -2; lane <= 2; lane++)
            {
                float off = lane * (Grand ? .096f : .068f);
                var last = Spiral(.03f, arm, off, 0);
                for (int i = 1; i <= 104; i++)
                {
                    float u = i * .0093f + .03f;
                    float beat = .5f + .5f * Mathf.Cos(17*u + arc*1.12f + lane*.51f + arm + age);
                    float wake = Mathf.Sin(u*10+arc*.47f+arm);
                    var p = Spiral(u, arm, off*(1+.28f*wake), lane*.066f*wake);
                    float a = strength * (.19f + charge*.81f) * (.16f + beat*.71f) * (1 - Ease(.79f, 1, u));
                    a *= .62f + .38f*Mathf.InverseLerp(2.6f,-2.6f,p.z);
                    Ribbon(last, p, lane==0 ? .067f : .015f, lane==0 ? Amber : Honey, a);
                    if (lane==0)
                    {
                        Ribbon(last,p,.012f,Pearl,a*beat);
                        Ribbon(last,p,.176f,Amber,.20f*a);
                    }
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
                float a = w.y*Tau + arc*.28f + t*t*4 + focus*2;
                var dir = new Vector3(Mathf.Cos(a), .57f*Mathf.Sin(a), w.z-.5f);
                var tangent = new Vector3(-Mathf.Sin(a), .57f*Mathf.Cos(a), 0);
                float r = (1-t*t)*(5.4f+w.z*3)*(1-.94f*focus*focus);
                var tip = dir*r;
                var tail = tip + .045f*(dir*(9*t+29*focus) - tangent*r*(.25f+2*t))*(charge+.22f);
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

        void DrawSlipstreams(float spin, float strength)
        {
            float power = strength*Ease(.08f,.72f,charge);
            if (power < .001f) return;
            // Long grazing arcs extend into the wings of the stage. The near arc
            // sweeps left along the same axis as the front of the spinning sphere.
            for (int lane=0; lane<3; lane++)
            {
                float radius = (4.56f + lane*.49f)*(.71f+.29f*charge)*(1-.83f*focus);
                float slope = lane==1 ? -.19f : .14f;
                Vector3 prev = Vector3.zero;
                for (int i=0; i<=112; i++)
                {
                    float u = i/112f;
                    float a = .138f*spin + lane*2.0944f - (1-u)*4.3f;
                    float x = radius*Mathf.Cos(a), z = -radius*Mathf.Sin(a);
                    Vector3 p = new Vector3(x, slope*x + .22f*z, .44f*z);
                    float opacity = power * u*u * (.24f+.76f*Ease(1.8f,3.12f,Mathf.Abs(x)));
                    if (i>0)
                    {
                        Ribbon(prev,p,.092f,Amber,.28f*opacity);
                        Ribbon(prev,p,.018f,Honey,.73f*opacity);
                        if (i>80) Ribbon(prev,p,.007f,Pearl,opacity);
                    }
                    if (i==112) Glint(p,prev,.043f,Pearl,opacity,true);
                    prev = p;
                }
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
                float stride = 1+.034f*Mathf.Sin(age*2.55f)*charge;
                var orbit = new Vector3(4.36f*Mathf.Cos(a)*stride, 1.56f*Mathf.Sin(a)+.16f, 1.65f*Mathf.Sin(a+.53f));
                int slot = lanes[i]-2;
                float offset = Mathf.Abs(slot);
                var end = new Vector3(slot*336, 207 - 27*offset - 31*Mathf.Max(0,offset-1), 0)/144;
                var p = nodes[i] = Vector3.Lerp(orbit, end, focus);
                float lens = 1525 / (10.6f + p.z);
                projected[i] = new Vector4(p.x*lens, (p.y-.26f-.38f*enter)*lens + 92,
                    lens * (.87f-.66f*focus), i*1.52f);
            }
            output.SetVectorArray("_Nodes", projected);
        }

        void DrawFive(Quaternion spin, Vector3 axis, float strength)
        {
            if (strength < .001f) return;
            for (int i = 0; i < 1570; i++)
            {
                var w = seed[i];
                float a = w.y*Tau;
                float y = 2*w.x-1;
                float r = Mathf.Sqrt(1-y*y);
                var dir = spin * new Vector3(r*Mathf.Cos(a), y, r*Mathf.Sin(a)) * (.89f+.23f*w.z)*(1-.76f*focus);
                var point = nodes[i%5] + dir;
                Glint(point, point - Vector3.Cross(axis, dir)*(.031f+.21f*charge),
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
                    float wave = u*9 - 2*arc - age*3 + i + strand;
                    var point = Vector3.Lerp(from,to,u) + normal * Mathf.Sin(Mathf.PI*u) * (.38f + strand*.18f + .126f*Mathf.Cos(wave));
                    float offset = Mathf.Repeat(relay-i-u+.18f,2.5f)-.18f;
                    float pulse = Mathf.Exp(-Mathf.Abs(offset)*4.7f);
                    float a = strength * (1-focus) * (.31f + .16f*Mathf.Cos(wave) + .52f*pulse);
                    Ribbon(prev,point,.077f,Amber,a*.58f);
                    Ribbon(prev,point,.016f, strand==0 ? Pearl : Honey,a);
                    if (strand==0 && offset<.52f)
                    {
                        Ribbon(prev,point,.042f,Pearl,pulse*strength*(1-focus));
                        if (Mathf.Abs(offset)<.0105f)
                            Glint(point,prev,.085f,Pearl,strength*(1-focus),true);
                    }
                    prev = point;
                }
            }
        }

        // After the save, one last travelling pulse primes the five launch points.
        void ConductFinale()
        {
            float tick = burst*5.4f;
            for (int i=0; i<5; i++)
            {
                float t = Mathf.Clamp01((tick-lanes[i])*.78f);
                float flash = Mathf.Sin(Mathf.PI*t);
                if (flash<.01f) continue;
                var at = nodes[i];
                var prev = at;
                for (int k=0; k<=52; k++)
                {
                    float a = Tau*k/52;
                    float r = .18f+.76f*t;
                    var p = at + new Vector3(r*Mathf.Cos(a),r*.53f*Mathf.Sin(a),0);
                    if (k>0) Ribbon(prev,p,.023f,Pearl,flash);
                    prev = p;
                }
                Quad(at,Vector3.right*1.05f,Vector3.up*.043f,Pearl,flash);
                Quad(at,Vector3.right*.48f,Vector3.up*.47f,Honey,flash*.54f);
            }
        }

        void Outburst()
        {
            bool galaxy = cue.Shape == PrizeShape.Galaxy;
            float fade = 1 - Ease(Grand ? .68f : .45f,1,burst);
            for (int i = 0; i < (Grand ? 2350 : 1180); i++)
            {
                var w = seed[i];
                bool late = Grand && i%3==0;
                float t = Mathf.Clamp01(burst - w.z*.102f - (late ? .205f : 0));
                float r = (1 - Mathf.Pow(1-t,late ? 2 : 3))*(1.6f + w.x*(Grand ? 8.2f : 6.65f));
                float a = w.y*Tau + (galaxy ? 1.86f*t : 0);
                float tilt = galaxy ? .49f + .33f*w.z : .72f;
                var dir = new Vector3(Mathf.Cos(a),Mathf.Sin(a)*tilt, (w.w-.5f)*1.36f);
                var p = dir*r - Vector3.up*(t*t*w.w*.78f);
                var drag = dir*(.021f+w.z*.72f*(1-t)*(1-t));
                if (galaxy) drag += new Vector3(-Mathf.Sin(a),tilt*Mathf.Cos(a),0)*(.088f*r*(1-t));
                float alpha = fade*(.48f+.51f*w.w)*Ease(0,.09f,t);
                Glint(p,p-drag,.012f+.029f*w.w,late || i%5==0 ? Pearl : Honey,alpha,i%47==0);
            }
            if (Grand) FireworkWings(fade);
        }

        void FireworkWings(float fade)
        {
            // Two fans arrive after the initial shock, blooming at the left and right
            // edges as the central flare rolls away. The outer tails fall under gravity.
            float t = Mathf.Clamp01((burst-.27f)*1.45f);
            if (t <= 0) return;
            for (int i=0; i<540; i++)
            {
                var w = seed[i];
                int side = i%2==0 ? 1 : -1;
                var from = new Vector3(side*4.63f,.36f,.4f);
                float a = w.x*Tau;
                var v = new Vector3(Mathf.Cos(a),Mathf.Sin(a),w.z-.5f)*(1.2f+2*w.y);
                float lift = t*(1.66f-.69f*t);
                var tip = from+v*lift-Vector3.up*(1.89f*t*t);
                var tangent = v*(1.66f-1.38f*t)-Vector3.up*(3.78f*t);
                Glint(tip,tip-tangent*(.018f+.063f*w.w),.015f+.014f*w.z,i%3==0 ? Pearl : Honey,
                    fade*Ease(0,.11f,t),i%41==0);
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
