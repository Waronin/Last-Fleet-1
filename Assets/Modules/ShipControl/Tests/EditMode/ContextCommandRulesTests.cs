using NUnit.Framework;

namespace LastFleet.ShipControl.Tests
{
    public class ContextCommandRulesTests
    {
        [Test]
        public void WithoutASelection_ARightClickDoesNothing()
        {
            Assert.AreEqual(ContextCommand.None, ContextCommandRules.ForDeposit(false, false, false, false));
            Assert.AreEqual(ContextCommand.None, ContextCommandRules.ForStation(false, false, false, false));
        }

        [Test]
        public void OnADeposit_HarvestersMine_EvenWithAScoutAlongAndUnscanned()
        {
            Assert.AreEqual(ContextCommand.Mine, ContextCommandRules.ForDeposit(true, true, true, false));
        }

        [Test]
        public void OnADeposit_ScoutsScanOnlyWhileUnscanned()
        {
            Assert.AreEqual(ContextCommand.Scan, ContextCommandRules.ForDeposit(true, false, true, false));
            Assert.AreEqual(ContextCommand.Move, ContextCommandRules.ForDeposit(true, false, true, true));
        }

        [Test]
        public void OnAStation_AnUnscannedStationIsScannedFirst()
        {
            Assert.AreEqual(ContextCommand.Scan, ContextCommandRules.ForStation(true, true, true, false));
        }

        [Test]
        public void OnAStation_SmallShipsDock_CapitalShipsOnlyMove()
        {
            Assert.AreEqual(ContextCommand.Dock, ContextCommandRules.ForStation(true, true, true, true));
            Assert.AreEqual(ContextCommand.Move, ContextCommandRules.ForStation(true, false, false, false));
        }
    }
}
