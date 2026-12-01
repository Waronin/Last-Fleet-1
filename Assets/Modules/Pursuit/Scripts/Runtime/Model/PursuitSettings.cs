using System;
using UnityEngine;

namespace LastFleet.Pursuit
{
    /// <summary>
    /// When the Pronin find the fleet after it arrived in a system and how their attack unfolds.
    /// Defaults are the GDD's suggestion for Normal: 13 minutes until the attack in the first system,
    /// 33 seconds less with every fleet jump of the run, down to 8:36 after the 8th jump. The 33 seconds
    /// are a nod to the Battlestar Galactica episode "33", which inspired the game.
    /// </summary>
    [Serializable]
    public sealed class PursuitSettings
    {
        [Tooltip("Time from the fleet's arrival in the run's first system until the Pronin carrier arrives.")]
        [SerializeField, Min(1f)] float _arrivalSeconds = 780f;
        [Tooltip("The Pronin close in: every fleet jump of the run takes this much off the countdown. 33 s, after the episode \"33\".")]
        [SerializeField, Min(0f)] float _shorteningPerJumpSeconds = 33f;
        [Tooltip("The countdown never gets shorter than this; 8:36 is reached after 8 jumps.")]
        [SerializeField, Min(1f)] float _minimumArrivalSeconds = 516f;
        [Tooltip("The countdown turns into a warning this long before the arrival.")]
        [SerializeField, Min(0f)] float _warningLeadSeconds = 30f;
        [Tooltip("After the carrier's arrival it launches its fighters, then jumps to the fleet's capital ships after this long.")]
        [SerializeField, Min(0f)] float _carrierStrikeDelaySeconds = 30f;
        [Tooltip("The carrier launches another wave of fighters this often while it lives.")]
        [SerializeField, Min(1f)] float _fighterWaveIntervalSeconds = 60f;

        public PursuitSettings()
        {
        }

        public PursuitSettings(float arrivalSeconds, float warningLeadSeconds, float carrierStrikeDelaySeconds, float fighterWaveIntervalSeconds = 60f)
        {
            _arrivalSeconds = arrivalSeconds;
            _warningLeadSeconds = warningLeadSeconds;
            _carrierStrikeDelaySeconds = carrierStrikeDelaySeconds;
            _fighterWaveIntervalSeconds = fighterWaveIntervalSeconds;
        }

        public PursuitSettings(float arrivalSeconds, float warningLeadSeconds, float carrierStrikeDelaySeconds, float fighterWaveIntervalSeconds,
            float shorteningPerJumpSeconds, float minimumArrivalSeconds)
            : this(arrivalSeconds, warningLeadSeconds, carrierStrikeDelaySeconds, fighterWaveIntervalSeconds)
        {
            _shorteningPerJumpSeconds = shorteningPerJumpSeconds;
            _minimumArrivalSeconds = minimumArrivalSeconds;
        }

        /// <summary>The countdown in the run's first system.</summary>
        public float ArrivalSeconds => _arrivalSeconds;
        public float ShorteningPerJumpSeconds => _shorteningPerJumpSeconds;
        public float MinimumArrivalSeconds => _minimumArrivalSeconds;
        public float WarningLeadSeconds => _warningLeadSeconds;
        public float CarrierStrikeDelaySeconds => _carrierStrikeDelaySeconds;
        public float FighterWaveIntervalSeconds => _fighterWaveIntervalSeconds;

        /// <summary>
        /// The countdown after this many fleet jumps of the run: shorter by the same step with every jump,
        /// but never below the minimum (and never longer than in the first system).
        /// </summary>
        public float ArrivalSecondsAfter(int jumpsThisRun)
        {
            if (jumpsThisRun < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(jumpsThisRun), "The jump count must not be negative.");
            }
            float floor = Math.Min(_minimumArrivalSeconds, _arrivalSeconds);
            return Math.Max(floor, _arrivalSeconds - _shorteningPerJumpSeconds * jumpsThisRun);
        }

        public void Validate()
        {
            if (_arrivalSeconds <= 0f || _minimumArrivalSeconds <= 0f)
            {
                throw new ArgumentException($"The arrival times must be positive (was {_arrivalSeconds} s, minimum {_minimumArrivalSeconds} s).");
            }
            if (_shorteningPerJumpSeconds < 0f)
            {
                throw new ArgumentException($"The shortening per jump must not be negative (was {_shorteningPerJumpSeconds} s).");
            }
            if (_warningLeadSeconds < 0f || _carrierStrikeDelaySeconds < 0f)
            {
                throw new ArgumentException("Warning lead and strike delay must not be negative.");
            }
            if (_fighterWaveIntervalSeconds <= 0f)
            {
                throw new ArgumentException($"The fighter wave interval must be positive (was {_fighterWaveIntervalSeconds} s).");
            }
        }
    }
}
