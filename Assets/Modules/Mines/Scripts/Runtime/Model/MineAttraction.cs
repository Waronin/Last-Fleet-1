using System;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// How a mine falls onto a Pronin ship like a magnet (designer: weak pull at first, then very fast).
    /// Within its reach the pull grows with the inverse square of the distance: at the edge a mine
    /// creeps off, on the last meters it races in. A pure magnet loses any target that flies away, so a
    /// locked mine whose target leaves the reach chases it on its own thrust, up to its chase range
    /// (designer: mines may follow their targets beyond the field). Losing its target it brakes to a stop.
    /// </summary>
    [Serializable]
    public sealed class MineAttraction
    {
        [Tooltip("Distance at which a mine locks on to a Pronin ship and starts to move.")]
        [SerializeField, Min(0.1f)] float _reachUnits = 30f;
        [Tooltip("Pull at the edge of the reach; it grows with the inverse square of the distance.")]
        [SerializeField, Min(0.01f)] float _edgeAccelerationUnitsPerSecondSquared = 6f;
        [Tooltip("Closest distance used for the pull, so it stays finite right at the target.")]
        [SerializeField, Min(0.1f)] float _minimumPullDistanceUnits = 1f;
        [Tooltip("Thrust of a locked mine whose target got out of reach; faster than a fleeing Pronin fighter within seconds.")]
        [SerializeField, Min(0.01f)] float _chaseAccelerationUnitsPerSecondSquared = 45f;
        [Tooltip("A locked mine gives up when its target gets this far away.")]
        [SerializeField, Min(0.1f)] float _chaseRangeUnits = 120f;
        [SerializeField, Min(0.1f)] float _maximumSpeedUnitsPerSecond = 250f;
        [Tooltip("Braking of a mine that lost its target.")]
        [SerializeField, Min(0.1f)] float _brakingUnitsPerSecondSquared = 40f;

        public MineAttraction()
        {
        }

        public MineAttraction(float reachUnits, float edgeAccelerationUnitsPerSecondSquared, float minimumPullDistanceUnits,
            float chaseAccelerationUnitsPerSecondSquared, float chaseRangeUnits, float maximumSpeedUnitsPerSecond, float brakingUnitsPerSecondSquared)
        {
            if (reachUnits <= 0f || edgeAccelerationUnitsPerSecondSquared <= 0f || minimumPullDistanceUnits <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(reachUnits), "Reach, pull and minimum distance must be positive.");
            }
            if (chaseAccelerationUnitsPerSecondSquared <= 0f || chaseRangeUnits < reachUnits)
            {
                throw new ArgumentOutOfRangeException(nameof(chaseRangeUnits), "Chase thrust must be positive and the chase range at least the reach.");
            }
            if (maximumSpeedUnitsPerSecond <= 0f || brakingUnitsPerSecondSquared <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumSpeedUnitsPerSecond), "Top speed and braking must be positive.");
            }
            _reachUnits = reachUnits;
            _edgeAccelerationUnitsPerSecondSquared = edgeAccelerationUnitsPerSecondSquared;
            _minimumPullDistanceUnits = minimumPullDistanceUnits;
            _chaseAccelerationUnitsPerSecondSquared = chaseAccelerationUnitsPerSecondSquared;
            _chaseRangeUnits = chaseRangeUnits;
            _maximumSpeedUnitsPerSecond = maximumSpeedUnitsPerSecond;
            _brakingUnitsPerSecondSquared = brakingUnitsPerSecondSquared;
        }

        public float ReachUnits => _reachUnits;
        public float ChaseRangeUnits => _chaseRangeUnits;
        public float MaximumSpeedUnitsPerSecond => _maximumSpeedUnitsPerSecond;

        /// <summary>Whether an idle mine locks on to a ship at this distance.</summary>
        public bool IsInReach(float distanceUnits)
        {
            return distanceUnits <= _reachUnits;
        }

        /// <summary>Whether a locked mine keeps after its target at this distance.</summary>
        public bool IsInChaseRange(float distanceUnits)
        {
            return distanceUnits <= _chaseRangeUnits;
        }

        /// <summary>Pull of a locked mine towards its target at this distance; beyond the reach its own thrust.</summary>
        public float AccelerationAt(float distanceUnits)
        {
            if (!IsInReach(distanceUnits))
            {
                return _chaseAccelerationUnitsPerSecondSquared;
            }
            float ratio = _reachUnits / Mathf.Max(distanceUnits, _minimumPullDistanceUnits);
            return _edgeAccelerationUnitsPerSecondSquared * ratio * ratio;
        }

        /// <summary>Speed after being pulled for a time towards a target at this distance, capped at the top speed.</summary>
        public float Accelerate(float speedUnitsPerSecond, float distanceUnits, float deltaSeconds)
        {
            return Mathf.Min(speedUnitsPerSecond + AccelerationAt(distanceUnits) * deltaSeconds, _maximumSpeedUnitsPerSecond);
        }

        /// <summary>Speed after braking for a time without a target; never below zero.</summary>
        public float Brake(float speedUnitsPerSecond, float deltaSeconds)
        {
            return Mathf.Max(0f, speedUnitsPerSecond - _brakingUnitsPerSecondSquared * deltaSeconds);
        }
    }
}
