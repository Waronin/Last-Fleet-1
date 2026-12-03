using System;
using System.Collections.Generic;
using LastFleet.Ships;

namespace LastFleet.Hud
{
    /// <summary>What makes two selected ships the same for the selection panel: class, place, task and alert.</summary>
    public readonly struct SelectionShipKey : IEquatable<SelectionShipKey>
    {
        public SelectionShipKey(string className, object place, int task, RosterAlertKind alert)
        {
            ClassName = className;
            Place = place;
            Task = task;
            Alert = alert;
        }

        public string ClassName { get; }

        /// <summary>The zone, or the hangar the ship sits in.</summary>
        public object Place { get; }

        public int Task { get; }
        public RosterAlertKind Alert { get; }

        public bool Equals(SelectionShipKey other)
        {
            return ClassName == other.ClassName && Equals(Place, other.Place) && Task == other.Task && Alert == other.Alert;
        }

        public override bool Equals(object obj)
        {
            return obj is SelectionShipKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(ClassName, Place, Task, (int)Alert);
        }
    }

    /// <summary>
    /// Groups the selection as the roster groups a squad (designer decision 2026-12-03): ships that are the same
    /// (<see cref="SelectionShipKey"/>) share one row, a ship that differs gets its own. Groups keep the order in
    /// which their first ship was selected.
    /// </summary>
    public sealed class SelectionGroups
    {
        readonly List<Group> _groups = new List<Group>();
        readonly List<Group> _spare = new List<Group>();
        readonly Dictionary<SelectionShipKey, Group> _groupsByKey = new Dictionary<SelectionShipKey, Group>();

        public IReadOnlyList<Group> All => _groups;

        public void Build(IReadOnlyList<ShipAgent> ships, Func<ShipAgent, SelectionShipKey> keyOf)
        {
            _spare.AddRange(_groups);
            _groups.Clear();
            _groupsByKey.Clear();
            foreach (ShipAgent ship in ships)
            {
                if (ship == null)
                {
                    continue;
                }
                SelectionShipKey key = keyOf(ship);
                if (!_groupsByKey.TryGetValue(key, out Group group))
                {
                    group = TakeGroup();
                    _groupsByKey.Add(key, group);
                    _groups.Add(group);
                }
                group.Add(ship);
            }
        }

        Group TakeGroup()
        {
            if (_spare.Count == 0)
            {
                return new Group();
            }
            Group group = _spare[_spare.Count - 1];
            _spare.RemoveAt(_spare.Count - 1);
            group.Reset();
            return group;
        }

        public sealed class Group
        {
            readonly List<ShipAgent> _ships = new List<ShipAgent>();

            internal Group()
            {
            }

            public IReadOnlyList<ShipAgent> Ships => _ships;
            public ShipAgent First => _ships[0];

            internal void Add(ShipAgent ship)
            {
                _ships.Add(ship);
            }

            internal void Reset()
            {
                _ships.Clear();
            }
        }
    }
}
