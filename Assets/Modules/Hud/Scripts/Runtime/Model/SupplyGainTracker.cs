using System;

namespace LastFleet.Hud
{
    /// <summary>
    /// Notices when a supply in the top bar grows, for the small rising "+N" above its value: from the change of the
    /// amount (<see cref="Observe"/>) or from gains reported directly (<see cref="AddGain"/>). Gains are collected
    /// over a short window, so a steady trickle or several deliveries in a row show as one number instead of a
    /// stream. Drops (use, losses) are ignored; they only lower the base for the next gain.
    /// </summary>
    public sealed class SupplyGainTracker
    {
        readonly float _windowSeconds;
        float _lastAmount;
        bool _hasLastAmount;
        float _pendingGain;
        float _secondsSinceShown;

        public SupplyGainTracker(float windowSeconds)
        {
            if (windowSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(windowSeconds), "The window cannot be negative.");
            }
            _windowSeconds = windowSeconds;
            _secondsSinceShown = windowSeconds;
        }

        /// <summary>
        /// Takes the current amount; returns the whole gain to show now, or 0. The first amount only sets the base,
        /// so a new run or a freshly bound view shows no gain.
        /// </summary>
        public int Observe(float amount, float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Time only moves forward.");
            }
            if (!_hasLastAmount)
            {
                _lastAmount = amount;
                _hasLastAmount = true;
                return Collect(deltaSeconds);
            }
            AddGain(amount - _lastAmount);
            _lastAmount = amount;
            return Collect(deltaSeconds);
        }

        /// <summary>A gain reported directly, e.g. an amount stored; exact even while the stock is used at the same time.</summary>
        public void AddGain(float amount)
        {
            if (amount > 0f)
            {
                _pendingGain += amount;
            }
        }

        /// <summary>Lets time pass; returns the whole gain collected so far once the window allows, or 0.</summary>
        public int Collect(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Time only moves forward.");
            }
            _secondsSinceShown += deltaSeconds;
            if (_pendingGain < 1f || _secondsSinceShown < _windowSeconds)
            {
                return 0;
            }
            // Rounded to whole units, as the top bar shows them.
            int gain = (int)Math.Floor(_pendingGain + 0.5f);
            _pendingGain = Math.Max(0f, _pendingGain - gain);
            _secondsSinceShown = 0f;
            return gain;
        }

        /// <summary>Forgets the base, e.g. when a new run replaces the fleet's stores.</summary>
        public void Reset()
        {
            _hasLastAmount = false;
            _pendingGain = 0f;
            _secondsSinceShown = _windowSeconds;
        }
    }
}
