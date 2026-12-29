using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    // A single transparent mesh behind the live result. Coordinates run down from the top.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RiverStars : MaskableGraphic
    {
        private static readonly Color Honey = new Color32(255, 187, 76, 255);
        private static readonly Color Pearl = new Color32(255, 246, 195, 255);
        private static readonly int[] Order = { 1, 0, 2, 3, 7, 6, 5, 4 };
        private float clock, reveal = -1, scale;
        private Vector2 origin;
        internal const float StartAt = 8.1f;
        internal const float EndAt = 20.65f;
        private const float FirstLift = 10.52f;
        private const float Interval = .62f;
        private const float RiseTime = 3.32f;
        private const float Tau = Mathf.PI * 2f;

        internal static Vector2 Seat(int i) => new Vector2(414 + 364 * (i % 4), i < 4 ? 391 : 700);
        internal static float Delay(int i) => i * AwardCeremonies.ForAward("third").ResultStagger + (i < 4 ? 0 : .09f);

        internal int FlightFrames { get; private set; }
        internal void ResetFlight() => FlightFrames = 0;

        internal void Sample(float time, float result)
        {
            clock = time;
            reveal = result;
            bool visible = clock > StartAt && result < 2.65f;
            if (enabled != visible) enabled = visible;
            if (visible) SetVerticesDirty();
        }

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        // Perspective along a bend in the river, from the mountain pass to the foreground.
        private static Vector2 Current(float u, float bank)
        {
            float span = 18 + 336 * u;
            float x = 960 - (90 + 300*u) * Mathf.Sin(u * 8.7f) + span * bank;
            return new Vector2(x, 528 + 480*u + bank * 15*u);
        }

        private static readonly float[] Reach = { .29f,.19f,.39f,.53f,.87f,.784f,.707f,.62f };
        private static readonly float[] Bank = { -.96f,.27f,.61f,.91f,-.46f,-.28f,-.29f,.18f };
        private static Vector2 Launch(int i) => Current(Reach[i], Bank[i]);

        private static Vector2 Flight(int i, float age)
        {
            // Ease out of the current before turning upward, then unfurl like a brush stroke.
            if (age < 0) return Current(Reach[i] - .105f * Ease(-age / 1.28f), Bank[i]);
            Vector2 start = Launch(i), end = Seat(i);
            Vector2 apex = end + new Vector2(35 * Mathf.Sin(i*2.7f+.4f), (i < 4 ? -128 : -175) + 21*Mathf.Sin(i*4));
            float u = Ease(age / RiseTime);
            float bow = (i%4 < 2 ? -1 : 1) * (68 + 24*Mathf.Cos(i*2));
            Vector2 p = Vector2.Lerp(start, apex, u);
            p.x += bow * Mathf.Sin(Mathf.PI*u) + 30*Mathf.Sin(Tau*u)*Mathf.Cos(i);
            p.y += 7*u*Mathf.Sin(age*2.1f+i);
            float time = FirstLift + Interval * Order[i] + age;
            float land = Ease((time - 18.76f - .048f*i) / 1.42f);
            return Vector2.Lerp(p, end, land);
        }

        private void DrawRiver(VertexHelper mesh)
        {
            float tide = Ease((clock - StartAt) / 1.45f) * (1 - Ease((clock - 16.6f) / 4.6f));
            if (tide <= 0) return;
            // Broken gold and blue-green filaments. Let dark water show between them.
            Color jade = new Color(.23f,.77f,.76f);
            for (int j=0;j<13;j++)
            {
                float bank = (j-6)/6f;
                Vector2 prev = Current(0,bank);
                for (int n=1;n<=96;n++)
                {
                    float u = n/96f;
                    float drift = 15*u - 1.48f*clock + j*.8f;
                    Vector2 p = Current(u, bank + .055f*Mathf.Sin(drift));
                    float wave = .5f + .5f*Mathf.Cos(drift + j*2.5f);
                    float a = tide * Ease((clock-StartAt-u*2.4f)/.86f) * Mathf.Sqrt(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)));
                    if (j%3==0) Line(mesh,prev,p,13+44*u,jade,.063f*a);
                    Line(mesh,prev,p,1.15f+u,j%3==1 ? jade : Honey,a*(.055f+.38f*wave*wave));
                    prev=p;
                }
            }
            for (int j=0;j<164;j++)
            {
                float u = Mathf.Repeat(j*.618034f + clock*.109f,1);
                float a = tide * Mathf.Sin(u*Mathf.PI) * (.31f+.28f*Mathf.Sin(j+clock*3));
                Vector2 p = Current(u,Mathf.Sin(j*73.2f)*1.08f);
                Halo(mesh,p,5+24*u,1.2f+u,Honey,a*Ease((clock-StartAt-u*2.4f)/.86f));
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (clock > FirstLift && clock < FirstLift + Interval * 7 + RiseTime) FlightFrames++;
            var box = rectTransform.rect;
            origin = new Vector2(box.xMin, box.yMax);
            scale = box.width / 1920;
            DrawRiver(mesh);
            for (int i = 0; i < 8; ++i)
            {
                float age = clock - FirstLift - Interval * Order[i];
                float hand = reveal < 0 ? -1 : reveal - Delay(i);
                float light = Ease((age + 1.28f) / 1.48f) * (1 - Ease((hand - .28f) / .46f));
                if (light <= 0) continue;
                Vector2 river = Flight(i, Mathf.Min(age,0));
                for (int k = 0; k < 3; ++k)
                {
                    float u = (age + .22f - k * .38f) / 3.18f;
                    if (u <= 0 || u >= 1) continue;
                    float radius = (1 - (1-u)*(1-u)) * (i < 4 ? 127 : 190);
                    Vector2 wake = river + new Vector2(27 * u, 25 * u);
                    Vector2 last = wake + Vector2.right * radius;
                    for (int n = 1; n <= 48; ++n)
                    {
                        float angle = Tau * n / 48;
                        Vector2 q = wake + new Vector2(radius * Mathf.Cos(angle), .145f * radius * Mathf.Sin(angle));
                        Line(mesh, last, q, 2.1f, Honey, .66f * Mathf.Sin(Mathf.PI*u) * (.62f + .38f * Mathf.Cos(angle*4+age*3)));
                        last = q;
                    }
                }
                Vector2 p = Flight(i, age);
                float settle = Ease((clock - 20.18f - .048f * i) / .36f);
                p.y += (1 - Ease((hand + .08f) / .4f)) * settle * 5 * Mathf.Sin(clock * 2.1f + i);
                // The star opens horizontally into the first brush strokes.
                float sweep = Ease((hand - .18f) / .55f);
                p.x += 106 * sweep;
                float trail = light * (1 - Ease((age - RiseTime + .20f) / .80f));
                if (trail > 0 && age > -1.2f)
                {
                    Vector2 last = p, lastVeil = p;
                    for (int n = 1; n <= 44; ++n)
                    {
                        float u = n / 44f;
                        Vector2 q = Flight(i, age - 1.48f*u);
                        q.x += 4 * u * Mathf.Sin(u*8+i+age*3);
                        Line(mesh, last, q, 16 * (1-u), Honey, .13f * trail * (1-u));
                        float veil = 22 * Mathf.Sin(u*Mathf.PI) * Ease(age/1.7f);
                        Vector2 offset = new Vector2(veil*Mathf.Sin(age*2+i+u*4),0);
                        Line(mesh,lastVeil,q+offset,1.5f,Honey,.51f*trail*(1-u));
                        lastVeil = q+offset;
                        Line(mesh, last, q, 2.6f, Pearl, .93f * trail * (1-u));
                        last = q;
                    }
                }
                for (int n = 0; n < 32; ++n)
                {
                    float seed = n * 2.39996f + i * 1.7f;
                    float u = Mathf.Repeat(.53f * age + n * .618034f, 1);
                    float dust = Mathf.Sin(u * Mathf.PI);
                    float spread = 9 + 39*u + 32*sweep;
                    Vector2 q = Flight(i, age - u * 1.18f * (1-settle));
                    q += new Vector2(Mathf.Sin(seed + u) * spread + 110*sweep*Mathf.Cos(seed),
                        Mathf.Cos(seed) * spread * .64f + 18*u);
                    Halo(mesh, q, 1.3f + 1.6f*dust, 1.2f + dust, Pearl, dust * light * .76f);
                }
                for (int n = 0; n < 24; ++n)
                {
                    float u = n / 24f;
                    float shimmer = .55f + .42f * Mathf.Sin(clock*4.7f + n*63.7f+i);
                    Vector2 q = new Vector2(Mathf.Lerp(river.x,p.x,.7f) + 10*Mathf.Sin(n*21.7f+clock),river.y + 4*n);
                    Halo(mesh, q, 12 + shimmer*49, 2, Honey, shimmer * light * (1-u) * .78f * (1-Ease((age-1.2f)/2.45f)));
                }
                float size = .48f + .68f*Ease((age+.18f)/1.02f) - .16f * settle + .075f*Mathf.Sin(3*clock+i) + .5f*Mathf.Sin(sweep * Mathf.PI);
                Halo(mesh,p,120*size,100*size,Honey,.21f*light);
                Halo(mesh,p,55*size,48*size,Honey,.48f*light);
                Halo(mesh,p,21*size,21*size,Honey,.95f*light);
                Halo(mesh,p,92*size,2.8f,Pearl,.88f*light);
                for (int k=0;k<8;k++)
                {
                    float angle = k * Tau/8 + .095f*Mathf.Sin(age*1.5f+i);
                    Vector2 dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    Vector2 wing = new Vector2(-dir.y,dir.x) * (k%2==0 ? 5f : 2f);
                    Vector2 tip = p + dir * (k%2==0 ? 36 : 19) * size;
                    Triangle(mesh,p,p+wing,tip,Pearl,light);
                    Triangle(mesh,p,p-wing,tip,Pearl,light);
                }
                Halo(mesh,p,11,11,Color.white,light);
            }
        }

        private void Point(VertexHelper mesh, Vector2 p, Color c, float a)
        {
            c.a = Mathf.Clamp01(a);
            mesh.AddVert(origin + new Vector2(p.x,-p.y)*scale, c, Vector2.zero);
        }

        private void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint, float alpha)
        {
            int n = mesh.currentVertCount;
            Point(mesh,a,tint,alpha); Point(mesh,b,tint,alpha*.72f); Point(mesh,c,tint,0);
            mesh.AddTriangle(n,n+1,n+2);
        }

        private void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint, float alpha)
        {
            Vector2 d = Vector2.Perpendicular(b-a).normalized * (.5f*width);
            int n = mesh.currentVertCount;
            Point(mesh,a-d,tint,alpha); Point(mesh,a+d,tint,alpha);
            Point(mesh,b+d,tint,alpha); Point(mesh,b-d,tint,alpha);
            mesh.AddTriangle(n,n+1,n+2); mesh.AddTriangle(n,n+2,n+3);
        }

        private void Halo(VertexHelper mesh, Vector2 p, float rx, float ry, Color tint, float alpha)
        {
            int n = mesh.currentVertCount;
            Point(mesh,p,tint,alpha);
            const int sides = 16;
            for (int j=0;j<sides;j++)
            {
                float a = j*Tau/sides;
                Point(mesh,p+new Vector2(rx*Mathf.Cos(a),ry*Mathf.Sin(a)),tint,0);
                if (j>0) mesh.AddTriangle(n,n+j,n+j+1);
            }
            mesh.AddTriangle(n,n+sides,n+1);
        }
    }
}
