using System.Collections.Generic;
using LastFleet.Ships;
using LastFleet.Shared.Text;

namespace LastFleet.Hud
{
    /// <summary>
    /// The small ships a jump would leave behind, grouped by squad as the roster shows them: one group per
    /// squad (only its ships that stay behind) or per single ship, in the order the plan lists them.
    /// </summary>
    public sealed class LeftBehindGroups
    {
        readonly List<Group> _groups = new List<Group>();
        readonly Dictionary<object, Group> _groupsByKey = new Dictionary<object, Group>();

        public IReadOnlyList<Group> All => _groups;

        public void Build(IReadOnlyList<ShipAgent> leftBehind, SquadRoster squads)
        {
            _groups.Clear();
            _groupsByKey.Clear();
            foreach (ShipAgent ship in leftBehind)
            {
                if (ship == null)
                {
                    continue;
                }
                Squad squad = null;
                if (squads != null && squads.TryGetSquad(ship, out Squad found))
                {
                    squad = found;
                }
                object key = squad != null ? squad : ship;
                if (!_groupsByKey.TryGetValue(key, out Group group))
                {
                    group = new Group(squad != null ? squad.DisplayName : ship.DisplayName, ship);
                    _groupsByKey.Add(key, group);
                    _groups.Add(group);
                }
                group.Count++;
            }
        }

        public sealed class Group
        {
            internal Group(GameText name, ShipAgent first)
            {
                Name = name;
                First = first;
            }

            public GameText Name { get; }

            /// <summary>The first of its ships in the plan; tells where the group is.</summary>
            public ShipAgent First { get; }

            public int Count { get; internal set; }
        }
    }
}
