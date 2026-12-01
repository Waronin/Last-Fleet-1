using System;
using NUnit.Framework;

namespace LastFleet.Bombers.Tests
{
    public class TorpedoLauncherCycleTests
    {
        [Test]
        public void FirstTorpedo_ChargesAsSoonAsATargetIsInRange()
        {
            TorpedoLauncherCycle cycle = new TorpedoLauncherCycle(7f, 12f, 2f);
            Assert.IsFalse(cycle.Advance(0.1f, false, 0f));
            Assert.AreEqual(LauncherPhase.Reloading, cycle.Phase);

            Assert.IsFalse(cycle.Advance(0.1f, true, 0f));
            Assert.AreEqual(LauncherPhase.Charging, cycle.Phase);
            Assert.IsFalse(cycle.Advance(1.5f, true, 0f));
            Assert.IsTrue(cycle.Advance(0.5f, true, 0f));
            Assert.AreEqual(LauncherPhase.Reloading, cycle.Phase);
        }

        [Test]
        public void FromLaunchToLaunch_TheRolledIntervalPasses_ChargeIncluded()
        {
            TorpedoLauncherCycle cycle = new TorpedoLauncherCycle(7f, 12f, 2f);
            cycle.Advance(0f, true, 0f);
            Assert.IsTrue(cycle.Advance(2f, true, 1f));

            // Roll 1 picks the longest interval: 12 s, of which the last 2 s are the charge.
            Assert.AreEqual(10f, cycle.ReloadRemainingSeconds, 1e-4f);
            Assert.IsFalse(cycle.Advance(10f, true, 0f));
            Assert.AreEqual(LauncherPhase.Charging, cycle.Phase);
            Assert.IsTrue(cycle.Advance(2f, true, 0f));
        }

        [Test]
        public void Interval_LiesBetweenMinimumAndMaximum()
        {
            TorpedoLauncherCycle cycle = new TorpedoLauncherCycle(7f, 12f, 2f);
            Assert.AreEqual(7f, cycle.IntervalSeconds(0f), 1e-4f);
            Assert.AreEqual(9.5f, cycle.IntervalSeconds(0.5f), 1e-4f);
            Assert.AreEqual(12f, cycle.IntervalSeconds(1f), 1e-4f);
            Assert.AreEqual(12f, cycle.IntervalSeconds(3f), 1e-4f);
        }

        [Test]
        public void LosingTheTarget_BreaksTheChargeOff_AndTheNextChargeStartsFull()
        {
            TorpedoLauncherCycle cycle = new TorpedoLauncherCycle(7f, 12f, 2f);
            cycle.Advance(0f, true, 0f);
            cycle.Advance(1.5f, true, 0f);
            Assert.AreEqual(0.75f, cycle.ChargeFraction, 1e-4f);

            Assert.IsFalse(cycle.Advance(0.5f, false, 0f));
            Assert.AreEqual(LauncherPhase.Reloading, cycle.Phase);
            Assert.AreEqual(0f, cycle.ChargeFraction);

            cycle.Advance(0f, true, 0f);
            Assert.IsFalse(cycle.Advance(1.5f, true, 0f));
            Assert.IsTrue(cycle.Advance(0.5f, true, 0f));
        }

        [Test]
        public void WithoutATarget_AFinishedReloadWaits()
        {
            TorpedoLauncherCycle cycle = new TorpedoLauncherCycle(7f, 12f, 2f);
            cycle.Advance(0f, true, 0f);
            cycle.Advance(2f, true, 0f);
            Assert.IsFalse(cycle.Advance(60f, false, 0f));
            Assert.AreEqual(0f, cycle.ReloadRemainingSeconds);
            Assert.AreEqual(LauncherPhase.Reloading, cycle.Phase);
        }

        [Test]
        public void InvalidTimes_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TorpedoLauncherCycle(1f, 12f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TorpedoLauncherCycle(7f, 5f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TorpedoLauncherCycle(7f, 12f, 2f).Advance(-1f, true, 0f));
        }
    }
}
