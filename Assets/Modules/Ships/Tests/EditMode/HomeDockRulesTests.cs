using System;
using NUnit.Framework;

namespace LastFleet.Ships.Tests
{
    public class HomeDockRulesTests
    {
        [Test]
        public void ADockWithRoom_TakesTheShips()
        {
            Assert.AreEqual(HomeDockRefusal.None, HomeDockRules.Check(4, 2, 6, false));
        }

        [Test]
        public void ADockThatWouldBeOverbooked_Refuses()
        {
            Assert.AreEqual(HomeDockRefusal.NotEnoughRoom, HomeDockRules.Check(4, 3, 6, false));
        }

        [Test]
        public void ShipsAlreadyHome_NeedNoChange()
        {
            Assert.AreEqual(HomeDockRefusal.AlreadyHome, HomeDockRules.Check(0, 6, 6, false));
        }

        [Test]
        public void DuringTheJumpCharge_NobodyChangesDocks()
        {
            Assert.AreEqual(HomeDockRefusal.JumpCharging, HomeDockRules.Check(1, 0, 6, true));
        }

        [Test]
        public void NegativeCounts_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HomeDockRules.Check(-1, 0, 6, false));
        }
    }
}
