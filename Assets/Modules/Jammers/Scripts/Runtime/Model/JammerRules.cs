using System.Collections.Generic;
using UnityEngine;

namespace LastFleet.Jammers
{
    /// <summary>
    /// Where a Pronin jump jammer goes and whom its ring catches. It parks in the middle of the fleet's
    /// capital ships and follows them; any capital ship inside its ring holds the fleet's jump.
    /// </summary>
    public static class JammerRules
    {
        /// <summary>Whether a point on the zone plane lies inside the ring around the jammer.</summary>
        public static bool IsInRing(Vector2 jammerPosition, float ringRadiusUnits, Vector2 point)
        {
            return (point - jammerPosition).sqrMagnitude <= ringRadiusUnits * ringRadiusUnits;
        }

        /// <summary>The middle of the given capital ships on the zone plane; false without any.</summary>
        public static bool TryGetCenter(IReadOnlyList<Vector2> capitalShipPositions, out Vector2 center)
        {
            center = Vector2.zero;
            if (capitalShipPositions.Count == 0)
            {
                return false;
            }
            foreach (Vector2 position in capitalShipPositions)
            {
                center += position;
            }
            center /= capitalShipPositions.Count;
            return true;
        }

        /// <summary>
        /// The point moved out of every hull it lies in, so the jammer never parks inside a capital ship,
        /// where the hull would shield it from every shot. Each hull pushes it to its radius plus the margin;
        /// a few rounds settle points between several hulls.
        /// </summary>
        public static Vector2 ClearOfHulls(Vector2 point, IReadOnlyList<(Vector2 Center, float Radius)> hulls, float marginUnits)
        {
            const int Rounds = 4;
            for (int round = 0; round < Rounds; round++)
            {
                bool moved = false;
                foreach ((Vector2 center, float radius) in hulls)
                {
                    float clearance = radius + marginUnits;
                    Vector2 away = point - center;
                    float distance = away.magnitude;
                    if (distance >= clearance)
                    {
                        continue;
                    }
                    // Right on a hull's center, any side will do.
                    Vector2 direction = distance > 1e-4f ? away / distance : Vector2.right;
                    point = center + direction * clearance;
                    moved = true;
                }
                if (!moved)
                {
                    break;
                }
            }
            return point;
        }

        /// <summary>
        /// Whether the jammer must set a new course: it is not headed for the capital ships' zone, or their
        /// middle moved away from where it aimed, or it idles away from that middle.
        /// </summary>
        public static bool NeedsNewCourse(bool headedForTargetZone, float centerMovedUnits, bool jammerIsIdle, float distanceToCenterUnits,
            float reaimDistanceUnits)
        {
            if (!headedForTargetZone || centerMovedUnits > reaimDistanceUnits)
            {
                return true;
            }
            return jammerIsIdle && distanceToCenterUnits > reaimDistanceUnits;
        }
    }
}
