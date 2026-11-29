using UnityEngine;

namespace LastFleet.Ships
{
    /// <summary>
    /// Decides how hard one maneuvering nozzle fires. A nozzle pushes the ship against its exhaust:
    /// it fires when that push helps the thrusters' current push or, by its lever arm, the current turn.
    /// All vectors are in the ship's own space; only the zone plane (x and z) counts.
    /// </summary>
    public static class ThrusterFiring
    {
        /// <summary>Weaker firing is dropped, so nozzles barely along the push do not smoke all the time.</summary>
        public const float MinimumIntensity = 0.1f;

        /// <param name="nozzlePosition">Where the nozzle sits relative to the ship's pivot.</param>
        /// <param name="exhaustDirection">Where the nozzle blows its steam.</param>
        /// <param name="thrusterThrottle">The thrusters' push, length 0 to 1.</param>
        /// <param name="turnThrottle">The turn, -1 to 1, positive clockwise seen from above.</param>
        /// <returns>0 when the nozzle stays off, up to 1 at full burn.</returns>
        public static float Intensity(Vector3 nozzlePosition, Vector3 exhaustDirection, Vector3 thrusterThrottle, float turnThrottle)
        {
            Vector3 push = Flatten(-exhaustDirection);
            if (push.sqrMagnitude < 1e-8f)
            {
                return 0f;
            }
            push.Normalize();

            float translation = Mathf.Max(0f, Vector3.Dot(push, Flatten(thrusterThrottle)));

            // The push turns the ship by its lever arm; normalized so a nozzle at the tip and one near
            // the middle both fire when they point the right way.
            float rotation = 0f;
            Vector3 leverArm = Flatten(nozzlePosition);
            float leverLength = leverArm.magnitude;
            if (leverLength > 1e-4f)
            {
                float turnShare = Vector3.Cross(leverArm, push).y / leverLength;
                rotation = Mathf.Max(0f, turnShare * turnThrottle);
            }

            float intensity = Mathf.Clamp01(translation + rotation);
            return intensity < MinimumIntensity ? 0f : intensity;
        }

        static Vector3 Flatten(Vector3 vector)
        {
            return new Vector3(vector.x, 0f, vector.z);
        }
    }
}
