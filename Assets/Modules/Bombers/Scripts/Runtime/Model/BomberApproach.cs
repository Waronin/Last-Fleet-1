using UnityEngine;

namespace LastFleet.Bombers
{
    /// <summary>
    /// Where a bomber holds to fire at a capital ship: a straight line in, stopping short of the target on
    /// the side it comes from, so the player sees which ship it is going for.
    /// </summary>
    public static class BomberApproach
    {
        /// <summary>
        /// The hold point: the standoff distance from the target towards the bomber (or where it comes
        /// from when it jumps in), kept inside the zone. Without a direction it holds on the zone's
        /// center side of the target.
        /// </summary>
        public static Vector2 HoldPoint(Vector2 targetPosition, Vector2 fromTargetTowardsBomber, float standoffUnits, float maximumRadiusUnits)
        {
            Vector2 direction = fromTargetTowardsBomber;
            if (direction.sqrMagnitude < 1e-8f)
            {
                direction = targetPosition.sqrMagnitude > 1e-8f ? -targetPosition : Vector2.up;
            }
            Vector2 point = targetPosition + direction.normalized * standoffUnits;
            return Vector2.ClampMagnitude(point, maximumRadiusUnits);
        }

        /// <summary>
        /// Whether the bomber must set a new course: its target is in another zone than the one it aimed
        /// at, moved too far from where it was, or the bomber idles out of launch range or with cover
        /// between it and the target.
        /// </summary>
        public static bool NeedsNewCourse(bool aimedAtTargetZone, float targetMovedUnits, float reaimDistanceUnits, bool bomberIsIdle,
            float distanceToTargetUnits, float launchRangeUnits, bool lineOfFireBlocked)
        {
            if (!aimedAtTargetZone || targetMovedUnits > reaimDistanceUnits)
            {
                return true;
            }
            return bomberIsIdle && (distanceToTargetUnits > launchRangeUnits || lineOfFireBlocked);
        }

        /// <summary>A direction on the zone plane turned by the angle, counterclockwise for positive degrees.</summary>
        public static Vector2 Rotate(Vector2 direction, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }
    }
}
