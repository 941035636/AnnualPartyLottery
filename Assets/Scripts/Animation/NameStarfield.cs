using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnnualPartyLottery
{
    internal sealed class NameStarfield
    {
        // Every name gets a turn at the same near plane. Text stays a fixed size
        // in world space; perspective, not a font swap, carries it toward the viewer.
        private struct Lane
        {
            public Vector3 Origin, Previous, Next;
            public Vector2 Anchor, HalfSize, Center, Extent, Offset;
            public float Pass, Phase, Pace, Sway, Travel, Scale, Ink, Tint;
            public int Neighbor;
        }

        private const float NearPlane = 8.5f, PassSeconds = 12f;
        private const float Step = 1f / 60;
        private const int Columns = 24, Rows = 27;
        private readonly int[] cells = new int[Columns * Rows];
        private Lane[] lanes = Array.Empty<Lane>();
        private float age, remainder, gatherAge, duration, focalLength, spacing;
        private Vector2 frustum;
        private Matrix4x4 fieldToCamera;
        internal bool HasGathered => duration > 0 && gatherAge >= duration;
        internal bool IsGathering => duration > 0 && !HasGathered;
        internal float GatherProgress => duration > 0 ? Mathf.SmoothStep(0, 1, gatherAge / duration) : 0;

        internal void Reset(List<NameCard> cards, int count, Vector2 halfFrustum, Matrix4x4 cameraToField)
        {
            if (lanes.Length != count) lanes = new Lane[count];
            frustum = halfFrustum;
            focalLength = 540f / frustum.y;
            fieldToCamera = cameraToField.inverse;
            age = remainder = gatherAge = duration = 0;
            // Reserve room for the longest name at the front, and leave the rear
            // plane legible. Denser lists use a smaller footprint at both extremes.
            float density = Mathf.InverseLerp(42, 100, count);
            float crowd = Mathf.Sqrt(Mathf.Min(1f, 100f / Mathf.Max(1, count)));
            float nearHeight = Mathf.Lerp(65, 55, density) * crowd;
            float farHeight = Mathf.Lerp(26, 22, density) * crowd;
            spacing = Mathf.Lerp(1.31f, 1.19f, density);

            for (int i = 0; i < count; i++)
            {
                int index = i + 1;
                Vector2 size = cards[i].MeasureStar();
                float pixels = nearHeight * Mathf.Lerp(.94f, 1.08f, Sample(index, 11));
                float scale = Mathf.Min(pixels / size.y, 408 / size.x) * NearPlane / focalLength;
                float back = size.y * scale * focalLength / farHeight;
                float x = Mathf.Lerp(-826, 826, Sample(index, 2));
                float y = Mathf.Lerp(-334, 278, Sample(index, 3));
                lanes[i] = new Lane
                {
                    // Different low-discrepancy sequences for depth, orbit and position.
                    // The visual phase never changes the order or identity of the cards.
                    Pass = 2 * Mathf.PI * Sample(index, 5),
                    Phase = 2 * Mathf.PI * Sample(index, 7),
                    Anchor = new Vector2(x, y) * (NearPlane / focalLength),
                    HalfSize = size * (.5f * scale * focalLength),
                    Pace = Mathf.Lerp(.29f, .58f, Sample(index, 13)),
                    Sway = Mathf.Lerp(66, 139, Sample(index, 17)) * NearPlane / focalLength,
                    Travel = Mathf.Max(1, back - NearPlane),
                    Scale = scale,
                    Ink = 1
                };
            }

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
            for (int i = 0; i < lanes.Length; i++)
            {
                ref Lane lane = ref lanes[i];
                float phase = lane.Phase + time * lane.Pace;
                float pass = lane.Pass + time * (2 * Mathf.PI / PassSeconds);
                float depth = .5f - .5f * Mathf.Cos(pass);
                float z = NearPlane + lane.Travel * depth;
                lane.Tint = .04f + .81f * depth;
                lane.Ink = 1 - .27f * depth;

                // Guide the orbit inward as it recedes. The independent lateral
                // motion still has stronger parallax in the foreground.
                float inward = Mathf.Lerp(z / NearPlane, 1, .17f);
                float x = lane.Anchor.x * inward + lane.Sway * Mathf.Sin(phase);
                float y = lane.Anchor.y * inward + lane.Sway * .53f * Mathf.Cos(phase * .79f - lane.Phase * 2);
                var projected = new Vector2(x, y) * (focalLength / z);
                lane.Extent = lane.HalfSize * (spacing / z);
                lane.Center = projected + lane.Offset * .994f;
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
            if (dx <= 0 || dy <= 0) return;
            // Prefer sliding along the shorter exit, giving closer names more inertia.
            var move = dx < dy ? new Vector2(Mathf.Sign(delta.x) * dx, 0) :
                new Vector2(0, Mathf.Sign(delta.y) * dy);
            float share = (.12f + front.Tint) / (.24f + front.Tint + back.Tint);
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
                safe = 1;
            }
            else
            {
                position = Path(index, sphereTarget, progress);
                progress = Arrival(progress, lane.Tint);
                safe = Mathf.Lerp(1, FieldClearance(position), Mathf.SmoothStep(0, 1, progress * 4));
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

        internal void PenStyle(int index, out float scale, out float alpha, out float tint)
        {
            ref Lane lane = ref lanes[index];
            scale = lane.Scale;
            alpha = lane.Ink;
            tint = lane.Tint;
        }

        internal float ThreadInk(NameCard card, int index, Vector3 position, float travel, float fold)
        {
            ref Lane lane = ref lanes[index];
            float scale = Mathf.Lerp(1, .83f, travel) * Mathf.Lerp(1, .09f, fold);
            float alpha = Mathf.Lerp(lane.Ink, 1, travel);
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
