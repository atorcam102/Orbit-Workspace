using System.Collections.Generic;
using UnityEngine;

namespace Orbit.Runtime
{
    // Choose a clear sightline for a new card. Existing pins, card bindings and
    // user positions are read-only here, even when the board is crowded.
    internal static class PanelSpacing
    {
        internal static Pose Lane(int side) => new Pose(
            new Vector3(side * 1.005f, 0, side == 0 ? 2f : 2.08f),
            Quaternion.Euler(0, side * 23, 0));

        internal static Pose View(Transform eye)
        {
            var forward = Vector3.ProjectOnPlane(eye.localRotation * Vector3.forward, Vector3.up);
            return new Pose(eye.localPosition, forward.sqrMagnitude > .0001f
                ? Quaternion.LookRotation(forward) : Quaternion.identity);
        }

        // Perspective bounds at unit depth, including the near edge of a tilted panel.
        private static Rect Project(Pose at, Vector2 half)
        {
            var right = at.rotation * Vector3.right * half.x;
            var up = at.rotation * Vector3.up * half.y;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < 4; ++i)
            {
                var point = at.position + ((i & 1) == 0 ? right : -right) + ((i & 2) == 0 ? up : -up);
                if (point.z < .05f) continue;
                var screen = new Vector2(point.x, point.y) / point.z;
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }
            return min.x > max.x ? default : Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        internal static Pose Choose(int side, Pose view, SpatialPanel[] panels, bool[] occupied)
        {
            var bounds = new List<Rect>(2);
            for (int i = 0; i < occupied.Length; ++i)
            {
                if (!occupied[i] || i == side + 1) continue;
                var projected = Project(RoomSpace.ToTracking(panels[i].RestingPose, view), panels[i].HalfSize);
                if (projected.width > 0) bounds.Add(projected);
            }

            var best = Lane(side);
            var half = panels[side + 1].HalfSize;
            float cost = float.PositiveInfinity;
            bool Try(Pose at)
            {
                var target = Project(at, half);
                float area = 0;
                foreach (var other in bounds)
                {
                    const float gap = .015f;
                    float w = Mathf.Min(other.xMax, target.xMax) - Mathf.Max(other.xMin, target.xMin) + gap;
                    float h = Mathf.Min(other.yMax, target.yMax) - Mathf.Max(other.yMin, target.yMin) + gap;
                    if (w > 0 && h > 0) area += w * h;
                }
                float score = area / (target.width * target.height);
                if (score < cost) { cost = score; best = at; }
                return score <= 0;
            }

            if (Try(best) || Try(Lane(0)) || Try(Lane(-1)) || Try(Lane(1))) return best;
            // Small offsets and more depth can fit between two existing cards.
            foreach (float depth in new[] {2.35f, 2.7f, 3f})
            {
                for (int step = 0; step <= 20; ++step)
                {
                    float x = ((step + 1) / 2) * (step % 2 == 0 ? .145f : -.145f);
                    var point = new Vector3(x, 0, depth);
                    var candidate = new Pose(point, Quaternion.LookRotation(point));
                    var rect = Project(candidate, half);
                    if (rect.xMin > -.78f && rect.xMax < .78f && Try(candidate)) return best;
                }
            }
            return best;
        }
    }
}
