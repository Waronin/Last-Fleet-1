using System;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public class SupplyGainTrackerTests
    {
        [Test]
        public void TheFirstAmount_OnlySetsTheBase()
        {
            SupplyGainTracker tracker = new SupplyGainTracker(1f);

            Assert.AreEqual(0, tracker.Observe(500f, 0f));
        }

        [Test]
        public void AGain_ShowsAtOnce_AndDropsAreIgnored()
        {
            SupplyGainTracker tracker = new SupplyGainTracker(1f);
            tracker.Observe(500f, 0f);

            Assert.AreEqual(0, tracker.Observe(480f, 0.2f));
            Assert.AreEqual(250, tracker.Observe(729.6f, 0.2f));
        }

        [Test]
        public void GainsWithinTheWindow_ShowAsOneNumberAfterIt()
        {
            SupplyGainTracker tracker = new SupplyGainTracker(1f);
            tracker.Observe(0f, 0f);
            Assert.AreEqual(100, tracker.Observe(100f, 0.2f));

            Assert.AreEqual(0, tracker.Observe(150f, 0.2f));
            Assert.AreEqual(0, tracker.Observe(200f, 0.2f));
            Assert.AreEqual(100, tracker.Observe(200f, 0.6f));
        }

        [Test]
        public void ATrickleBelowOne_WaitsUntilItAddsUpToOne()
        {
            SupplyGainTracker tracker = new SupplyGainTracker(1f);
            tracker.Observe(10f, 0f);

            Assert.AreEqual(0, tracker.Observe(10.4f, 0.5f));
            Assert.AreEqual(0, tracker.Observe(10.8f, 0.5f));
            Assert.AreEqual(1, tracker.Observe(11.2f, 0.5f));
        }

        [Test]
        public void ReportedGains_AreExact_AndCollectedOverTheWindow()
        {
            SupplyGainTracker tracker = new SupplyGainTracker(1f);
            tracker.AddGain(500f);
            tracker.AddGain(-20f);

            Assert.AreEqual(500, tracker.Collect(0.2f));
            tracker.AddGain(120f);
            Assert.AreEqual(0, tracker.Collect(0.5f));
            Assert.AreEqual(120, tracker.Collect(0.5f));
        }

        [Test]
        public void Reset_ForgetsTheBase()
        {
            SupplyGainTracker tracker = new SupplyGainTracker(1f);
            tracker.Observe(10f, 0f);
            tracker.Reset();

            Assert.AreEqual(0, tracker.Observe(900f, 0.2f));
        }

        [Test]
        public void NegativeTimes_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SupplyGainTracker(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SupplyGainTracker(1f).Observe(1f, -0.1f));
        }
    }
}
