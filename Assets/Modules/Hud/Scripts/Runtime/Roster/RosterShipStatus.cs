using System.Collections.Generic;
using LastFleet.Mining;
using LastFleet.Ships;
using LastFleet.Shared.Text;
using UnityEngine;

namespace LastFleet.Hud
{
    /// <summary>
    /// What the roster needs to know about single ships: alerts (hull, tank, recent hits), the task, the
    /// place and whether a squad still acts as one. Watches the hulls of the fleet for hits and caches each
    /// ship's components, so the roster's refresh does not search them again.
    /// </summary>
    public sealed class RosterShipStatus
    {
        // Mining states get codes of their own so they never equal a plain activity.
        const int MiningTaskOffset = 100;

        readonly ShipRegistry _fleet;
        readonly RecentDamageLog<ShipAgent> _damage;
        readonly Dictionary<ShipAgent, ShipParts> _parts = new Dictionary<ShipAgent, ShipParts>();
        readonly Dictionary<ShipDurability, ShipAgent> _shipsByHull = new Dictionary<ShipDurability, ShipAgent>();
        readonly List<SquadMemberState> _memberStates = new List<SquadMemberState>();

        public RosterShipStatus(ShipRegistry fleet, float underAttackSeconds)
        {
            _fleet = fleet;
            _damage = new RecentDamageLog<ShipAgent>(underAttackSeconds);
        }

        public void Attach()
        {
            _fleet.ShipSpawned += Watch;
            _fleet.ShipRemoved += Unwatch;
            foreach (ShipAgent ship in _fleet.Ships)
            {
                Watch(ship);
            }
        }

        public void Detach()
        {
            _fleet.ShipSpawned -= Watch;
            _fleet.ShipRemoved -= Unwatch;
            foreach (ShipDurability durability in _shipsByHull.Keys)
            {
                durability.Damaged -= RecordHit;
            }
            _shipsByHull.Clear();
            _parts.Clear();
        }

        public RosterAlert AlertOf(ShipAgent ship)
        {
            float tank = ship.Fuel.Tank.Capacity > 0f ? ship.Fuel.Tank.Fraction : 1f;
            return RosterAlert.Of(HullFractionOf(ship), tank, _damage.WasHitRecently(ship, Time.time));
        }

        /// <summary>The most urgent alert among the ships.</summary>
        public RosterAlert AlertOf(IReadOnlyList<ShipAgent> ships)
        {
            RosterAlert alert = default;
            foreach (ShipAgent ship in ships)
            {
                if (ship != null)
                {
                    alert = RosterAlert.MoreUrgent(alert, AlertOf(ship));
                }
            }
            return alert;
        }

        public float HullFractionOf(ShipAgent ship)
        {
            ShipDurability durability = PartsOf(ship).Durability;
            return durability != null ? durability.Hull.Fraction : 1f;
        }

        /// <summary>What the ship does: a harvester's mining state while it mines, else its activity.</summary>
        public GameText TaskOf(ShipAgent ship)
        {
            HarvesterMining mining = PartsOf(ship).Mining;
            return mining != null && mining.State != MiningState.Inactive
                ? MiningTexts.States.For(mining.State)
                : ShipTexts.Activities.For(ship.Activity);
        }

        /// <summary>The zone's name, or null while the ship sits in a hangar.</summary>
        public string PlaceNameOf(ShipAgent ship)
        {
            return ship.IsDocked || ship.Zone == null ? null : ship.Zone.Record.PointOfInterest.Name;
        }

        /// <summary>Whether the squad's ships no longer act as one and need rows of their own.</summary>
        public bool IsSplit(IReadOnlyList<ShipAgent> squadShips)
        {
            _memberStates.Clear();
            foreach (ShipAgent ship in squadShips)
            {
                if (ship != null)
                {
                    _memberStates.Add(new SquadMemberState(PlaceOf(ship), TaskCodeOf(ship), AlertOf(ship).Kind));
                }
            }
            return SquadAgreement.IsSplit(_memberStates);
        }

        /// <summary>Whether the ships stand in more than one place, so each ship row names its zone.</summary>
        public bool AreSpread(IReadOnlyList<ShipAgent> squadShips)
        {
            object firstPlace = null;
            bool hasFirst = false;
            foreach (ShipAgent ship in squadShips)
            {
                if (ship == null)
                {
                    continue;
                }
                object place = PlaceOf(ship);
                if (hasFirst && !Equals(place, firstPlace))
                {
                    return true;
                }
                firstPlace = place;
                hasFirst = true;
            }
            return false;
        }

        /// <summary>Where the ship is, comparable between ships: its zone, or the hangar it sits in.</summary>
        public static object PlaceOf(ShipAgent ship)
        {
            return ship.IsDocked ? ship.DockedIn : (object)ship.Zone;
        }

        /// <summary>What the ship does, as a comparable code (activity or mining state).</summary>
        public int TaskCodeOf(ShipAgent ship)
        {
            HarvesterMining mining = PartsOf(ship).Mining;
            return mining != null && mining.State != MiningState.Inactive ? MiningTaskOffset + (int)mining.State : (int)ship.Activity;
        }

        ShipParts PartsOf(ShipAgent ship)
        {
            if (!_parts.TryGetValue(ship, out ShipParts parts))
            {
                parts = new ShipParts(ship);
                _parts.Add(ship, parts);
            }
            return parts;
        }

        void Watch(ShipAgent ship)
        {
            ShipDurability durability = PartsOf(ship).Durability;
            if (durability != null && !_shipsByHull.ContainsKey(durability))
            {
                _shipsByHull.Add(durability, ship);
                durability.Damaged += RecordHit;
            }
        }

        void Unwatch(ShipAgent ship)
        {
            _damage.Forget(ship);
            if (_parts.TryGetValue(ship, out ShipParts parts) && parts.Durability != null && _shipsByHull.Remove(parts.Durability))
            {
                parts.Durability.Damaged -= RecordHit;
            }
            _parts.Remove(ship);
        }

        void RecordHit(ShipDurability durability, float amount, GameText cause)
        {
            if (_shipsByHull.TryGetValue(durability, out ShipAgent ship))
            {
                _damage.RecordHit(ship, Time.time);
            }
        }

        sealed class ShipParts
        {
            public ShipParts(ShipAgent ship)
            {
                Durability = ship.TryGetComponent(out ShipDurability durability) ? durability : null;
                Mining = ship.TryGetComponent(out HarvesterMining mining) ? mining : null;
            }

            public ShipDurability Durability { get; }
            public HarvesterMining Mining { get; }
        }
    }
}
