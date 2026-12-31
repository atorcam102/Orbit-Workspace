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

        internal static Pose Choose(int side, Pose view, SpatialPanel[] panels, bool[] occupied, out bool compact)
        {
            var bounds = new List<Rect>(2);
            for (int i = 0; i < occupied.Length; ++i)
            {
                if (!occupied[i] || i == side + 1) continue;
                var projected = Project(RoomSpace.ToTracking(panels[i].LayoutPose, view), panels[i].HalfSize);
                if (projected.width > 0) bounds.Add(projected);
            }

            var panel = panels[side + 1];
            var best = Lane(side);
            bool bestSmall = false;
            float cost = float.PositiveInfinity;
            bool Try(Pose at, bool small)
            {
                var half = panel.HalfSize * (small ? SpatialPanel.CompactScale : 1f);
                // Score the actual fitted surface, including desktop edge clamping.
                var fitted = panel.FitLayout(at.GetTransformedBy(view), half);
                var target = Project(RoomSpace.ToTracking(fitted, view), half);
                if (target.width <= 0 || target.height <= 0 || target.xMin < -.78f || target.xMax > .78f)
                    return false;
                float area = 0;
                foreach (var other in bounds)
                {
                    const float gap = .03f;
                    float w = Mathf.Min(other.xMax, target.xMax) - Mathf.Max(other.xMin, target.xMin) + gap;
                    float h = Mathf.Min(other.yMax, target.yMax) - Mathf.Max(other.yMin, target.yMin) + gap;
                    if (w > 0 && h > 0) area += w * h;
                }
                float score = area / (target.width * target.height);
                if (score < cost) { cost = score; best = at; bestSmall = small; }
                return score <= 0;
            }

            bool FindSpace(bool small)
            {
                if (Try(Lane(side), small) || Try(Lane(0), small) || Try(Lane(-1), small) || Try(Lane(1), small))
                    return true;

                // Scan the full range that can survive a reload. Prefer eye height
                // and normal reading distance before considering a higher or lower row.
                for (int row = 0; row < 3; ++row)
                for (int depth = 0; depth <= 6; ++depth)
                for (int step = 0; step <= 60; ++step)
                {
                    float x = ((step + 1) / 2) * (step % 2 == 0 ? .055f : -.055f);
                    var point = new Vector3(x, 0, 2f + depth * .2f);
                    var rotation = Quaternion.LookRotation(point);
                    point.y = row == 0 ? 0 : row == 1 ? -.59f : .59f;
                    if (Try(new Pose(point, rotation), small)) return true;
                }
                return false;
            }

            // Only the new card can shrink. Keep its ordinary Resize control available.
            if (!FindSpace(false)) FindSpace(true);
            compact = bestSmall;
            return best;
        }
    }
}
