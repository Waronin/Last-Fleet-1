using System.Collections.Generic;
using LastFleet.Ships;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastFleet.Hud.Tests
{
    public class LeftBehindGroupsTests
    {
        readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void DestroyShips()
        {
            foreach (GameObject shipObject in _created)
            {
                Object.DestroyImmediate(shipObject);
            }
            _created.Clear();
        }

        [Test]
        public void SquadMembersLeftBehind_FormOneGroupAtTheFirstMembersPlace()
        {
            SquadRoster squads = new SquadRoster();
            ShipAgent single = CreateShip();
            ShipAgent first = CreateShip();
            ShipAgent second = CreateShip();
            squads.Form(new List<ShipAgent> { first, second });
            LeftBehindGroups groups = new LeftBehindGroups();

            groups.Build(new List<ShipAgent> { single, first, second }, squads);

            Assert.AreEqual(2, groups.All.Count);
            Assert.AreSame(single, groups.All[0].First);
            Assert.AreEqual(1, groups.All[0].Count);
            Assert.AreSame(first, groups.All[1].First);
            Assert.AreEqual(2, groups.All[1].Count);
        }

        [Test]
        public void OnlyTheSquadMembersLeftBehind_AreCounted()
        {
            SquadRoster squads = new SquadRoster();
            ShipAgent outside = CreateShip();
            ShipAgent docked = CreateShip();
            squads.Form(new List<ShipAgent> { outside, docked });
            LeftBehindGroups groups = new LeftBehindGroups();

            groups.Build(new List<ShipAgent> { outside }, squads);

            Assert.AreEqual(1, groups.All.Count);
            Assert.AreEqual(1, groups.All[0].Count);
        }

        [Test]
        public void Rebuild_ReplacesTheGroupsAndSkipsLostShips()
        {
            LeftBehindGroups groups = new LeftBehindGroups();
            groups.Build(new List<ShipAgent> { CreateShip(), CreateShip() }, null);

            groups.Build(new List<ShipAgent> { null, CreateShip() }, null);

            Assert.AreEqual(1, groups.All.Count);
            Assert.AreEqual(1, groups.All[0].Count);
        }

        ShipAgent CreateShip()
        {
            GameObject shipObject = new GameObject("Harvester");
            _created.Add(shipObject);
            return shipObject.AddComponent<ShipAgent>();
        }
    }
}
