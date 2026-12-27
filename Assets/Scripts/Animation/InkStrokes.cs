using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AnnualPartyLottery
{
    // The pressure curves are authored in Studio/Ink. They contain no roster data.
    // The ink, pulled silk strands and flecks share the same point and release time.
    internal sealed class InkStrokes
    {
        internal struct Seat
        {
            public Vector2 Point;
            public float Span, Angle, Arrival;
            public Vector2 Direction;

            // Test the actual stroke orientations, including vertical stems.
            bool Apart(Seat other, Vector2 axis)
            {
                float a = Mathf.Abs(Vector2.Dot(Direction,axis));
                float b = Mathf.Abs(Vector2.Dot(other.Direction,axis));
                float width = Span * a + other.Span * b;
                float height = Mathf.Min(21,Span*.44f)*Mathf.Sqrt(Mathf.Max(0,1-a*a)) +
                    Mathf.Min(21,other.Span*.44f)*Mathf.Sqrt(Mathf.Max(0,1-b*b));
                return 2*Mathf.Abs(Vector2.Dot(other.Point-Point,axis)) > width + height + 2;
            }

            public bool Intersects(Seat other) =>
                (Point-other.Point).sqrMagnitude < 75*75 && !Apart(other,Direction) &&
                !Apart(other,other.Direction) && !Apart(other,Vector2.Perpendicular(Direction)) &&
                !Apart(other,Vector2.Perpendicular(other.Direction));
        }

        internal readonly List<Seat> Seats = new List<Seat>();
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector4> brush = new List<Vector4>(), motion = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        void Strip(Vector2 p, int kind, float u, float radius, float key, Vector4 timing, bool first)
        {
            int i = vertices.Count;
            var point = new Vector3(p.x, p.y, kind);
            vertices.Add(point);
            vertices.Add(point);
            brush.Add(new Vector4(u, -1, radius, key));
            brush.Add(new Vector4(u, 1, radius, key));
            motion.Add(timing);
            motion.Add(timing);
            if (first) return;
            triangles.Add(i-2); triangles.Add(i-1); triangles.Add(i);
            triangles.Add(i); triangles.Add(i-1); triangles.Add(i+1);
        }

        void Stroke(BinaryReader data, int index, InkTheme theme)
        {
            // RiverBrush flags the three dots of 氵 in the upper byte.
            int tag = data.ReadInt32(), n = data.ReadInt32();
            int letter = tag & 255, drop = tag >> 8;
            var line = new Vector2[n];
            var width = new float[n];
            var length = new float[n];
            for (int i = 0; i < n; i++)
            {
                line[i] = new Vector2(data.ReadSingle(), data.ReadSingle());
                width[i] = data.ReadSingle();
                if (i > 0) length[i] = length[i-1] + Vector2.Distance(line[i], line[i-1]);
            }
            float extent = length[n-1];
            int seats = Mathf.Max(1, Mathf.RoundToInt(extent / (theme == InkTheme.First ? 43f : 51f)));
            float spacing = extent / seats;
            int placed = 0, firstVertex = vertices.Count;
            for (int i = 0; i < n; ++i)
            {
                Vector2 p = line[i], tangent = (line[Mathf.Min(n-1, i+1)] - line[Mathf.Max(0, i-1)]).normalized;
                float u = length[i] / extent;
                float birth = 1.33f + letter * .121f + (198 - p.y) * .00087f + .212f * u;
                float peel = 3.93f + .00053f * (p.x + 800) + .23f * (1 - u) + .065f * Mathf.Sin(index*2.4f);
                if (theme == InkTheme.Gates)
                {
                    // Finish by 2.05s. Hold the name silhouettes before gilding.
                    birth = 1.27f + .106f * letter + .00068f * (215 - p.y) + .155f * u;
                    peel = 3.97f + .00031f * Mathf.Abs(p.x) + .17f * (1 - u) +
                        .045f * Mathf.Sin(index * 2.4f);
                }
                else if (theme == InkTheme.First)
                {
                    birth = 1.25f + .113f * letter + .00074f * (220-p.y) + .168f * u;
                    // Keep each of the three right tips intact until its thread has left.
                    peel = letter == 0 ? 4.75f + index*.17f + .35f*(1-u) :
                        4.68f + (p.x+400)*.00083f + .16f*(1-u);
                }
                else if (theme == InkTheme.River)
                {
                    birth = 1.43f + letter*.152f + (215-p.y)*.00095f + .24f*u;
                    // Negative release codes let a whole dot follow one meteor.
                    peel = drop > 0 ? -drop :
                        4.58f + Mathf.Abs(p.x+315)*.00051f + .18f*(1-u) + .137f*(p.y/190) +
                        .055f*Mathf.Sin(index*2.4f);
                }
                var timing = new Vector4(tangent.x, tangent.y, birth, peel);
                Strip(p, 1, u, width[i] * .5f, index, timing, i == 0);

                if (placed < seats && length[i] >= spacing * (placed + .5f))
                {
                    float angle = Mathf.Repeat(Mathf.Atan2(tangent.y,tangent.x) * Mathf.Rad2Deg + 90, 180) - 90;
                    var seat = new Seat { Point = p, Span = Mathf.Clamp(spacing * .91f, 29, 63),
                        Angle = angle, Direction = tangent, Arrival = birth };
                    for (int nTry = 0; nTry < 3 && seat.Span >= 28; nTry++)
                    {
                        bool clear = true;
                        foreach (var other in Seats)
                            if (seat.Intersects(other)) { clear = false; break; }
                        if (clear) { Seats.Add(seat); break; }
                        seat.Span *= .87f;
                    }
                    placed++;
                }
            }

            if (theme == InkTheme.First && letter == 0)
            {
                // Strips grow continuously from the sampled pen tips. The path carries
                // the top/middle/bottom index, independent of the strand within it.
                var lane = new Vector4(index,line[0].x,line[0].y,0);
                for (int strand=0; strand<11; ++strand)
                    for (int j=0; j<=108; ++j)
                        Strip(line[n-1],4,j/108f,1,strand,lane,j==0);
                Quad(line[n-1],5,index);
            }
            if (drop > 0)
            {
                // One continuous wake, a travelling star and a foreshortened water mark.
                var source = line[n/2];
                for (int i=0; i<=48; ++i)
                    Strip(source,4,i/48f,1,drop,Vector4.zero,i==0);
                Quad(source,5,drop);
                Quad(source,6,drop);
                // Three tributaries follow the camera projection, starting at the impacts.
                for (int i=0; i<=100; ++i)
                    Strip(source,8,i/100f,1,drop,Vector4.zero,i==0);
            }

            // Long fibres leave from both the middle and the outer edges of a stroke.
            for (int i = 1; i < n; i++)
            {
                int j = firstVertex + 2 * i;
                Vector4 time = motion[j];
                Vector2 normal = new Vector2(-time.y, time.x);
                float seed = index * 11.31f + i * 2.399963f;
                Vector2 p = line[i] + normal * (width[i] * .48f * Mathf.Sin(seed));
                if (i % 7 == 2)
                {
                    for (int k = 0; k <= 18; ++k)
                        Strip(p, 2, k / 18f, 1, seed, time, k == 0);
                }
                Strip(p, 3, 0, width[i], seed, time, true);
                Strip(p, 3, 1, width[i], seed, time, false);
            }
        }

        void Quad(Vector2 p, int kind, int key)
        {
            Strip(p,kind,0,1,key,Vector4.zero,true);
            Strip(p,kind,1,1,key,Vector4.zero,false);
        }

        internal Mesh Create(TextAsset pen, InkTheme theme)
        {
            bool river = theme == InkTheme.River;
            if (river)
            {
                Quad(Vector2.zero,0,0);
                for (int i=0; i<448; i++) Quad(Vector2.zero,7,i);
            }
            using (var data = new BinaryReader(new MemoryStream(pen.bytes)))
            {
                int n = data.ReadInt32();
                for (int i = 0; i < n; i++) Stroke(data,i,theme);
            }
            if (theme == InkTheme.Gates)
            {
                // Five live gold knots, each starting on a stroke. Only the visual
                // mesh knows about them. No links to the eventual five winners.
                for (int k = 0; k < 5; k++)
                {
                    for (int i = 0; i <= 40; i++)
                        Strip(Vector2.zero, 4, i / 40f, 1, k, Vector4.zero, i == 0);
                    Quad(Vector2.zero, 5, k);
                }
                // The moving reel comes through the five sparks before the movie
                // brightens. Keep it in this mesh so it remains one draw call.
                for (int k = 0; k < 15; k++)
                    for (int i = 0; i <= 96; i++)
                        Strip(Vector2.zero, 6, i / 96f, 1, k, Vector4.zero, i == 0);
            }
            var mesh = new Mesh { name = theme == InkTheme.First ? "First • sunrise calligraphy" :
                theme == InkTheme.Gates ? "Second • gate calligraphy" : river ? "Third • river calligraphy" : "Fourth • silk calligraphy" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,brush);
            mesh.SetUVs(1,motion);
            mesh.SetTriangles(triangles,0,false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 120);
            Seats.Sort((a,b) => a.Point.x.CompareTo(b.Point.x));
            return mesh;
        }
    }
}
