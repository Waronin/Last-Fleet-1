using System;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public class RecentDamageLogTests
    {
        [Test]
        public void AHit_CountsAsRecent_OnlyWithinTheWindow()
        {
            RecentDamageLog<string> log = new RecentDamageLog<string>(5f);

            log.RecordHit("liner", 10f);

            Assert.IsTrue(log.WasHitRecently("liner", 15f));
            Assert.IsFalse(log.WasHitRecently("liner", 15.1f));
            Assert.IsFalse(log.WasHitRecently("tanker", 10f));
        }

        [Test]
        public void AForgottenShip_IsNoLongerRecent()
        {
            RecentDamageLog<string> log = new RecentDamageLog<string>(5f);
            log.RecordHit("liner", 10f);

            log.Forget("liner");

            Assert.IsFalse(log.WasHitRecently("liner", 10f));
        }

        [Test]
        public void AnEmptyWindow_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecentDamageLog<string>(0f));
        }
    }
}
