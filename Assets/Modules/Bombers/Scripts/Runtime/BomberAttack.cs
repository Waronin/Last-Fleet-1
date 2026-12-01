using LastFleet.Combat;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Bombers
{
    /// <summary>
    /// A Pronin bomber's whole behavior. It goes for the fleet's nearest capital ship, flies straight at
    /// it across zones if needed and holds at a standoff short of it, where it fires plasma torpedoes
    /// (<see cref="PlasmaTorpedo"/>) at a slow rate (<see cref="TorpedoLauncherCycle"/>). Each torpedo
    /// charges visibly first. It ignores small ships and has no guns, so it cannot defend itself; it
    /// keeps its target until that ship is gone or lands. An EMP stun pauses the charge. It only acts on
    /// the Pronin side.
    /// </summary>
    [RequireComponent(typeof(ShipAgent))]
    public sealed class BomberAttack : MonoBehaviour, ICombatParticipant
    {
        const float CheckIntervalSeconds = 1f;
        // Hold points stay inside the zone, like the carrier's strike point.
        const float MaximumRadiusFraction = 0.9f;
        // How far it moves around its target per step when cover blocks the line of fire.
        const float FlankStepDegrees = 40f;

        [SerializeField] PlasmaTorpedo _torpedoPrefab;
        [Tooltip("Where torpedoes leave the bomber; they start along its heading.")]
        [SerializeField] Transform _launchPoint;
        [Tooltip("Optional. Shown and growing while a torpedo charges, so the player sees the shot coming.")]
        [SerializeField] Transform _chargeGlow;
        [Tooltip("The bomber holds this far from its target.")]
        [SerializeField, Min(1f)] float _standoffUnits = 150f;
        [Tooltip("Torpedoes are only fired at a target within this distance and in the open.")]
        [SerializeField, Min(1f)] float _launchRangeUnits = 200f;
        [Tooltip("A target that moved this far from where the bomber aimed gets a new course.")]
        [SerializeField, Min(1f)] float _reaimDistanceUnits = 30f;
        [Tooltip("Time from one launch to the next, picked at random between these two, the charge included.")]
        [SerializeField, Min(0.1f)] float _minimumIntervalSeconds = 7f;
        [SerializeField, Min(0.1f)] float _maximumIntervalSeconds = 12f;
        [SerializeField, Min(0f)] float _chargeSeconds = 2f;

        ShipAgent _ship;
        CombatService _combat;
        TorpedoLauncherCycle _cycle;
        ZoneView _aimedZone;
        Vector2 _aimedTargetPosition;
        Vector3 _chargeGlowScale;
        float _secondsUntilCheck;

        /// <summary>The capital ship the bomber goes for; null while it has none.</summary>
        public ShipAgent Target { get; private set; }

        public bool IsCharging => _cycle != null && _cycle.Phase == LauncherPhase.Charging;

        void Awake()
        {
            _ship = GetComponent<ShipAgent>();
            if (_torpedoPrefab == null || _launchPoint == null)
            {
                Debug.LogError($"{name} needs a torpedo prefab and a launch point.", this);
                enabled = false;
                return;
            }
            _cycle = new TorpedoLauncherCycle(_minimumIntervalSeconds, _maximumIntervalSeconds, _chargeSeconds);
            if (_chargeGlow != null)
            {
                _chargeGlowScale = _chargeGlow.localScale;
                _chargeGlow.gameObject.SetActive(false);
            }
        }

        public void Initialize(CombatService combat)
        {
            _combat = combat;
        }

        void Update()
        {
            if (_combat == null || _ship.Allegiance == Allegiance.HumanFleet || _ship.IsDocked)
            {
                return;
            }
            // Stunned, the bomber drifts and its charge waits.
            if (_ship.IsStunned)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _secondsUntilCheck -= deltaTime;
            if (_secondsUntilCheck <= 0f)
            {
                _secondsUntilCheck = CheckIntervalSeconds;
                KeepTarget();
                SetCourse();
            }

            if (_cycle.Advance(deltaTime, CanLaunchAt(Target), Random.value))
            {
                Launch();
            }
            ShowCharge();
        }

        void KeepTarget()
        {
            if (IsValidTarget(Target))
            {
                return;
            }
            Target = _combat.FindNearestFleetCapitalShip(_ship);
            _aimedZone = null;
        }

        /// <summary>Straight at the target: a hold point short of it, across zones if needed.</summary>
        void SetCourse()
        {
            if (Target == null)
            {
                return;
            }

            ZoneView zone = Target.Zone;
            int zoneIndex = zone.Record.PointOfInterestIndex;
            Vector2 targetPosition = Planar(zone, Target.WorldPosition);
            bool sameZone = _ship.Zone == zone;
            float distance = sameZone ? Vector2.Distance(targetPosition, Planar(zone, _ship.WorldPosition)) : float.PositiveInfinity;
            float targetMoved = _aimedZone == zone ? Vector2.Distance(targetPosition, _aimedTargetPosition) : 0f;
            bool isIdle = _ship.Activity == ShipActivity.Idle;
            bool isBlocked = sameZone && !_combat.HasLineOfFire(_ship, Target);
            if (!BomberApproach.NeedsNewCourse(_aimedZone == zone, targetMoved, _reaimDistanceUnits, isIdle, distance, _launchRangeUnits, isBlocked))
            {
                return;
            }

            // Jumping in, it comes from the direction of its own zone. With cover in the way it circles the
            // target, always to the same side, until it has a free line of fire.
            Vector2 fromTarget = sameZone ? Planar(zone, _ship.WorldPosition) - targetPosition : -_ship.JumpDirection(zoneIndex);
            if (isBlocked && isIdle)
            {
                float side = _ship.SerialNumber % 2 == 0 ? 1f : -1f;
                fromTarget = BomberApproach.Rotate(fromTarget, side * FlankStepDegrees);
            }
            Vector2 hold = BomberApproach.HoldPoint(targetPosition, fromTarget, _standoffUnits, zone.Zone.RadiusUnits * MaximumRadiusFraction);
            _ship.Order(ShipOrder.MoveTo(zoneIndex, new Vector3(hold.x, 0f, hold.y)), false);
            _aimedZone = zone;
            _aimedTargetPosition = targetPosition;
        }

        bool CanLaunchAt(ShipAgent target)
        {
            return IsValidTarget(target) && target.Zone == _ship.Zone && CombatService.PlanarDistance(_ship, target) <= _launchRangeUnits &&
                   _combat.HasLineOfFire(_ship, target);
        }

        bool IsValidTarget(ShipAgent target)
        {
            // Unity's overloaded equality treats a destroyed ship as null.
            return target != null && !target.IsDocked && target.Zone != null && FactionRelations.AreHostile(_ship.Allegiance, target.Allegiance);
        }

        void Launch()
        {
            ZoneView zone = _ship.Zone;
            PlasmaTorpedo torpedo = Instantiate(_torpedoPrefab, _launchPoint.position, _launchPoint.rotation, zone.transform);
            torpedo.name = $"{_torpedoPrefab.name} ({name})";
            torpedo.Launch(_combat, _ship, Target);
        }

        void ShowCharge()
        {
            if (_chargeGlow == null)
            {
                return;
            }
            bool charging = IsCharging;
            if (_chargeGlow.gameObject.activeSelf != charging)
            {
                _chargeGlow.gameObject.SetActive(charging);
            }
            if (charging)
            {
                _chargeGlow.localScale = _chargeGlowScale * Mathf.Lerp(0.3f, 1.4f, _cycle.ChargeFraction);
            }
        }

        static Vector2 Planar(ZoneView zone, Vector3 worldPosition)
        {
            return ObstacleField.PlanePosition(zone, worldPosition);
        }
    }
}
