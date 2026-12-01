using System;

namespace LastFleet.Bombers
{
    public enum LauncherPhase
    {
        /// <summary>Waiting for the next shot; with the reload done it waits for a target in range.</summary>
        Reloading,

        /// <summary>A torpedo charges, visibly, and leaves when the charge is full.</summary>
        Charging
    }

    /// <summary>
    /// Rate of fire of a bomber's torpedo launcher, without Unity lifecycle so the rules stay testable.
    /// From one launch to the next lies a random interval between the minimum and the maximum, the
    /// visible charge included, so several bombers do not fire in step. A charge only starts with a
    /// target in range and breaks off when the target is lost; the next target then gets a full charge.
    /// The first torpedo charges as soon as there is a target.
    /// </summary>
    public sealed class TorpedoLauncherCycle
    {
        readonly float _minimumIntervalSeconds;
        readonly float _maximumIntervalSeconds;
        readonly float _chargeSeconds;

        public TorpedoLauncherCycle(float minimumIntervalSeconds, float maximumIntervalSeconds, float chargeSeconds)
        {
            if (chargeSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(chargeSeconds), "The charge time must not be negative.");
            }
            if (minimumIntervalSeconds < chargeSeconds || maximumIntervalSeconds < minimumIntervalSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumIntervalSeconds),
                    "The interval must hold the charge, and the maximum must not be below the minimum.");
            }
            _minimumIntervalSeconds = minimumIntervalSeconds;
            _maximumIntervalSeconds = maximumIntervalSeconds;
            _chargeSeconds = chargeSeconds;
        }

        public LauncherPhase Phase { get; private set; }
        public float ReloadRemainingSeconds { get; private set; }
        public float ChargeRemainingSeconds { get; private set; }

        /// <summary>How full the charge is, from 0 to 1; 0 while reloading.</summary>
        public float ChargeFraction => Phase == LauncherPhase.Charging && _chargeSeconds > 0f ? 1f - ChargeRemainingSeconds / _chargeSeconds : 0f;

        /// <summary>Time from one launch to the next for a roll from 0 to 1.</summary>
        public float IntervalSeconds(float roll)
        {
            float clamped = Math.Clamp(roll, 0f, 1f);
            return _minimumIntervalSeconds + (_maximumIntervalSeconds - _minimumIntervalSeconds) * clamped;
        }

        /// <summary>
        /// Lets time pass; returns true when a torpedo leaves. The roll from 0 to 1 picks the interval to
        /// the next launch and is only used then.
        /// </summary>
        public bool Advance(float deltaSeconds, bool hasTargetInRange, float intervalRoll)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Time cannot run backwards.");
            }

            if (Phase == LauncherPhase.Reloading)
            {
                ReloadRemainingSeconds = Math.Max(0f, ReloadRemainingSeconds - deltaSeconds);
                if (ReloadRemainingSeconds > 0f || !hasTargetInRange)
                {
                    return false;
                }
                Phase = LauncherPhase.Charging;
                ChargeRemainingSeconds = _chargeSeconds;
                if (_chargeSeconds > 0f)
                {
                    return false;
                }
            }

            if (!hasTargetInRange)
            {
                Phase = LauncherPhase.Reloading;
                ChargeRemainingSeconds = 0f;
                return false;
            }

            ChargeRemainingSeconds = Math.Max(0f, ChargeRemainingSeconds - deltaSeconds);
            if (ChargeRemainingSeconds > 0f)
            {
                return false;
            }
            Phase = LauncherPhase.Reloading;
            ReloadRemainingSeconds = IntervalSeconds(intervalRoll) - _chargeSeconds;
            return true;
        }
    }
}
