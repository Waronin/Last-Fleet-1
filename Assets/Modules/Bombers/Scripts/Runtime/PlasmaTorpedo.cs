using LastFleet.Combat;
using LastFleet.Shared.Text;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Bombers
{
    /// <summary>
    /// A Pronin plasma torpedo: a slow, glowing, guided shot at one capital ship. It curves onto its target
    /// (<see cref="TorpedoGuidance"/>), hits hard and goes off on the first rock, wreck, station or other
    /// capital ship in its way. Point defense can shoot it down (<see cref="IInterceptable"/>). It fizzles
    /// when its target lands, leaves the zone or is gone, and after its lifetime. It lives in its zone.
    /// </summary>
    public sealed class PlasmaTorpedo : MonoBehaviour, IInterceptable
    {
        [SerializeField, Min(0.1f)] float _speedUnitsPerSecond = 40f;
        [SerializeField, Min(1f)] float _turnRateDegreesPerSecond = 90f;
        [Tooltip("Point-defense damage it takes before it is shot down; the cruiser's guns deal 3 per hit.")]
        [SerializeField, Min(0.1f)] float _hitPoints = 12f;
        [Tooltip("Hull damage on its target; capital ships have no shields.")]
        [SerializeField, Min(0f)] float _damage = 200f;
        [SerializeField, Min(1f)] float _lifetimeSeconds = 20f;
        [Tooltip("It goes off this close to its target's hull.")]
        [SerializeField, Min(0f)] float _detonationDistanceUnits = 0.5f;
        [Tooltip("Optional. Played where it goes off or is shot down.")]
        [SerializeField] ExplosionEffect _explosionPrefab;
        [SerializeField, Min(0.1f)] float _impactExplosionSize = 3f;
        [SerializeField, Min(0.1f)] float _fizzleExplosionSize = 1f;

        CombatService _combat;
        ShipAgent _target;
        ZoneView _zone;
        GameText _cause;
        Vector2 _heading;
        float _hitPointsLeft;
        float _ageSeconds;

        public Allegiance Allegiance { get; private set; }
        public ZoneView Zone => IsGone ? null : _zone;
        public Vector3 WorldPosition => transform.position;
        public bool IsGone { get; private set; }
        public ShipAgent Target => _target;

        /// <summary>Sends the torpedo from where it was placed in the launcher's zone; its first heading is the launcher's.</summary>
        public void Launch(CombatService combat, ShipAgent launcher, ShipAgent target)
        {
            _combat = combat;
            _target = target;
            _zone = launcher.Zone;
            Allegiance = launcher.Allegiance;
            _cause = CombatTexts.WeaponFireCause.Format(("attacker", launcher.DisplayName));
            Vector3 forward = launcher.transform.forward;
            _heading = new Vector2(forward.x, forward.z).normalized;
            _hitPointsLeft = _hitPoints;
            _ageSeconds = 0f;
            Face();
            _combat.RegisterInterceptable(this);
        }

        public void TakeInterceptHit(float damage)
        {
            if (IsGone)
            {
                return;
            }
            _hitPointsLeft -= damage;
            if (_hitPointsLeft <= 0f)
            {
                GoOff(_fizzleExplosionSize);
            }
        }

        void Update()
        {
            if (IsGone || _combat == null)
            {
                return;
            }
            float deltaTime = Time.deltaTime;
            _ageSeconds += deltaTime;
            // Unity's overloaded equality treats a destroyed target as null.
            if (_zone == null || _target == null || _target.IsDocked || _target.Zone != _zone || _ageSeconds > _lifetimeSeconds)
            {
                GoOff(_fizzleExplosionSize);
                return;
            }

            Vector3 local = transform.localPosition;
            Vector3 targetLocal = _zone.transform.InverseTransformPoint(_target.WorldPosition);
            Vector2 toTarget = new Vector2(targetLocal.x - local.x, targetLocal.z - local.z);
            _heading = TorpedoGuidance.Steer(_heading, toTarget, _turnRateDegreesPerSecond * deltaTime);
            Vector3 next = local + new Vector3(_heading.x, 0f, _heading.y) * (_speedUnitsPerSecond * deltaTime);
            Vector3 nextWorld = _zone.transform.TransformPoint(next);
            if (_combat.IsLineBlocked(_zone, transform.position, nextWorld, _target.ObstacleSource, null))
            {
                GoOff(_impactExplosionSize);
                return;
            }

            transform.localPosition = next;
            Face();
            Vector2 remaining = new Vector2(targetLocal.x - next.x, targetLocal.z - next.z);
            if (remaining.magnitude <= _target.ObstacleRadiusUnits + _detonationDistanceUnits)
            {
                ShipAgent target = _target;
                GoOff(_impactExplosionSize);
                _combat.DealHit(target, _damage, _cause);
            }
        }

        void OnDestroy()
        {
            IsGone = true;
            if (_combat != null)
            {
                _combat.UnregisterInterceptable(this);
            }
        }

        void Face()
        {
            if (_heading.sqrMagnitude > 1e-8f)
            {
                transform.localRotation = Quaternion.LookRotation(new Vector3(_heading.x, 0f, _heading.y), Vector3.up);
            }
        }

        void GoOff(float explosionSize)
        {
            IsGone = true;
            _combat.UnregisterInterceptable(this);
            if (_explosionPrefab != null && _zone != null)
            {
                ExplosionEffect effect = Instantiate(_explosionPrefab, transform.position, Quaternion.identity, _zone.transform);
                effect.Play(explosionSize);
            }
            Destroy(gameObject);
        }
    }
}
