using UnityEngine;

namespace LastFleet.Bombers
{
    /// <summary>
    /// Steering of a guided torpedo on the zone plane: it turns towards its target by at most its turn
    /// rate, so a torpedo launched off-target curves in, and a target that moves away is followed.
    /// </summary>
    public static class TorpedoGuidance
    {
        /// <summary>The heading (a unit vector) turned towards the target direction by at most this many degrees.</summary>
        public static Vector2 Steer(Vector2 heading, Vector2 toTarget, float maximumTurnDegrees)
        {
            if (toTarget.sqrMagnitude < 1e-8f)
            {
                return heading;
            }
            if (heading.sqrMagnitude < 1e-8f)
            {
                return toTarget.normalized;
            }

            float angle = Vector2.SignedAngle(heading, toTarget);
            float turnRadians = Mathf.Clamp(angle, -maximumTurnDegrees, maximumTurnDegrees) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(turnRadians);
            float sin = Mathf.Sin(turnRadians);
            Vector2 turned = new Vector2(heading.x * cos - heading.y * sin, heading.x * sin + heading.y * cos);
            return turned.normalized;
        }
    }
}
