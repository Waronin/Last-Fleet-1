using System;
using NUnit.Framework;

namespace LastFleet.Pursuit.Tests
{
    public class BomberWaveRulesTests
    {
        const int FirstJump = 2;
        const int FirstWave = 2;
        const int PerWave = 1;
        const int Maximum = 2;

        static int Bombers(int wave, int jumps, int living)
        {
            return BomberWaveRules.BombersToLaunch(wave, jumps, living, FirstJump, FirstWave, PerWave, Maximum);
        }

        [Test]
        public void BeforeTheSecondJump_NoWaveBringsBombers()
        {
            Assert.AreEqual(0, Bombers(2, 0, 0));
            Assert.AreEqual(0, Bombers(5, 1, 0));
        }

        [Test]
        public void FromTheSecondJump_BombersComeWithTheSecondWave()
        {
            Assert.AreEqual(0, Bombers(1, 2, 0), "The wave on the carrier's arrival brings fighters only.");
            Assert.AreEqual(1, Bombers(2, 2, 0));
            Assert.AreEqual(1, Bombers(3, 5, 0));
        }

        [Test]
        public void LivingBombers_CapFurtherWaves()
        {
            Assert.AreEqual(1, Bombers(3, 2, 1));
            Assert.AreEqual(0, Bombers(4, 2, 2));
            Assert.AreEqual(0, Bombers(4, 2, 3));
        }

        [Test]
        public void InvalidCounts_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Bombers(0, 2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Bombers(1, -1, 0));
        }
    }
}
