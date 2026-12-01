using System;
using System.Collections.Generic;
using LastFleet.Shared.Text;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Combat
{
    /// <summary>
    /// Scene-wide combat services between all sides: finds enemies for weapons and hunters, resolves
    /// hits through shields into hull damage and carries out attack orders. It is the only place that
    /// knows every side's registry; who is an enemy of whom comes from <see cref="FactionRelations"/>.
    /// </summary>
    public sealed class CombatService : MonoBehaviour
    {
        [SerializeField] ShipRegistry _fleet;
        [Tooltip("Every other side, e.g. the Pronin and stranded ships; one registry per side.")]
        [SerializeField] ShipRegistry[] _otherSides = new ShipRegistry[0];
        [Tooltip("Optional. Rocks, stations and capital ships give cover against weapon fire.")]
        [SerializeField] ObstacleField _obstacles;

        readonly List<FighterCombat> _escorts = new List<FighterCombat>();
        readonly List<ShipAgent> _candidates = new List<ShipAgent>();
        readonly List<ShipRegistry> _sides = new List<ShipRegistry>();
        readonly List<IInterceptable> _interceptables = new List<IInterceptable>();

        /// <summary>Short feedback for the player, e.g. when an enemy is shot down.</summary>
        public event Action<GameText> Notice;

        /// <summary>A small win for a success popup: the fleet cleared a zone of enemies.</summary>
        public event Action<GameText> Success;

        void Awake()
        {
            _sides.Clear();
            if (_fleet != null)
            {
                _sides.Add(_fleet);
            }
            foreach (ShipRegistry side in _otherSides)
            {
                if (side == null || _sides.Exists(known => known.Allegiance == side.Allegiance))
                {
                    Debug.LogError("CombatService needs one registry per side, without gaps.", this);
                    enabled = false;
                    return;
                }
                _sides.Add(side);
            }
            if (_fleet == null || _sides.Count < 2)
            {
                Debug.LogError("CombatService needs the fleet's registry and at least one other side.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            foreach (ShipRegistry side in _sides)
            {
                Subscribe(side);
                if (FactionRelations.AreHostile(_fleet.Allegiance, side.Allegiance))
                {
                    side.ShipLost += OnEnemyLost;
                }
            }
        }

        void OnDisable()
        {
            foreach (ShipRegistry side in _sides)
            {
                Unsubscribe(side);
                side.ShipLost -= OnEnemyLost;
            }
        }

        /// <summary>Distance on the zone plane between two ships; docked ships sit at their carrier's bay.</summary>
        public static float PlanarDistance(ShipAgent a, ShipAgent b)
        {
            Vector3 offset = a.WorldPosition - b.WorldPosition;
            return new Vector2(offset.x, offset.z).magnitude;
        }

        /// <summary>Whether a ship is an enemy of another and flies in the same zone.</summary>
        public static bool IsHostileInZone(ShipAgent ship, ShipAgent other)
        {
            // Unity's overloaded equality treats a destroyed ship as null.
            return other != null && !other.IsDocked && FactionRelations.AreHostile(ship.Allegiance, other.Allegiance) && other.Zone == ship.Zone;
        }

        /// <summary>Whether the side's ships are enemies of the ship; searches loop over every side and skip the others.</summary>
        static bool IsHostileSide(ShipAgent ship, ShipRegistry side)
        {
            return FactionRelations.AreHostile(ship.Allegiance, side.Allegiance);
        }

        /// <summary>
        /// Whether nothing blocks the line from the shooter to the target (GDD: cover in asteroid
        /// fields). Rocks, stations and capital ships other than the two block it.
        /// </summary>
        public bool HasLineOfFire(ShipAgent shooter, ShipAgent target)
        {
            return _obstacles == null || !_obstacles.IsLineBlocked(shooter, target);
        }

        /// <summary>Whether an obstacle of the zone lies on the line between two points, apart from the two given sources.</summary>
        public bool IsLineBlocked(ZoneView zone, Vector3 fromWorld, Vector3 toWorld, object ignoredSource, object otherIgnoredSource)
        {
            if (_obstacles == null || zone == null)
            {
                return false;
            }
            return ObstacleAvoidance.IsLineBlocked(ObstacleField.PlanePosition(zone, fromWorld), ObstacleField.PlanePosition(zone, toWorld),
                _obstacles.In(zone), ignoredSource, otherIgnoredSource);
        }

        /// <summary>Something point defense can shoot down starts to fly, e.g. a torpedo.</summary>
        public void RegisterInterceptable(IInterceptable interceptable)
        {
            if (interceptable != null && !_interceptables.Contains(interceptable))
            {
                _interceptables.Add(interceptable);
            }
        }

        public void UnregisterInterceptable(IInterceptable interceptable)
        {
            _interceptables.Remove(interceptable);
        }

        /// <summary>
        /// What the ship's point defense shoots at: the nearest hostile interceptable in its zone within the
        /// distance, or null. Point defense needs no free line of fire; it fires along the hull.
        /// </summary>
        public IInterceptable FindNearestInterceptable(ShipAgent ship, float maximumDistanceUnits)
        {
            IInterceptable nearest = null;
            float bestDistanceSquared = maximumDistanceUnits * maximumDistanceUnits;
            ZoneView zone = ship.Zone;
            foreach (IInterceptable candidate in _interceptables)
            {
                if (candidate.IsGone || candidate.Zone != zone || !FactionRelations.AreHostile(ship.Allegiance, candidate.Allegiance))
                {
                    continue;
                }
                Vector3 offset = candidate.WorldPosition - ship.WorldPosition;
                float distanceSquared = offset.x * offset.x + offset.z * offset.z;
                if (distanceSquared <= bestDistanceSquared)
                {
                    bestDistanceSquared = distanceSquared;
                    nearest = candidate;
                }
            }
            return nearest;
        }

        /// <summary>
        /// The fleet's capital ship nearest to the hunter by travel across the system, e.g. for a bomber, or
        /// null. Stranded hulks are never picked: bombers go for the fleet.
        /// </summary>
        public ShipAgent FindNearestFleetCapitalShip(ShipAgent hunter)
        {
            if (!FactionRelations.AreHostile(hunter.Allegiance, _fleet.Allegiance))
            {
                return null;
            }

            ShipAgent best = null;
            float bestCost = float.PositiveInfinity;
            foreach (ShipAgent candidate in _fleet.Ships)
            {
                if (!candidate.IsCapital || candidate.IsDocked || candidate.Zone == null)
                {
                    continue;
                }
                ZoneView zone = candidate.Zone;
                Vector3 local = zone.transform.InverseTransformPoint(candidate.WorldPosition);
                float travel = ShipAvailability.TravelCost(hunter, zone.Record.PointOfInterestIndex, zone.Record.PointOfInterest.PositionAU, local);
                if (travel < bestCost)
                {
                    bestCost = travel;
                    best = candidate;
                }
            }
            return best;
        }

        /// <summary>The nearest enemy flying in the ship's zone within the distance, in cover or not, or null.</summary>
        public ShipAgent FindNearestHostile(ShipAgent ship, float maximumDistanceUnits)
        {
            return FindNearestHostileNear(ship, ship.WorldPosition, maximumDistanceUnits);
        }

        /// <summary>The enemy of a ship that is nearest to a point in the ship's zone within the distance, or null.</summary>
        public ShipAgent FindNearestHostileNear(ShipAgent ship, Vector3 worldPoint, float maximumDistanceUnits)
        {
            ShipAgent nearest = null;
            float bestDistanceSquared = maximumDistanceUnits * maximumDistanceUnits;
            foreach (ShipRegistry side in _sides)
            {
                if (!IsHostileSide(ship, side))
                {
                    continue;
                }
                foreach (ShipAgent candidate in side.Ships)
                {
                    if (!IsHostileInZone(ship, candidate))
                    {
                        continue;
                    }
                    Vector3 offset = candidate.WorldPosition - worldPoint;
                    float distanceSquared = offset.x * offset.x + offset.z * offset.z;
                    if (distanceSquared <= bestDistanceSquared)
                    {
                        bestDistanceSquared = distanceSquared;
                        nearest = candidate;
                    }
                }
            }
            return nearest;
        }

        /// <summary>
        /// The nearest enemy the ship's weapons can fire at: within the distance, inside the cone around
        /// the forward direction and not in cover; or null.
        /// </summary>
        public ShipAgent FindTargetInSight(ShipAgent ship, float maximumDistanceUnits, Vector2 forward, float arcDegrees)
        {
            ShipAgent nearest = null;
            float bestDistance = maximumDistanceUnits;
            foreach (ShipRegistry side in _sides)
            {
                if (!IsHostileSide(ship, side))
                {
                    continue;
                }
                foreach (ShipAgent candidate in side.Ships)
                {
                    if (!IsHostileInZone(ship, candidate))
                    {
                        continue;
                    }
                    Vector3 offset = candidate.WorldPosition - ship.WorldPosition;
                    float distance = PlanarDistance(ship, candidate);
                    if (distance > bestDistance || !WeaponSettings.IsInArc(forward, new Vector2(offset.x, offset.z), arcDegrees) ||
                        !HasLineOfFire(ship, candidate))
                    {
                        continue;
                    }
                    bestDistance = distance;
                    nearest = candidate;
                }
            }
            return nearest;
        }

        /// <summary>The enemy an autonomous hunter goes for anywhere in the system (see <see cref="HuntingRules"/>), or null.</summary>
        public ShipAgent FindHuntTarget(ShipAgent hunter)
        {
            ShipAgent best = null;
            float bestCost = float.PositiveInfinity;
            foreach (ShipRegistry side in _sides)
            {
                if (!IsHostileSide(hunter, side))
                {
                    continue;
                }
                // Escorts are ships of the prey's own side.
                IReadOnlyList<ShipAgent> prey = side.Ships;
                foreach (ShipAgent candidate in prey)
                {
                    if (candidate.IsDocked || candidate.Zone == null)
                    {
                        continue;
                    }

                    ZoneView zone = candidate.Zone;
                    Vector3 local = zone.transform.InverseTransformPoint(candidate.WorldPosition);
                    float travel = ShipAvailability.TravelCost(hunter, zone.Record.PointOfInterestIndex, zone.Record.PointOfInterest.PositionAU, local);
                    float cost = HuntingRules.Cost(candidate.IsCapital, CountEscorts(candidate, prey), travel);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = candidate;
                    }
                }
            }
            return best;
        }

        /// <summary>A random enemy of the hunter flying anywhere in the system, small or capital, or null.</summary>
        public ShipAgent FindRandomHuntTarget(ShipAgent hunter)
        {
            _candidates.Clear();
            foreach (ShipRegistry side in _sides)
            {
                if (!IsHostileSide(hunter, side))
                {
                    continue;
                }
                foreach (ShipAgent candidate in side.Ships)
                {
                    if (!candidate.IsDocked && candidate.Zone != null)
                    {
                        _candidates.Add(candidate);
                    }
                }
            }
            return _candidates.Count > 0 ? _candidates[UnityEngine.Random.Range(0, _candidates.Count)] : null;
        }

        /// <summary>A weapon hit: the shield takes what it can, the rest goes to the hull.</summary>
        public void DealHit(ShipAgent attacker, ShipAgent target, float damage)
        {
            DealHit(target, damage, CombatTexts.WeaponFireCause.Format(("attacker", attacker.DisplayName)));
        }

        /// <summary>A hit without a shooting ship, e.g. a mine: shield first, then hull, with its own cause of loss.</summary>
        public void DealHit(ShipAgent target, float damage, GameText cause)
        {
            if (target == null || !target.TryGetComponent(out ShipDurability durability))
            {
                return;
            }

            float throughShield = target.TryGetComponent(out ShipShield shield) ? shield.Absorb(damage) : damage;
            if (throughShield > 0f)
            {
                durability.ApplyDamage(throughShield, cause);
            }
        }

        /// <summary>The ship of a side hostile to the fleet nearest to a screen point within the radius in the zone, or false.</summary>
        public bool TryPickHostile(ZoneView zone, Camera camera, Vector2 pointer, float radiusPixels, out ShipAgent hostile)
        {
            hostile = null;
            float bestDistanceSquared = radiusPixels * radiusPixels;
            foreach (ShipRegistry side in _sides)
            {
                if (!FactionRelations.AreHostile(_fleet.Allegiance, side.Allegiance))
                {
                    continue;
                }
                foreach (ShipAgent ship in side.Ships)
                {
                    if (ship.IsDocked || ship.Zone != zone)
                    {
                        continue;
                    }
                    Vector3 screen = camera.WorldToScreenPoint(ship.transform.position);
                    float distanceSquared = (new Vector2(screen.x, screen.y) - pointer).sqrMagnitude;
                    if (screen.z > 0f && distanceSquared < bestDistanceSquared)
                    {
                        bestDistanceSquared = distanceSquared;
                        hostile = ship;
                    }
                }
            }
            return hostile != null;
        }

        /// <summary>
        /// Small armed ships chase the target; capital ships, which keep their position, focus their
        /// weapons on it. Returns how many ships took the order.
        /// </summary>
        public int OrderAttack(IReadOnlyList<ShipAgent> ships, ShipAgent target)
        {
            int attacking = 0;
            foreach (ShipAgent ship in ships)
            {
                if (ship.TryGetComponent(out FighterCombat fighter))
                {
                    if (fighter.Attack(target))
                    {
                        attacking++;
                    }
                }
                else if (ship.TryGetComponent(out ShipWeapons weapons))
                {
                    weapons.SetFocusTarget(target);
                    attacking++;
                }
            }

            Notice?.Invoke(attacking == 0
                ? CombatTexts.NoAttackers
                : CombatTexts.AttackOrdered.Format(("count", attacking), ("target", target.DisplayName)));
            return attacking;
        }

        /// <summary>Whether any of the ships can take an escort order, so a click on a friendly ship means escort.</summary>
        public static bool CanEscort(IReadOnlyList<ShipAgent> ships, ShipAgent protectedShip)
        {
            foreach (ShipAgent ship in ships)
            {
                if (ship != protectedShip && ship.TryGetComponent(out FighterCombat _))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The fighters among the ships escort a friendly ship, or its whole squad if it flies in one,
        /// spread evenly around it. Members of that squad do not escort themselves. Returns how many
        /// ships took the order.
        /// </summary>
        public int OrderEscort(IReadOnlyList<ShipAgent> ships, ShipAgent protectedShip)
        {
            RegistryOf(protectedShip).Squads.TryGetSquad(protectedShip, out Squad squad);
            _escorts.Clear();
            foreach (ShipAgent ship in ships)
            {
                bool protectsItself = ship == protectedShip || (squad != null && RegistryOf(ship).Squads.TryGetSquad(ship, out Squad own) && own == squad);
                if (!protectsItself && ship.TryGetComponent(out FighterCombat fighter))
                {
                    _escorts.Add(fighter);
                }
            }

            int escorting = 0;
            for (int i = 0; i < _escorts.Count; i++)
            {
                if (_escorts[i].StartEscort(protectedShip, squad, 360f * i / _escorts.Count))
                {
                    escorting++;
                }
            }
            GameText protectedName = squad != null ? squad.DisplayName : protectedShip.DisplayName;
            Notice?.Invoke(escorting == 0
                ? CombatTexts.NoEscorts
                : CombatTexts.EscortOrdered.Format(("count", escorting), ("target", protectedName)));
            return escorting;
        }

        ShipRegistry RegistryOf(ShipAgent ship)
        {
            foreach (ShipRegistry side in _sides)
            {
                if (side.Allegiance == ship.Allegiance)
                {
                    return side;
                }
            }
            throw new InvalidOperationException($"No registry for the side {ship.Allegiance} of {ship.name}.");
        }

        static int CountEscorts(ShipAgent ship, IReadOnlyList<ShipAgent> side)
        {
            int escorts = 0;
            foreach (ShipAgent other in side)
            {
                if (other != ship && !other.IsDocked && other.Zone == ship.Zone &&
                    PlanarDistance(ship, other) <= HuntingRules.EscortRadiusUnits)
                {
                    escorts++;
                }
            }
            return escorts;
        }

        void Subscribe(ShipRegistry registry)
        {
            registry.ShipSpawned += OnShipSpawned;
            foreach (ShipAgent ship in registry.Ships)
            {
                OnShipSpawned(ship);
            }
        }

        void Unsubscribe(ShipRegistry registry)
        {
            registry.ShipSpawned -= OnShipSpawned;
        }

        // Also runs for ships that change sides, so they work for the new side's service too.
        void OnShipSpawned(ShipAgent ship)
        {
            if (ship.TryGetComponent(out ShipWeapons weapons))
            {
                weapons.Initialize(this);
                weapons.SetFocusTarget(null);
            }
            if (ship.TryGetComponent(out FighterCombat fighter))
            {
                fighter.Initialize(this);
            }
            if (ship.TryGetComponent(out AutonomousHunting hunting))
            {
                hunting.Initialize(this);
            }
            foreach (ICombatParticipant participant in ship.GetComponents<ICombatParticipant>())
            {
                participant.Initialize(this);
            }
        }

        void OnEnemyLost(ShipAgent ship, GameText cause)
        {
            Notice?.Invoke(ShipTexts.ShipDestroyed.Format(("ship", ship.DisplayName), ("cause", cause)));
            ZoneView zone = ship.Zone;
            if (zone != null && HasFleetShipIn(zone) && !HasEnemyLeftIn(zone, ship))
            {
                Success?.Invoke(CombatTexts.ZoneSecured.Format(("zone", zone.Record.PointOfInterest.Name)));
            }
        }

        bool HasFleetShipIn(ZoneView zone)
        {
            foreach (ShipAgent ship in _fleet.Ships)
            {
                if (ship.Zone == zone)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Enemies still fighting in the zone besides the lost one. Ships destroyed this frame are still registered
        /// until the end of the frame, and docked ships share their carrier's fate, so neither counts.
        /// </summary>
        bool HasEnemyLeftIn(ZoneView zone, ShipAgent lost)
        {
            foreach (ShipRegistry side in _sides)
            {
                if (!FactionRelations.AreHostile(_fleet.Allegiance, side.Allegiance))
                {
                    continue;
                }
                foreach (ShipAgent other in side.Ships)
                {
                    if (other == lost || other.IsDocked || other.Zone != zone)
                    {
                        continue;
                    }
                    if (other.TryGetComponent(out ShipDurability durability) && durability.Hull.IsDestroyed)
                    {
                        continue;
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
