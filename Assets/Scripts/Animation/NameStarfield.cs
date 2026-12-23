using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnnualPartyLottery
{
    internal sealed class NameStarfield
    {
        // The five depths share a perspective camera. Only the spacing pass uses
        // 1080p coordinates, so a world-space move still produces real parallax.
        private struct Lane
        {
            public Vector3 Origin, Previous, Next;
            public Vector2 Anchor, HalfSize, Center, Extent, Offset;
            public float Depth, Phase, Pace, Sway, Travel, Scale, Ink, Tint, Clearance;
            public int Band, Neighbor;
        }

        private static readonly float[] DepthStops = { 6.3f, 9.1f, 14.1f, 21.2f, 30.5f, 43.5f };
        private static readonly float[] SparsePixels = { 61, 40, 27, 19, 14 };
        private static readonly float[] DensePixels = { 50, 32, 19, 14, 11 };
        private const float Step = 1f / 60;
        private const int Columns = 24, Rows = 27;
        private readonly int[] cells = new int[Columns * Rows];
        private Lane[] lanes = Array.Empty<Lane>();
        private int[] farToNear = Array.Empty<int>();
        private float age, remainder, gatherAge, duration, focalLength, spacing;
        private Vector2 frustum;
        private Matrix4x4 fieldToCamera;
        internal bool HasGathered => duration > 0 && gatherAge >= duration;
        internal bool IsGathering => duration > 0 && !HasGathered;
        internal float GatherProgress => duration > 0 ? Mathf.SmoothStep(0, 1, gatherAge / duration) : 0;

        internal void Reset(List<NameCard> cards, int count, Vector2 halfFrustum, Matrix4x4 cameraToField)
        {
            if (lanes.Length != count)
            {
                lanes = new Lane[count];
                farToNear = new int[count];
            }
            frustum = halfFrustum;
            focalLength = 540f / frustum.y;
            fieldToCamera = cameraToField.inverse;
            age = remainder = gatherAge = duration = 0;
            float density = Mathf.Sqrt(Mathf.InverseLerp(100, 1000, count));
            spacing = Mathf.Lerp(1.25f, 1.07f, density);
            float edge = Mathf.Min(.05f, 4f / Mathf.Max(count, 1));
            float near = edge + Mathf.Min(.12f, 18f / Mathf.Max(count, 1));
            float middle = Mathf.Lerp(near, 1f, Mathf.Lerp(.32f, .16f, density));
            float far = Mathf.Lerp(middle, 1f, .47f);
            int passes = 0;
            for (int i = 0; i < count; i++)
            {
                int index = i + 1;
                float layer = Sample(index, 5), seed = Sample(index, 7);
                int band = layer < edge ? 0 : layer < near ? 1 : layer < middle ? 2 : layer < far ? 3 : 4;
                float depth = Mathf.Lerp(DepthStops[band], DepthStops[band + 1], seed);
                float tint = (band + seed * .62f) / 4.62f;
                float x = Mathf.Lerp(-895, 895, Sample(index, 2));
                float y = Mathf.Lerp(-357, 292, Sample(index, 3));
                float phase = 2 * Mathf.PI * seed;
                if (band == 0)
                {
                    // Stagger the passes between wings and avoid the host controls.
                    x = (passes % 2 == 0 ? -1 : 1) * 573;
                    y = (passes < 2 ? 95 : -141) + 60 * (seed - .5f);
                    phase = passes++ * 1.57f + .25f;
                }
                Vector2 size = cards[i].MeasureStar();
                float pixels = Mathf.Lerp(SparsePixels[band], DensePixels[band], density)
                    * Mathf.Lerp(.9f, 1.1f, Sample(index, 11));
                float scale = Mathf.Min(pixels / size.y, 225 / size.x) * depth / focalLength;
                lanes[i] = new Lane
                {
                    Band = band,
                    Anchor = new Vector2(x, y) * (depth / focalLength),
                    HalfSize = size * (.5f * scale * focalLength),
                    Depth = depth,
                    Phase = phase,
                    Pace = Mathf.Lerp(.59f, .18f, tint) * Mathf.Lerp(.83f, 1.22f, Sample(index, 13)),
                    Sway = Mathf.Lerp(103, 16, tint) * depth / focalLength,
                    Travel = depth * (band == 0 ? .39f : Mathf.Lerp(.32f, .06f, tint)),
                    Scale = scale,
                    Ink = Mathf.Lerp(1f, .54f, tint * tint),
                    Tint = tint,
                    Clearance = 1
                };
            }

            // Keep participant order intact. This second index is for proximity queries only.
            int cursor = 0;
            for (int band = 4; band >= 0; band--)
                for (int i = 0; i < count; i++)
                    if (lanes[i].Band == band)
                        farToNear[cursor++] = i;

            // Settle overlapping bounds before the first visible frame.
            for (int i = 0; i < 20; i++)
                Solve(0);
            Solve(Step);
            // A host shortcut can start gathering before the first LateUpdate.
            for (int i = 0; i < count; i++)
                lanes[i].Origin = cameraToField.MultiplyPoint3x4(lanes[i].Previous);
        }

        private float spiral;

        internal void BeginGather(float seconds, float sweep = .8f)
        {
            gatherAge = 0;
            duration = Mathf.Max(.1f, seconds);
            spiral = sweep;
        }

        internal void Advance(float delta)
        {
            if (duration > 0)
            {
                gatherAge = Mathf.Min(duration, gatherAge + delta);
                return;
            }
            // Interpolate between fixed samples; bound the catch-up work after a pause.
            remainder += Mathf.Min(delta, .1f);
            while (remainder >= Step)
            {
                remainder -= Step;
                age += Step;
                Solve(age + Step);
            }
        }

        private void Solve(float time)
        {
            Array.Clear(cells, 0, cells.Length);
            Vector2 largest = Vector2.zero;
            foreach (int i in farToNear)
            {
                ref Lane lane = ref lanes[i];
                float phase = lane.Phase + time * lane.Pace;
                float z = lane.Depth - lane.Travel * Mathf.Cos(phase);
                // Distant paths tilt towards the optical axis as they approach.
                // This leaves space at the edges for the fast foreground passes.
                float inward = lane.Band == 0 ? 1 : Mathf.Lerp(1, z / lane.Depth, .65f);
                float x = lane.Anchor.x * inward + lane.Sway * Mathf.Sin(phase * .86f + lane.Phase);
                float y = lane.Anchor.y * inward + lane.Sway * .5f * Mathf.Cos(phase * .79f - lane.Phase * 2);
                var projected = new Vector2(x, y) * (focalLength / z);
                lane.Extent = lane.HalfSize * ((lane.Band == 0 ? 1 : spacing) / z);
                lane.Center = projected + lane.Offset * .997f;
                if (lane.Band != 0)
                    KeepInStage(ref lane);

                // A cell contains a linked list of earlier centers. Search just the
                // cells that could touch this label, including unusually long names.
                var reach = lane.Extent + largest;
                int left = Column(lane.Center.x - reach.x), right = Column(lane.Center.x + reach.x);
                int bottom = Row(lane.Center.y - reach.y), top = Row(lane.Center.y + reach.y);
                for (int row = bottom; row <= top; row++)
                    for (int col = left; col <= right; col++)
                        for (int link = cells[row * Columns + col]; link != 0; link = lanes[link - 1].Neighbor)
                            Separate(ref lane, ref lanes[link - 1]);

                int key = Row(lane.Center.y) * Columns + Column(lane.Center.x);
                lane.Neighbor = cells[key];
                cells[key] = i + 1;
                largest = Vector2.Max(largest, lane.Extent);
                lane.Previous = lane.Next;
                lane.Next.z = z;
                lane.Next.x = projected.x;
                lane.Next.y = projected.y;
            }

            for (int i = 0; i < lanes.Length; i++)
            {
                ref Lane lane = ref lanes[i];
                if (lane.Band != 0)
                    KeepInStage(ref lane);
                lane.Offset = lane.Center - new Vector2(lane.Next.x, lane.Next.y);
                lane.Next.x = lane.Center.x * lane.Next.z / focalLength;
                lane.Next.y = lane.Center.y * lane.Next.z / focalLength;
            }
        }

        private static int Column(float x) => Mathf.Clamp((int)((x + 960) / 80), 0, Columns - 1);
        private static int Row(float y) => Mathf.Clamp((int)((y + 540) / 40), 0, Rows - 1);

        private static void KeepInStage(ref Lane lane)
        {
            float side = 939 - lane.Extent.x;
            lane.Center.x = Mathf.Clamp(lane.Center.x, -side, side);
            float inside = Mathf.Abs(lane.Center.x) - lane.Extent.x;
            float top = Mathf.Lerp(250, 334, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(123, 410, inside)));
            float bottom = Mathf.Lerp(-324, -402, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(243, 465, inside)));
            lane.Center.y = Mathf.Clamp(lane.Center.y, bottom + lane.Extent.y, top - lane.Extent.y);
        }

        private static void Separate(ref Lane front, ref Lane back)
        {
            var delta = front.Center - back.Center;
            var distance = front.Extent + back.Extent;
            float dx = distance.x - Mathf.Abs(delta.x), dy = distance.y - Mathf.Abs(delta.y);
            if (dx <= 0 || dy <= 0 || back.Band == 0) return;
            // Prefer sliding along the shorter exit, giving closer names more inertia.
            var move = dx < dy ? new Vector2(Mathf.Sign(delta.x) * dx, 0) :
                new Vector2(0, Mathf.Sign(delta.y) * dy);
            float share = front.Band == 0 ? 0 : front.Tint / (front.Tint + back.Tint);
            move *= .84f;
            front.Center += move * share;
            back.Center -= move * (1 - share);
        }

        internal void Pose(NameCard card, int index, Matrix4x4 cameraToField, Vector3 sphereTarget,
            float sphereScale, float sphereOpacity)
        {
            ref Lane lane = ref lanes[index];
            float safe;
            float progress = GatherProgress;
            Vector3 position;
            if (duration == 0)
            {
                var point = Vector3.LerpUnclamped(lane.Previous, lane.Next, remainder / Step);
                position = lane.Origin = cameraToField.MultiplyPoint3x4(point);
                float outer = (Mathf.Abs(point.x) * focalLength + lane.HalfSize.x) / point.z;
                safe = lane.Clearance = lane.Band == 0 ?
                    1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(858, 1090, outer)) : 1;
            }
            else
            {
                position = Path(index, sphereTarget, progress);
                progress = Arrival(progress, lane.Tint);
                safe = Mathf.Lerp(lane.Clearance, FieldClearance(position), Mathf.SmoothStep(0, 1, progress * 4));
            }
            card.PoseStar(position, Mathf.Lerp(lane.Scale, sphereScale, progress),
                Mathf.Lerp(lane.Ink, sphereOpacity, progress) * safe, Mathf.Lerp(lane.Tint, .43f, progress));
        }

        internal float FieldClearance(Vector3 point) => ScreenClearance(fieldToCamera.MultiplyPoint3x4(point));

        // Capture the same interpolated frame and velocity the audience just saw.
        // The first-prize shuttle works in projected pixels, positive Y upwards.
        internal void ThreadOrigin(int index, out Vector2 pixel, out Vector2 drift, out float depth)
        {
            ref Lane lane = ref lanes[index];
            Vector3 p = fieldToCamera.MultiplyPoint3x4(lane.Origin);
            Vector3 velocity = (lane.Next - lane.Previous) / Step;
            depth = p.z;
            pixel = new Vector2(p.x, p.y) * (focalLength / depth);
            drift = (new Vector2(velocity.x, velocity.y) * focalLength - pixel * velocity.z) / depth;
        }

        internal float ThreadInk(NameCard card, int index, Vector3 position, float travel, float fold)
        {
            ref Lane lane = ref lanes[index];
            float scale = Mathf.Lerp(1, .83f, travel) * Mathf.Lerp(1, .09f, fold);
            float alpha = Mathf.Lerp(lane.Ink, 1, travel) * Mathf.Lerp(lane.Clearance, 1, travel);
            card.PoseThread(position, lane.Scale * scale, alpha * (1 - fold),
                Mathf.Lerp(lane.Tint, 1, travel), fold);
            return lane.HalfSize.x * scale;
        }

        private float ScreenClearance(Vector3 point)
        {
            float z = Mathf.Max(.1f, point.z);
            float x = Mathf.Abs(point.x / (z * frustum.x));
            float y = point.y / (z * frustum.y);
            float edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.89f, 1.1f, x));
            float upperEdge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.54f, .76f, y));
            float title = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .53f, y));
            float upperClearance = upperEdge * Mathf.Lerp(title, 1f,
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .45f, x)));
            float bottom = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.88f, -.72f, y));
            return Mathf.Lerp(.025f, 1f, edge * upperClearance * bottom);
        }

        private static float Arrival(float progress, float depth) =>
            progress - Mathf.Sin(progress * Mathf.PI) * (.14f * depth + .04f);

        internal Vector3 Path(int index, Vector3 target, float progress)
        {
            ref Lane lane = ref lanes[index];
            // Carry the last idle velocity into the first fraction of the inward turn.
            float t = Arrival(progress, lane.Tint);
            float coast = Mathf.Min(gatherAge, .45f);
            var start = lane.Origin + (lane.Next - lane.Previous) * (coast * (1 - coast / .9f) / Step);
            float angle = spiral * t * (.63f + .73f * lane.Tint);
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            var rotated = new Vector3(start.x * c - start.y * s, start.x * s + start.y * c, start.z);
            rotated.z -= Mathf.Sin(t * Mathf.PI) * (1 + 2 * lane.Tint);
            return Vector3.LerpUnclamped(rotated, target, t);
        }

        private static float Sample(int number, int basis)
        {
            float result = 0, factor = 1f / basis;
            while (number > 0)
            {
                result += (number % basis) * factor;
                number /= basis;
                factor /= basis;
            }
            return result;
        }
    }
}
