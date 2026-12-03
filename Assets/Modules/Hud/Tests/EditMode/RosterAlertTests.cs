using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public class RosterAlertTests
    {
        [Test]
        public void AHealthyShip_HasNoAlert()
        {
            RosterAlert alert = RosterAlert.Of(1f, 1f, false);

            Assert.AreEqual(RosterAlertKind.None, alert.Kind);
            Assert.IsFalse(alert.IsCritical);
        }

        [Test]
        public void AnAttack_OutranksLowHull_WhichOutranksLowTank()
        {
            Assert.AreEqual(RosterAlertKind.UnderAttack, RosterAlert.Of(0.2f, 0.1f, true).Kind);
            Assert.AreEqual(RosterAlertKind.LowHull, RosterAlert.Of(0.2f, 0.1f, false).Kind);
            Assert.AreEqual(RosterAlertKind.LowTank, RosterAlert.Of(0.9f, 0.1f, false).Kind);
        }

        [Test]
        public void OnlyAttackAndLowHull_AreCritical()
        {
            Assert.IsTrue(RosterAlert.Of(1f, 1f, true).IsCritical);
            Assert.IsTrue(RosterAlert.Of(0.4f, 1f, false).IsCritical);
            Assert.IsFalse(RosterAlert.Of(1f, 0.1f, false).IsCritical);
        }

        [Test]
        public void TheThresholds_AreExclusive()
        {
            Assert.AreEqual(RosterAlertKind.None, RosterAlert.Of(RosterAlert.LowHullFraction, RosterAlert.LowTankFraction, false).Kind);
        }

        [Test]
        public void MoreUrgent_PicksTheHigherKind()
        {
            RosterAlert tank = RosterAlert.Of(1f, 0.1f, false);
            RosterAlert attack = RosterAlert.Of(1f, 1f, true);

            Assert.AreEqual(RosterAlertKind.UnderAttack, RosterAlert.MoreUrgent(tank, attack).Kind);
            Assert.AreEqual(RosterAlertKind.UnderAttack, RosterAlert.MoreUrgent(attack, tank).Kind);
        }
    }
}
