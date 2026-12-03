using System;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public class PursuitTimelineTests
    {
        [Test]
        public void Now_AndCooldownEnd_AreSharesOfTheCountdown()
        {
            PursuitTimeline timeline = PursuitTimeline.Of(100f, 400f, 50f);

            Assert.AreEqual(0.25f, timeline.NowFraction, 1e-5f);
            Assert.AreEqual(0.375f, timeline.CooldownEndFraction, 1e-5f);
        }

        [Test]
        public void WithoutCooldown_TheCooldownEndsNow()
        {
            PursuitTimeline timeline = PursuitTimeline.Of(100f, 400f, 0f);

            Assert.AreEqual(timeline.NowFraction, timeline.CooldownEndFraction, 1e-5f);
        }

        [Test]
        public void ACooldownPastTheArrival_AndTimeAfterIt_StayOnTheAxis()
        {
            Assert.AreEqual(1f, PursuitTimeline.Of(300f, 400f, 500f).CooldownEndFraction, 1e-5f);
            Assert.AreEqual(1f, PursuitTimeline.Of(500f, 400f, 0f).NowFraction, 1e-5f);
        }

        [Test]
        public void AnArrivalAtTheStart_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PursuitTimeline.Of(0f, 0f, 10f));
        }
    }
}
