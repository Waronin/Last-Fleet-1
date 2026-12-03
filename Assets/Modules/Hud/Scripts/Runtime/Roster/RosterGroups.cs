using System.Collections.Generic;
using LastFleet.Ships;
using LastFleet.Shared.Text;

namespace LastFleet.Hud
{
    /// <summary>
    /// Groups the fleet for the roster: one group per capital ship (its home-dock squads and single small
    /// ships as members) plus one group for small ships without a home dock. Groups and members keep their
    /// identity between builds, so their rows survive; the order follows the fleet registry.
    /// </summary>
    public sealed class RosterGroups
    {
        /// <summary>Stands in for the carrier of the group without a home dock.</summary>
        static readonly object NoHomeKey = new object();

        readonly List<Group> _groups = new List<Group>();
        readonly Dictionary<object, Group> _groupsByKey = new Dictionary<object, Group>();
        readonly Dictionary<object, Member> _membersByKey = new Dictionary<object, Member>();
        readonly HashSet<object> _seen = new HashSet<object>();
        readonly List<object> _stale = new List<object>();

        public IReadOnlyList<Group> All => _groups;

        public void Build(ShipRegistry fleet)
        {
            _groups.Clear();
            _seen.Clear();
            foreach (ShipAgent ship in fleet.Ships)
            {
                if (ship.IsCapital)
                {
                    Group group = GroupFor(ship, ship, ship.DisplayName);
                    _groups.Add(group);
                }
            }
            Group noHome = GroupFor(NoHomeKey, null, HudTexts.RosterNoHome.Format());

            foreach (ShipAgent ship in fleet.Ships)
            {
                if (ship.IsCapital)
                {
                    continue;
                }
                Member member = fleet.Squads.TryGetSquad(ship, out Squad squad)
                    ? MemberFor(squad, squad.Members, squad.DisplayName, ship)
                    : MemberFor(ship, null, ship.DisplayName, ship);
                if (member == null)
                {
                    continue;
                }
                Hangar home = ship.HomeHangar;
                Group owner = home != null && _groupsByKey.TryGetValue(home.Carrier, out Group carrierGroup) && _seen.Contains(home.Carrier)
                    ? carrierGroup
                    : noHome;
                owner.AddMember(member);
            }
            if (noHome.Members.Count > 0)
            {
                _groups.Add(noHome);
            }
            Prune(_groupsByKey);
            Prune(_membersByKey);
        }

        Group GroupFor(object key, ShipAgent carrier, GameText name)
        {
            if (!_groupsByKey.TryGetValue(key, out Group group))
            {
                group = new Group(key, carrier);
                _groupsByKey.Add(key, group);
            }
            group.Reset(name);
            _seen.Add(key);
            return group;
        }

        /// <summary>The member for a squad or a single ship; null when the squad was already added for another of its ships.</summary>
        Member MemberFor(object key, IReadOnlyList<ShipAgent> squadShips, GameText name, ShipAgent ship)
        {
            if (_seen.Contains(key))
            {
                return null;
            }
            _seen.Add(key);
            if (!_membersByKey.TryGetValue(key, out Member member))
            {
                member = new Member(key);
                _membersByKey.Add(key, member);
            }
            member.Update(name, squadShips, ship);
            return member;
        }

        void Prune<TValue>(Dictionary<object, TValue> byKey)
        {
            _stale.Clear();
            foreach (object key in byKey.Keys)
            {
                if (!_seen.Contains(key))
                {
                    _stale.Add(key);
                }
            }
            foreach (object key in _stale)
            {
                byKey.Remove(key);
            }
        }

        /// <summary>A capital ship's folder, or the folder of small ships without a home dock (no carrier).</summary>
        public sealed class Group
        {
            readonly List<Member> _members = new List<Member>();
            readonly List<ShipAgent> _ships = new List<ShipAgent>(1);

            public Group(object key, ShipAgent carrier)
            {
                Key = key.GetHashCode();
                Carrier = carrier;
                if (carrier != null)
                {
                    _ships.Add(carrier);
                }
            }

            public int Key { get; }
            public ShipAgent Carrier { get; }
            public GameText Name { get; private set; }

            /// <summary>The ships a click on the folder selects: the carrier, none without one.</summary>
            public IReadOnlyList<ShipAgent> Ships => _ships;

            public IReadOnlyList<Member> Members => _members;
            public RosterRow Row { get; set; }
            public UnityEngine.UIElements.VisualElement Folder { get; set; }

            internal void Reset(GameText name)
            {
                Name = name;
                _members.Clear();
            }

            internal void AddMember(Member member)
            {
                _members.Add(member);
            }
        }

        /// <summary>A squad, or a small ship outside any squad.</summary>
        public sealed class Member
        {
            readonly List<ShipAgent> _single = new List<ShipAgent>(1);

            public Member(object key)
            {
                Key = key.GetHashCode();
            }

            public int Key { get; }
            public GameText Name { get; private set; }
            public IReadOnlyList<ShipAgent> Ships { get; private set; }

            public RosterRow Row { get; set; }

            internal void Update(GameText name, IReadOnlyList<ShipAgent> squadShips, ShipAgent ship)
            {
                Name = name;
                if (squadShips != null)
                {
                    Ships = squadShips;
                    return;
                }
                _single.Clear();
                _single.Add(ship);
                Ships = _single;
            }
        }
    }
}
