using System;
using System.Collections.Generic;

namespace LastFleet.Hud
{
    /// <summary>When each ship last took damage, so the roster can say "under attack" for a short while after a hit.</summary>
    public sealed class RecentDamageLog<TShip>
    {
        readonly Dictionary<TShip, float> _lastHitSeconds = new Dictionary<TShip, float>();
        readonly float _windowSeconds;

        public RecentDamageLog(float windowSeconds)
        {
            if (windowSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(windowSeconds), "The window must be positive.");
            }
            _windowSeconds = windowSeconds;
        }

        public void RecordHit(TShip ship, float nowSeconds)
        {
            _lastHitSeconds[ship] = nowSeconds;
        }

        public bool WasHitRecently(TShip ship, float nowSeconds)
        {
            return _lastHitSeconds.TryGetValue(ship, out float hitSeconds) && nowSeconds - hitSeconds <= _windowSeconds;
        }

        public void Forget(TShip ship)
        {
            _lastHitSeconds.Remove(ship);
        }
    }
}
