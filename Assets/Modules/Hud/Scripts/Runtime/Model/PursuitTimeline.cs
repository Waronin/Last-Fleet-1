using System;

namespace LastFleet.Hud
{
    /// <summary>
    /// The top bar's time axis from the start of the countdown (0) to the Pronin's arrival (1): where "now"
    /// stands and until where the jump drive still cools down. Both share the axis so the player sees at a
    /// glance whether the jump will be free before the Pronin come.
    /// </summary>
    public readonly struct PursuitTimeline
    {
        PursuitTimeline(float nowFraction, float cooldownEndFraction)
        {
            NowFraction = nowFraction;
            CooldownEndFraction = cooldownEndFraction;
        }

        /// <summary>Elapsed share of the countdown, 0 to 1.</summary>
        public float NowFraction { get; }

        /// <summary>Where the cooldown ends on the axis, 0 to 1; equals <see cref="NowFraction"/> without cooldown.</summary>
        public float CooldownEndFraction { get; }

        public static PursuitTimeline Of(float elapsedSeconds, float arrivalSeconds, float cooldownRemainingSeconds)
        {
            if (arrivalSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(arrivalSeconds), "The arrival must lie after the start of the countdown.");
            }
            float now = Clamp01(elapsedSeconds / arrivalSeconds);
            float cooldownEnd = Clamp01((elapsedSeconds + Math.Max(0f, cooldownRemainingSeconds)) / arrivalSeconds);
            return new PursuitTimeline(now, cooldownEnd);
        }

        static float Clamp01(float value)
        {
            return Math.Min(1f, Math.Max(0f, value));
        }
    }
}
