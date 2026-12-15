using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    // One shared UI mesh. Positions use the same 1920x1080 design space as the
    // stage. The light and its name sample the same arrival time and target.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WinnerLights : MaskableGraphic
    {
        private static readonly Vector2 Center = new Vector2(960, 632);
        private static readonly Color Amber = new Color(1, .48f, .08f);
        private static readonly Color Gold = new Color(1, .80f, .36f);
        private static readonly Color WhiteGold = new Color(1, .98f, .84f);
        private static readonly Color Wine = new Color(.20f, .01f, .025f);
        private static readonly Vector2[] Circle = UnitCircle();
        private int count, columns;
        private float elapsed, interval, flight, fade, scale;
        private VertexHelper mesh;

        internal void Configure(int size, int across, float stagger, float seconds)
        {
            count = size;
            columns = across;
            interval = Mathf.Min(stagger, .6f * seconds / Mathf.Max(count - 1, 1));
            float window = seconds - (count - 1) * interval;
            flight = window * (count == 1 ? .28f : .50f);
            fade = window - flight;
        }

        internal void Sample(float seconds)
        {
            elapsed = seconds;
            SetVerticesDirty();
        }

        // The hero's name and the host's button stay still for photos. Only the
        // fine light behind them continues after the last reveal.
        internal void HoldFinale(float seconds)
        {
            if (seconds - elapsed >= .03f) Sample(seconds);
        }

        internal float Appearance(int i) => Mathf.Clamp01((elapsed - i * interval - flight) / fade);

        private Vector2 Target(int i)
        {
            int row = i / columns, rowSize = Mathf.Min(columns, count - row * columns);
            float x = 960 + (i % columns - .5f * (rowSize - 1)) * (columns == 4 ? 406 : 336);
            return new Vector2(x, count == 1 ? 606 : count <= columns ? 652 : 519 + row * 205);
        }

        internal Rect Slot(int i)
        {
            var center = Target(i);
            float w = count == 1 ? 1260 : columns == 4 ? 380 : 317;
            float h = count == 1 ? 340 : count == 5 ? 180 : 152;
            return UiKit.Area(center.x - w / 2, center.y - h / 2, w, h);
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            if (count == 0) return;
            mesh = helper;
            scale = rectTransform.rect.width / 1920f;
            // Tapering filigree either side of the award title.
            for (int side = -1; side <= 1; side += 2)
            {
                var end = new Vector2(960 + side * 372, 334);
                float a = Mathf.SmoothStep(0, 1, elapsed / .42f);
                Line(end, end + Vector2.right * side * 283, 1.8f, Gold, a, 0);
                Star(end, 11, a);
            }
            if (count == 1) Finale();
            else
            {
                if (count != 5)
                    Glow(Center, 275, 218, Amber, .86f * (1 - Mathf.SmoothStep(0, 1, elapsed / (flight + interval * count))));
                for (int i = 0; i < count; i++) Trace(i);
            }
        }

        private void Trace(int index)
        {
            bool five = count == 5;
            var end = Target(index);
            float offset = Mathf.Abs(index - 2);
            var start = five ? new Vector2(end.x, 425 + 27 * offset + 31 * Mathf.Max(0, offset - 1)) : Center;
            float u = (elapsed - index * interval) / flight;
            float arrival = Appearance(index);
            if (five)
            {
                float pulse = 1 - Mathf.SmoothStep(0, 1, u);
                Glow(start, 100, 100, Amber, .89f * pulse);
                Glow(start, 44, 44, WhiteGold, pulse);
                if (pulse > .001f)
                {
                    var prev = start + new Vector2(35,-9);
                    for (int k=1; k<=32; k++)
                    {
                        var dir = Unit(k*Mathf.PI/16);
                        var p = start + new Vector2(dir.x*35,dir.y*18-dir.x*9);
                        Line(prev,p,2.5f,Gold,pulse,pulse);
                        prev=p;
                    }
                }
                Star(start, 11 + 20 * pulse, .9f);
            }
            if (u < 0) return;
            if (five && u < .86f) LaunchSparkles(start, index, u / .86f);
            if (u < 1.55f)
            {
                float bend = five ? 41 : count == 8 ? 207 : 153;
                var arc = five ? Vector2.right * (index % 2 == 0 ? bend : -bend) :
                    new Vector2((end.x > 960 ? -1 : 1) * 67, index < columns ? -bend : bend);
                float t = Mathf.Min(1, u);
                float alpha = 1 - Mathf.SmoothStep(0, 1, (u - 1) / .55f);
                var prev = start;
                for (int k = 0; k <= 26; k++)
                {
                    float f = k / 26f;
                    float p = Mathf.Lerp(Mathf.Max(0, u - .72f), t, f);
                    var point = Vector2.Lerp(start, end, p) + arc * Mathf.Sin(p * Mathf.PI);
                    if (k > 0)
                    {
                        float light = f * f * alpha;
                        Line(prev, point, 22 * f, Amber, light * .14f, light * .14f);
                        Line(prev, point, 7 * f, Gold, light * .55f, light * .55f);
                        Line(prev, point, 2.6f * f, WhiteGold, light, light);
                        if (k % 3 == 0)
                            Star(point + 19 * Unit(k * 2.4f + index) * (1 - f), 3, light);
                    }
                    prev = point;
                }
                Glow(prev, 86, 76, Amber, alpha);
                Star(prev, 31, alpha);
            }
            if (arrival <= 0) return;
            float lit = Mathf.SmoothStep(0, 1, arrival * 2);
            float width = columns == 4 ? 184 : 151;
            Glow(end, width * 1.5f, 134, Wine, lit);
            Glow(end, width, 112, Amber, .52f * (1 - arrival));
            Plinth(end + Vector2.up * (five ? 83 : 70), width, lit);
            if (count == 8)
            {
                // An oblique orbit and two pinpricks recall each branch of the galaxy.
                var prev = end + new Vector2(181,-29);
                for (int k = 1; k <= 48; k++)
                {
                    var dir = Unit(k * Mathf.PI / 24);
                    var point = end + new Vector2(181*dir.x, 64*dir.y - 29*dir.x);
                    float hue = lit * (.11f + .53f * Mathf.Pow(Mathf.Abs(dir.x), 5));
                    Line(prev, point, 1.65f, Gold, hue, hue);
                    prev = point;
                }
                var axis = Unit((1-arrival)*Mathf.PI + .14f);
                var offsetPoint = new Vector2(181*axis.x, 64*axis.y - 29*axis.x);
                Star(end + offsetPoint, 14, lit);
                Star(end - offsetPoint, 8, lit);
            }
            if (five)
            {
                var top = end - Vector2.up * 88;
                Line(start, top, 1.7f, Gold, lit, 0);
                Glow(top, 100, 130, Amber, .32f * lit);
                Star(top, 22, lit);
                for (int sign = -1; sign <= 1; sign+=2)
                {
                    var prev = top;
                    for (int j=1; j<=26; j++)
                    {
                        float s = j*Mathf.PI/26;
                        var p = end + new Vector2(sign*151*Mathf.Sin(s),-86*Mathf.Cos(s));
                        float opacity = lit*(.79f-.50f*Mathf.Sin(s));
                        Line(prev,p,2.1f,Gold,opacity,opacity);
                        Line(prev,p,10,Amber,.17f*opacity,.17f*opacity);
                        prev = p;
                    }
                    Star(top+new Vector2(sign*35,2), 8, lit);
                    Star(end+Vector2.right*(sign*151), 9, lit);
                }
            }
        }

        private void LaunchSparkles(Vector2 at, int index, float t)
        {
            float spread = t * (2 - t);
            float light = Mathf.SmoothStep(0, 1, t * 12) * (1 - Mathf.SmoothStep(0, 1, t));
            float radius = 24 + 120 * spread;
            var previous = at + Vector2.right * radius;
            for (int k = 1; k <= 40; k++)
            {
                var dir = Unit(k * Mathf.PI * .05f);
                dir.y *= .53f;
                var point = at + dir * radius;
                Line(previous, point, 8, Amber, .32f * light, .32f * light);
                Line(previous, point, 2, WhiteGold, light, light);
                previous = point;
            }
            for (int k = 0; k < 21; k++)
            {
                var dir = Unit(k * 2.4f + index + .22f * spread);
                dir.y *= .55f;
                var tip = at + dir * (14 + (93 + k * 17 % 61) * spread);
                Line(tip - dir * (32 * (1 - t)), tip, 2.7f, Gold, 0, light);
                Star(tip, 6 + k % 7, light);
            }
        }

        private void Plinth(Vector2 center, float radius, float alpha)
        {
            Glow(center, radius * 1.1f, 42, Amber, .51f * alpha);
            for (int side = -1; side <= 1; side += 2)
            {
                var end = center + Vector2.right * side * radius * alpha;
                Line(center, end, 2.4f, Gold, alpha, 0);
                Line(center, end, 9, Amber, alpha * .16f, 0);
                var inset = center + Vector2.right * side * 17;
                Line(inset, inset + Vector2.up * 6 + Vector2.right * side * 33, 1.8f, Gold, alpha*.86f, 0);
            }
            Star(center, count == 1 ? 26 : 13, alpha);
        }

        private void Finale()
        {
            float t = Appearance(0);
            var at = Vector2.Lerp(Center, Target(0), Mathf.SmoothStep(0, 1, elapsed / flight));
            float flare = 1 - Mathf.SmoothStep(0, 1, t * 2);
            float breath = .5f + .5f * Mathf.Sin(elapsed*1.32f);
            Glow(at, 846, 366, Amber, .20f + .06f*breath + .64f*flare);
            Glow(at, 372, 76, WhiteGold, flare);
            Star(at, 101, flare);
            float open = Mathf.SmoothStep(0, 1, elapsed / (flight + .65f));
            // Dark centre, luminous outer edge. Protect contrast as the flare settles.
            Glow(at, 746, 249, Wine, .87f*(1-flare));
            var basePoint = at + Vector2.up*208;
            Glow(basePoint, 540, 64, Gold, open*(.26f+.08f*breath));
            Plinth(basePoint, 503, open);
            for (int side = -1; side <= 1; side += 2)
            {
                Firework(side, elapsed - (side < 0 ? .49f : .82f));
                Laurel(at,side,open);
                float sweep = Mathf.Repeat(elapsed*.23f + .04f*side, 1);
                var glint = basePoint + Vector2.right * side * 480 * sweep;
                Star(glint, 13, Mathf.Sin(sweep*Mathf.PI)*open);
                for (int i = 0; i < 52; i++)
                {
                    float p = i * 2.4f;
                    float twinkle = .5f + .5f * Mathf.Sin(p + elapsed*1.86f);
                    float drift = Mathf.Repeat(p*.51f + side*.24f + elapsed*(.036f+.011f*(i%5)),1);
                    var pos = new Vector2(960 + side * (600 + 293 * Mathf.Abs(Mathf.Sin(p))
                        + 29*Mathf.Sin(drift*5+p)), 964-846*drift);
                    float opacity = (.25f+.52f*twinkle) * open * Mathf.Sin(Mathf.PI*drift);
                    Star(pos, 3 + i%6 + twinkle*5, opacity);
                }
                // Two staggered falling sprays of gold foil frame the central name.
                for (int i=0; i<92; i++)
                {
                    float t0 = elapsed - .14f - (i%4)*.46f;
                    float t1 = Mathf.Clamp01(t0 / (1.75f + .13f*(i%6)));
                    if (t1<=0 || t1>=1) continue;
                    float p = i*2.4f + side;
                    float rise = 4*t1*(1-t1);
                    var point = new Vector2(960 + side*(808 - (174+159*Mathf.Cos(p))*t1 + 88*Mathf.Sin(p+t1*6)),
                        954 - (475+314*Mathf.Cos(3*p))*rise + 96*t1);
                    var turn = Unit(p+t1*11);
                    float w = 1.5f + 4*Mathf.Abs(Mathf.Sin(p+13*t1));
                    Line(point-turn*8,point+turn*8,w,i%3==0 ? WhiteGold : Gold,.9f*rise,.5f*rise);
                }
            }
        }

        // Fine tapered stems with two-tone folded leaves. The reserved width
        // for the longest name is 1,121 px, including character spacing.
        private static Vector2 Stem(Vector2 at, int side, float t) => at +
            new Vector2(side*(468 + 246*Mathf.Sin(t*2)), 208 - 391*t*(.29f+.71f*t));

        private void Laurel(Vector2 at, int side, float open)
        {
            var prev = Stem(at,side,0);
            float pulse = Mathf.Repeat(elapsed*.21f,1)*1.45f-.22f;
            for (int i=1; i<=44; i++)
            {
                float f = i/44f;
                float alpha = Mathf.Clamp01((open-f)*4+1) * open;
                var p = Stem(at,side,f);
                Line(prev,p,3.6f-f*2,Gold,alpha,alpha);
                Line(prev,p,12,Amber,alpha*.16f,alpha*.16f);
                if (i % 3 == 0 && f < .97f)
                {
                    var direction = (p-prev).normalized;
                    var normal = new Vector2(-direction.y,direction.x);
                    float size = .72f+.28f*Mathf.Sin(f*Mathf.PI);
                    float shine = Mathf.Clamp01(1-Mathf.Abs(pulse-f)*6);
                    for (int sign=-1; sign<=1; sign+=2)
                    {
                        var tip = p + (direction*45 + normal*sign*36)*size*alpha;
                        var middle = (p+tip)*.5f;
                        var fold = (normal*9-direction*sign*7)*size;
                        var hue = Color.Lerp(Gold,WhiteGold,shine);
                        hue.a = alpha * (.73f+.25f*shine);
                        int v = mesh.currentVertCount;
                        Add(p,hue); Add(middle+fold,hue); Add(tip,hue);
                        Add(middle-fold,new Color(1,.49f,.08f,alpha*.61f));
                        mesh.AddTriangle(v,v+1,v+2);
                        mesh.AddTriangle(v,v+2,v+3);
                    }
                    if (shine > 0) Star(p, 15, shine*alpha);
                }
                prev = p;
            }
            Star(prev,22,open);
        }

        // Decelerating comets with gravity. The trails fan out above the
        // laurel, away from the heading, and dissolve before the photo hold.
        private void Firework(int side, float seconds)
        {
            float u = seconds/1.92f;
            if (u <= 0 || u >= 1) return;
            var origin = new Vector2(960+side*682, 210+side*24);
            float flash = Mathf.SmoothStep(0,1,u*22)*(1-Mathf.SmoothStep(0,1,u*3));
            Glow(origin, 244,185,Amber,.74f*flash);
            Star(origin,63,flash);
            for (int i=0; i<47; i++)
            {
                float theta = i*2.4f + side;
                float t = Mathf.Clamp01(u*(1+.06f*(i%6)));
                float opacity = Mathf.SmoothStep(0,1,t*10)*(1-Mathf.SmoothStep(0,1,(t-.29f)*1.41f));
                var dir=Unit(theta)*(146+i*29%91);
                dir.y *= .85f;
                float tail = Mathf.Max(0,t-.15f);
                var p = origin + dir*(t*(2-t)) + Vector2.up*(150*t*t);
                var previous = origin + dir*(tail*(2-tail)) + Vector2.up*(150*tail*tail);
                Line(previous,p,6,Amber,0,.30f*opacity);
                Line(previous,p,2.2f,Gold,0,opacity);
                Star(p,5+i%7,opacity);
            }
        }

        private static Vector2 Unit(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        private void Star(Vector2 at, float size, float alpha)
        {
            if (alpha <= 0) return;
            if (size < 11)
            {
                // One feathered diamond for tiny stars, reserving the full
                // eight-stroke glint for highlights readable at stage size.
                int v = mesh.currentVertCount;
                Add(at,new Color(1,.96f,.72f,alpha));
                var edge = new Color(1,.68f,.17f,0);
                Add(at-Vector2.right*(size*.67f),edge);
                Add(at-Vector2.up*size,edge);
                Add(at+Vector2.right*(size*.67f),edge);
                Add(at+Vector2.up*size,edge);
                for (int k=0; k<4; k++) mesh.AddTriangle(v,v+1+k,v+1+(k+1)%4);
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                var direction = Circle[i*6];
                Line(at, at + direction * size, size * .26f, Gold, alpha, 0);
                Line(at, at + direction * size * .63f, size * .10f, WhiteGold, alpha, 0);
            }
        }

        private static Vector2[] UnitCircle()
        {
            var circle = new Vector2[25];
            for (int i=0; i<circle.Length; i++) circle[i] = Unit(i*Mathf.PI/12);
            return circle;
        }

        private void Glow(Vector2 at, float w, float h, Color tint, float strength)
        {
            if (strength <= 0) return;
            const int steps = 24;
            for (int j = 0; j <= 4; j++)
            {
                float r = j / 4f;
                tint.a = strength * (1 - r) * (1 - r);
                for (int i = 0; i <= steps; i++)
                {
                    var p = Circle[i];
                    int v = mesh.currentVertCount;
                    Add(at + new Vector2(w * p.x, h * p.y) * r, tint);
                    if (i == 0 || j == 0) continue;
                    mesh.AddTriangle(v - steps - 2, v - 1, v);
                    mesh.AddTriangle(v - steps - 2, v, v - steps - 1);
                }
            }
        }

        private void Line(Vector2 a, Vector2 b, float width, Color tint, float start, float end)
        {
            var v = b - a;
            var normal = new Vector2(-v.y, v.x).normalized * (width * .5f);
            int n = mesh.currentVertCount;
            tint.a = start;
            Add(a - normal, tint);
            Add(a + normal, tint);
            tint.a = end;
            Add(b + normal, tint);
            Add(b - normal, tint);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }

        private void Add(Vector2 p, Color tint) =>
            mesh.AddVert(new Vector3((p.x - 960) * scale, (540 - p.y) * scale, 0), tint, Vector2.zero);
    }
}
