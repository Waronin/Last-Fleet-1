using System;
using NUnit.Framework;

namespace LastFleet.Pursuit.Tests
{
    public class PursuitCountdownTests
    {
        static PursuitCountdown Create(float arrival = 780f, float warningLead = 30f)
        {
            return new PursuitCountdown(new PursuitSettings(arrival, warningLead, 30f));
        }

        [Test]
        public void Phases_FollowTheTimeline()
        {
            PursuitCountdown countdown = Create();
            Assert.AreEqual(PursuitPhase.Counting, countdown.Phase);
            Assert.AreEqual(780f, countdown.SecondsUntilArrival);

            Assert.IsFalse(countdown.Advance(749f));
            Assert.IsTrue(countdown.Advance(1f));
            Assert.AreEqual(PursuitPhase.Warning, countdown.Phase);
            Assert.AreEqual(30f, countdown.SecondsUntilArrival, 0.001f);

            Assert.IsTrue(countdown.Advance(30f));
            Assert.AreEqual(PursuitPhase.Arrived, countdown.Phase);
        }

        [Test]
        public void LongStep_SkipsStraightToArrival_AndStops()
        {
            PursuitCountdown countdown = Create();
            Assert.IsTrue(countdown.Advance(10000f));
            Assert.AreEqual(PursuitPhase.Arrived, countdown.Phase);
            Assert.IsFalse(countdown.Advance(1f));
            Assert.AreEqual(0f, countdown.SecondsUntilArrival);
        }

        [Test]
        public void WarningLeadLongerThanTheCountdown_WarnsAtOnce()
        {
            Assert.AreEqual(PursuitPhase.Warning, Create(arrival: 20f, warningLead: 30f).Phase);
        }

        [Test]
        public void InvalidSettings_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => Create(arrival: 0f));
            Assert.Throws<ArgumentException>(() => Create(warningLead: -1f));
        }

        [Test]
        public void EveryJump_Takes33SecondsOff_DownTo8Minutes36()
        {
            PursuitSettings settings = new PursuitSettings();
            Assert.AreEqual(780f, settings.ArrivalSecondsAfter(0), 1e-3f);
            Assert.AreEqual(747f, settings.ArrivalSecondsAfter(1), 1e-3f);
            Assert.AreEqual(615f, settings.ArrivalSecondsAfter(5), 1e-3f, "The finale with the prologue: 10:15.");
            Assert.AreEqual(516f, settings.ArrivalSecondsAfter(8), 1e-3f, "8:36 after the 8th jump.");
            Assert.AreEqual(516f, settings.ArrivalSecondsAfter(20), 1e-3f, "It never gets shorter.");
        }

        [Test]
        public void Countdown_UsesTheTimeForTheJumpCount()
        {
            PursuitCountdown countdown = new PursuitCountdown(new PursuitSettings(), 2);
            Assert.AreEqual(714f, countdown.SecondsUntilArrival, 1e-3f);
            Assert.AreEqual(684f, countdown.WarningSeconds, 1e-3f);
        }

        [Test]
        public void Minimum_NeverMakesTheFirstCountdownLonger()
        {
            PursuitSettings settings = new PursuitSettings(300f, 30f, 30f, 60f, 33f, 516f);
            Assert.AreEqual(300f, settings.ArrivalSecondsAfter(0), 1e-3f);
            Assert.AreEqual(300f, settings.ArrivalSecondsAfter(3), 1e-3f);
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.ArrivalSecondsAfter(-1));
            Assert.Throws<ArgumentException>(() => new PursuitSettings(780f, 30f, 30f, 60f, -1f, 516f).Validate());
        }

        [Test]
        public void NegativeTime_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create().Advance(-1f));
        }
    }
}
