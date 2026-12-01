using System;
using NUnit.Framework;

namespace LastFleet.Pursuit.Tests
{
    public class JammerWaveRulesTests
    {
        [Test]
        public void FromTheFourthJump_TheFirstWaveBringsOneJammer()
        {
            Assert.AreEqual(0, JammerWaveRules.JammersToLaunch(1, 3, 4));
            Assert.AreEqual(1, JammerWaveRules.JammersToLaunch(1, 4, 4));
            Assert.AreEqual(1, JammerWaveRules.JammersToLaunch(1, 7, 4));
        }

        [Test]
        public void LaterWaves_NeverBringAJammer()
        {
            Assert.AreEqual(0, JammerWaveRules.JammersToLaunch(2, 4, 4));
            Assert.AreEqual(0, JammerWaveRules.JammersToLaunch(5, 9, 4));
        }

        [Test]
        public void InvalidCounts_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => JammerWaveRules.JammersToLaunch(0, 4, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => JammerWaveRules.JammersToLaunch(1, -1, 4));
        }
    }
}
