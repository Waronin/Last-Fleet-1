using System.Collections.Generic;
using LastFleet.FleetJump;
using LastFleet.Pursuit;
using LastFleet.Shared.Text;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Jammers
{
    /// <summary>
    /// The Pronin jump jammers in the system: steers every jammer to the middle of the fleet's capital
    /// ships (in the zone with most of them, also where they are still jumping to, like the carrier) and
    /// holds the fleet's large jump while any capital ship is inside a working jammer's ring
    /// (<see cref="IFleetJumpInterference"/>). Zone jumps inside the system stay possible, so the fleet
    /// can always get away from a jammer: destroy it, fly out of its ring or jump to another zone.
    /// </summary>
    public sealed class JammerService : MonoBehaviour, IFleetJumpInterference
    {
        const float CourseCheckIntervalSeconds = 2f;
        // A jammer that is this far off the capital ships' middle, or whose target moved this far, sets a new course.
        const float ReaimDistanceUnits = 20f;
        // It parks this far off any capital ship's hull, so a hull never shields it from fire.
        const float HullMarginUnits = 6f;

        [SerializeField] ShipRegistry _fleet;
        [SerializeField] ShipRegistry _pronin;
        [SerializeField] ZoneWorld _zoneWorld;
        [SerializeField] FleetJumpService _fleetJump;

        readonly List<JumpJammer> _jammers = new List<JumpJammer>();
        readonly Dictionary<JumpJammer, (int ZoneIndex, Vector2 Center)> _aims = new Dictionary<JumpJammer, (int ZoneIndex, Vector2 Center)>();
        readonly List<int> _capitalShipZones = new List<int>();
        readonly List<Vector2> _capitalShipPositions = new List<Vector2>();
        readonly List<(Vector2 Center, float Radius)> _hulls = new List<(Vector2 Center, float Radius)>();
        float _secondsUntilCourseCheck;

        public IReadOnlyList<JumpJammer> Jammers => _jammers;

        void Awake()
        {
            if (_fleet == null || _pronin == null || _zoneWorld == null || _fleetJump == null)
            {
                Debug.LogError("JammerService needs both ship registries, the zone world and the fleet jump service.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            _pronin.ShipSpawned += Register;
            _pronin.ShipRemoved += Unregister;
            foreach (ShipAgent ship in _pronin.Ships)
            {
                Register(ship);
            }
            _fleetJump.RegisterInterference(this);
        }

        void OnDisable()
        {
            _pronin.ShipSpawned -= Register;
            _pronin.ShipRemoved -= Unregister;
            _fleetJump.UnregisterInterference(this);
            _jammers.Clear();
            _aims.Clear();
        }

        public bool TryGetInterference(out GameText source)
        {
            source = null;
            foreach (JumpJammer jammer in _jammers)
            {
                if (jammer == null || !jammer.IsJamming)
                {
                    continue;
                }
                ZoneView zone = jammer.Ship.Zone;
                Vector2 jammerPosition = ObstacleField.PlanePosition(zone, jammer.Ship.WorldPosition);
                foreach (ShipAgent ship in _fleet.Ships)
                {
                    if (ship.IsCapital && ship.Zone == zone &&
                        JammerRules.IsInRing(jammerPosition, jammer.RingRadiusUnits, ObstacleField.PlanePosition(zone, ship.WorldPosition)))
                    {
                        source = jammer.Ship.DisplayName;
                        return true;
                    }
                }
            }
            return false;
        }

        void Update()
        {
            _secondsUntilCourseCheck -= Time.deltaTime;
            if (_secondsUntilCourseCheck > 0f)
            {
                return;
            }
            _secondsUntilCourseCheck = CourseCheckIntervalSeconds;

            _jammers.RemoveAll(jammer => jammer == null);
            foreach (JumpJammer jammer in _jammers)
            {
                SetCourse(jammer);
            }
        }

        /// <summary>To the middle of the fleet's capital ships, following them across zones.</summary>
        void SetCourse(JumpJammer jammer)
        {
            ShipAgent ship = jammer.Ship;
            if (ship.IsDocked || ship.Zone == null || ship.IsStunned || ship.Allegiance != Allegiance.Pronin)
            {
                return;
            }

            int zoneIndex = StrikeZone();
            if (zoneIndex < 0 || !_zoneWorld.TryGetView(zoneIndex, out ZoneView zone) || !TryGetCapitalShipCenter(zone, out Vector2 center))
            {
                return;
            }

            bool headedThere = _aims.TryGetValue(jammer, out (int ZoneIndex, Vector2 Center) aim) && aim.ZoneIndex == zoneIndex;
            float centerMoved = headedThere ? Vector2.Distance(center, aim.Center) : 0f;
            bool isIdle = ship.Activity == ShipActivity.Idle;
            float distance = ship.Zone == zone ? Vector2.Distance(center, ObstacleField.PlanePosition(zone, ship.WorldPosition)) : float.PositiveInfinity;
            if (!JammerRules.NeedsNewCourse(headedThere, centerMoved, isIdle, distance, ReaimDistanceUnits))
            {
                return;
            }

            Vector2 hold = JammerRules.ClearOfHulls(center, _hulls, HullMarginUnits);
            ship.Order(ShipOrder.MoveTo(zoneIndex, new Vector3(hold.x, 0f, hold.y)), false);
            _aims[jammer] = (zoneIndex, center);
        }

        int StrikeZone()
        {
            _capitalShipZones.Clear();
            foreach (ShipAgent ship in _fleet.Ships)
            {
                if (ship.IsCapital && ship.Zone != null)
                {
                    _capitalShipZones.Add(ship.TargetZoneIndex >= 0 ? ship.TargetZoneIndex : ship.Zone.Record.PointOfInterestIndex);
                }
            }
            return ProninAttackRules.StrikeZone(_capitalShipZones);
        }

        bool TryGetCapitalShipCenter(ZoneView zone, out Vector2 center)
        {
            _capitalShipPositions.Clear();
            _hulls.Clear();
            foreach (ShipAgent ship in _fleet.Ships)
            {
                if (ship.IsCapital && ship.Zone == zone)
                {
                    Vector2 position = ObstacleField.PlanePosition(zone, ship.WorldPosition);
                    _capitalShipPositions.Add(position);
                    _hulls.Add((position, ship.ObstacleRadiusUnits));
                }
            }
            return JammerRules.TryGetCenter(_capitalShipPositions, out center);
        }

        void Register(ShipAgent ship)
        {
            if (ship != null && ship.TryGetComponent(out JumpJammer jammer) && !_jammers.Contains(jammer))
            {
                _jammers.Add(jammer);
            }
        }

        void Unregister(ShipAgent ship)
        {
            if (ship != null && ship.TryGetComponent(out JumpJammer jammer))
            {
                _jammers.Remove(jammer);
                _aims.Remove(jammer);
            }
        }
    }
}
