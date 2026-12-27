using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AnnualPartyLottery
{
    internal enum InkTheme { None, Plaques, River, Gates, First }

    // Original cards are borrowed from the idle stage. Impressions
    // live under a separate branch and never enter the roster, ID list or draw.
    internal sealed class GildedInk : System.IDisposable
    {
        internal static InkTheme ThemeFor(string award) =>
            award == "first" ? InkTheme.First :
            award == "second" ? InkTheme.Gates : award == "third" ? InkTheme.River :
            award == "fourth" ? InkTheme.Plaques : InkTheme.None;

        internal static float LeadFor(InkTheme theme) =>
            theme == InkTheme.First ? 4f :
            theme == InkTheme.Gates ? 3.8f : theme == InkTheme.River ? 3.85f :
            theme == InkTheme.Plaques ? 3.45f : 0f;

        internal float Lead { get; }
        readonly bool river, gates, first;
        const float GoldenAngle = 2.399963f;
        readonly Transform loom;
        readonly MeshRenderer renderer;
        readonly Mesh mesh;
        readonly Material material;
        readonly List<InkStrokes.Seat> seats;
        readonly List<NameCard> copies = new List<NameCard>();
        readonly TMP_FontAsset font;
        readonly int layer;
        readonly Vector3[] trail = new Vector3[12];
        readonly int clock = Shader.PropertyToID("_Beat");
        readonly Shuttle[] threads;
        readonly int[] sorted;
        readonly float[] x;
        int count;
        bool writing, borrowed;
        internal bool Ready { get; private set; }

        private struct Shuttle
        {
            internal NameCard Card;
            internal float Depth, Alpha, Tint, Scale, Start, Finish, Angle, Width, Height, FinalScale;
            internal Vector2 From, Drift, Bend, To;
            internal Vector2 At(float time, out float u)
            {
                float t = Mathf.Max(0, time - Start);
                float coast = Mathf.Min(.54f,t);
                var origin = From + Drift * (coast * (1 - coast / 1.08f));
                u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / (Finish - Start)));
                return Vector2.Lerp(origin, To, u) + Bend * (4 * u * (1-u));
            }
        }

        internal GildedInk(Transform field, int renderLayer, TMP_FontAsset typeface, Shader shader, TextAsset pen, InkTheme theme)
        {
            river = theme == InkTheme.River;
            gates = theme == InkTheme.Gates;
            first = theme == InkTheme.First;
            Lead = LeadFor(theme);
            font = typeface;
            layer = renderLayer;
            var strokes = new InkStrokes();
            mesh = strokes.Create(pen, theme);
            seats = strokes.Seats;
            material = new Material(shader);
            var panel = new GameObject(first ? "First Ink" : gates ? "Gate Ink" : river ? "Star Ink" : "Gilded Ink", typeof(MeshFilter), typeof(MeshRenderer)) {layer = layer};
            panel.transform.SetParent(field,false);
            panel.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = panel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -2;
            renderer.enabled = false;
            loom = new GameObject("Visual impressions only").transform;
            loom.SetParent(field,false);
            loom.gameObject.SetActive(false);
            threads = new Shuttle[seats.Count];
            sorted = new int[seats.Count];
            x = new float[seats.Count];
        }

        internal void Prepare(IReadOnlyList<Participant> people)
        {
            count = people.Count;
            Ready = false;
            if (count <= 0 || count > seats.Count) return;
            // TMP initialises its RectTransform in Awake. Construct while the parent
            // is active, then take the entire branch off stage before the next frame.
            loom.gameObject.SetActive(true);
            try
            {
                while (copies.Count < seats.Count-count)
                    copies.Add(new NameCard(loom,font,null,null,layer,false));
                for (int i=0; i<copies.Count; i++) copies[i].Active(i<seats.Count-count);
            }
            finally { loom.gameObject.SetActive(false); }
            Ready = true;
        }

        // Reserve one seat per participant in the same left-to-right order.
        // Fill the remaining short brush segments by fanning out each original.
        internal void Begin(List<NameCard> originals, IReadOnlyList<Participant> people,
            NameStarfield field, float pixel)
        {
            for (int i=0; i<count; i++)
            {
                ref var s = ref threads[i];
                field.ThreadOrigin(i,out s.From,out s.Drift,out s.Depth);
                field.PenStyle(i,out s.Scale,out s.Alpha,out s.Tint);
                s.Card = originals[i];
                s.Width = s.Card.InkSize.x;
                s.Height = s.Card.InkSize.y;
                s.Start = 0;
                x[i] = s.From.x;
                sorted[i] = i;
            }
            System.Array.Sort(x,sorted,0,count);
            int next = count;
            for (int j=0; j<count; j++)
            {
                int index=sorted[j];
                int a=j*seats.Count/count, b=(j+1)*seats.Count/count;
                Position(ref threads[index],(a+b)/2,pixel);
            }
            for (int j=0; j<count; j++)
            {
                int a=j*seats.Count/count, b=(j+1)*seats.Count/count;
                int mid=(a+b)/2;
                for (int k=a; k<b; k++)
                {
                    if (k == mid) continue;
                    // The echo of a name lands several columns from its source.
                    // No new participant is created and the ordering of the pool is untouched.
                    int sibling = k-a-(k > mid ? 1 : 0);
                    int shift = Mathf.RoundToInt(count*Mathf.Repeat(.22f+sibling*.56f,1));
                    int index = sorted[(j+shift)%count];
                    ref var s=ref threads[next];
                    s=threads[index];
                    s.Card=copies[next-count];
                    s.Card.Impression(people[index]);
                    s.Start=.31f+.33f*Mathf.Repeat(k*.618034f,1);
                    s.From=threads[index].At(s.Start,out _);
                    Position(ref s,k,pixel);
                    s.Bend += new Vector2(8,110*Mathf.Cos(k*GoldenAngle));
                    s.Scale *= .28f;
                    next++;
                }
            }
            borrowed = writing = true;
            loom.gameObject.SetActive(true);
            renderer.enabled = true;
        }

        private void Position(ref Shuttle s,int k,float pixel)
        {
            var seat=seats[k];
            float phase=k*GoldenAngle;
            s.To=seat.Point;
            s.Finish=seat.Arrival;
            s.Angle=seat.Angle;
            s.Bend=new Vector2(65*Mathf.Cos(phase)+.12f*s.From.y,105*Mathf.Sin(phase));
            if (river)
            {
                // Sweep in a shallow arc around the moving centre of each letter.
                s.Bend = Vector2.Perpendicular(s.To - s.From)*.21f +
                    new Vector2(36*Mathf.Cos(phase), 82*Mathf.Sin(phase)+53);
            }
            else if (first)
            {
                // Fan the starfield out slightly, then gather in rising arcs.
                s.Bend = new Vector2(.105f*s.From.x + 35*Mathf.Cos(phase),
                    60 + .14f*s.From.y + 52*Mathf.Sin(phase));
            }
            else if (gates)
            {
                // The two halves bow away from the centre, then close on the nib.
                float side = s.To.x < 0 ? -1 : 1;
                s.Bend = new Vector2(side * (58 + 42 * Mathf.Cos(phase)),
                    40 + 78 * Mathf.Sin(phase) + .08f * s.From.y);
            }
            s.FinalScale=Mathf.Min(seat.Span/s.Width,(river ? 20f : 23f)/s.Height)*pixel*s.Depth;
        }

        internal void Draw(float t, float pixel, Matrix4x4 cameraToField, PrizeStage stage)
        {
            // Once the silk is fully in the film, retire the overlay before the doors or mountains rise.
            if ((gates && t >= Lead + 3.1f) || (first && t >= Lead + 3.65f))
            {
                renderer.enabled = false;
                return;
            }
            material.SetVector(clock,new Vector4(t,t-Lead,0,0));
            if (!writing) return;
            stage.BeginThreads();
            for(int i=0; i<threads.Length; i++)
            {
                ref var s=ref threads[i];
                bool extra=i>=count;
                Vector2 head=s.At(t,out var u);
                float fold = first ?
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.57f,2.99f,t-s.To.x*.00012f)) :
                    gates ?
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.49f,2.94f,t-s.To.x*.00014f)) :
                    river ?
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.87f,3.37f,t-s.To.x*.00037f)) :
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.66f,3.16f,t-s.To.x*.00025f));
                float unit=pixel*s.Depth;
                float scale=Mathf.Lerp(s.Scale,s.FinalScale,u);
                float alpha=Mathf.Lerp(s.Alpha,1,u)*(1-fold);
                if(extra) alpha*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.92f,u));
                head*=1+(first ? .05f : .043f)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.24f,3.97f,t));
                Vector3 pos=cameraToField.MultiplyPoint3x4(new Vector3(head.x*unit,head.y*unit,s.Depth));
                s.Card.PoseStar(pos,scale,alpha,Mathf.Lerp(s.Tint,.31f,u));
                s.Card.Turn(s.Angle*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,u)));
                if(u<=.02f || t>s.Finish+.21f) continue;
                trail[0]=pos;
                for(int k=1;k<trail.Length;k++)
                {
                    Vector2 q=s.At(t-.032f*k,out _);
                    trail[k]=cameraToField.MultiplyPoint3x4(new Vector3(q.x*unit,q.y*unit,s.Depth));
                }
                float flow=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(s.Finish-.29f,s.Finish+.21f,t));
                stage.DrawThread(trail,unit,s.Width*.5f*scale/unit,u,extra ? .45f : .32f,flow * Mathf.SmoothStep(0,1,u*2.6f));
            }
            stage.EndThreads();
            if (t > (first ? 3.25f : gates ? 3.15f : river ? 3.73f : 3.42f))
            {
                loom.gameObject.SetActive(false);
                writing=false;
            }
        }

        internal void Clear()
        {
            if (borrowed)
                for (int i=0; i<count; i++) threads[i].Card.Turn(0);
            renderer.enabled=false;
            loom.gameObject.SetActive(false);
            Ready=writing=borrowed=false;
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
