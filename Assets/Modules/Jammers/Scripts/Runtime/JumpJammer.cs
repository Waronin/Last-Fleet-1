using LastFleet.Ships;
using LastFleet.Shared.Blockout;
using UnityEngine;

namespace LastFleet.Jammers
{
    /// <summary>
    /// A Pronin jump jammer: an unarmed ship whose ring holds the fleet's large jump while a capital ship
    /// is inside it (<see cref="JammerService"/> steers it and checks the ring). It shows its ring as a
    /// pulsing line in space. An EMP stun switches it off for as long as it lasts; docked, it does nothing.
    /// </summary>
    [RequireComponent(typeof(ShipAgent))]
    public sealed class JumpJammer : MonoBehaviour
    {
        const int RingSegments = 96;

        [Tooltip("Capital ships of the fleet within this distance cannot jump.")]
        [SerializeField, Min(1f)] float _ringRadiusUnits = 200f;
        [SerializeField] LineRenderer _ring;
        [SerializeField, Min(0.1f)] float _pulseSeconds = 1.6f;
        [SerializeField, Min(0.01f)] float _ringWidthUnits = 1f;

        ShipAgent _ship;

        public ShipAgent Ship => _ship;
        public float RingRadiusUnits => _ringRadiusUnits;

        /// <summary>Whether its ring works right now: in space, on the Pronin side and not stunned.</summary>
        public bool IsJamming => !_ship.IsDocked && _ship.Zone != null && !_ship.IsStunned && _ship.Allegiance == Allegiance.Pronin;

        void Awake()
        {
            _ship = GetComponent<ShipAgent>();
            if (_ring == null)
            {
                Debug.LogError($"{name} needs its ring line.", this);
                enabled = false;
                return;
            }
            // The ring lies flat on the zone plane, whatever the hull does.
            _ring.useWorldSpace = false;
            BlockoutPrimitives.SetCircle(_ring, Vector3.zero, _ringRadiusUnits, RingSegments);
        }

        void Update()
        {
            bool visible = IsJamming;
            if (_ring.enabled != visible)
            {
                _ring.enabled = visible;
            }
            if (visible)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f * Mathf.PI / _pulseSeconds);
                _ring.widthMultiplier = _ringWidthUnits * Mathf.Lerp(0.5f, 1.5f, pulse);
            }
        }
    }
}
