using System.Collections.Generic;
using LastFleet.Ships;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastFleet.Hud.Tests
{
    public class SelectionGroupsTests
    {
        static readonly object Belt = new object();
        static readonly object Moon = new object();

        readonly List<GameObject> _created = new List<GameObject>();
        readonly Dictionary<ShipAgent, SelectionShipKey> _keys = new Dictionary<ShipAgent, SelectionShipKey>();

        [TearDown]
        public void DestroyShips()
        {
            foreach (GameObject shipObject in _created)
            {
                Object.DestroyImmediate(shipObject);
            }
            _created.Clear();
            _keys.Clear();
        }

        [Test]
        public void SameShips_ShareOneGroup()
        {
            ShipAgent first = CreateShip("Harvester", Belt);
            ShipAgent second = CreateShip("Harvester", Belt);
            SelectionGroups groups = new SelectionGroups();

            groups.Build(new List<ShipAgent> { first, second }, ship => _keys[ship]);

            Assert.AreEqual(1, groups.All.Count);
            CollectionAssert.AreEqual(new[] { first, second }, groups.All[0].Ships);
        }

        [Test]
        public void ShipsThatDiffer_SplitApart_InSelectionOrder()
        {
            ShipAgent harvester = CreateShip("Harvester", Belt);
            ShipAgent fighter = CreateShip("Fighter", Belt);
            ShipAgent elsewhere = CreateShip("Harvester", Moon);
            ShipAgent hit = CreateShip("Harvester", Belt, RosterAlertKind.UnderAttack);
            ShipAgent same = CreateShip("Harvester", Belt);
            SelectionGroups groups = new SelectionGroups();

            groups.Build(new List<ShipAgent> { harvester, fighter, elsewhere, hit, same }, ship => _keys[ship]);

            Assert.AreEqual(4, groups.All.Count);
            CollectionAssert.AreEqual(new[] { harvester, same }, groups.All[0].Ships);
            Assert.AreSame(fighter, groups.All[1].First);
            Assert.AreSame(elsewhere, groups.All[2].First);
            Assert.AreSame(hit, groups.All[3].First);
        }

        [Test]
        public void Rebuild_ReplacesTheGroupsAndSkipsLostShips()
        {
            ShipAgent first = CreateShip("Harvester", Belt);
            ShipAgent second = CreateShip("Fighter", Belt);
            SelectionGroups groups = new SelectionGroups();
            groups.Build(new List<ShipAgent> { first, second }, ship => _keys[ship]);

            groups.Build(new List<ShipAgent> { null, second }, ship => _keys[ship]);

            Assert.AreEqual(1, groups.All.Count);
            CollectionAssert.AreEqual(new[] { second }, groups.All[0].Ships);
        }

        ShipAgent CreateShip(string className, object place, RosterAlertKind alert = RosterAlertKind.None)
        {
            GameObject shipObject = new GameObject(className);
            _created.Add(shipObject);
            ShipAgent ship = shipObject.AddComponent<ShipAgent>();
            _keys.Add(ship, new SelectionShipKey(className, place, 0, alert));
            return ship;
        }
    }
}
