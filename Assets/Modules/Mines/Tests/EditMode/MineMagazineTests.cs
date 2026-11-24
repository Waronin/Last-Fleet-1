using LastFleet.Mines;
using NUnit.Framework;

namespace LastFleet.Mines.Tests
{
    public class MineMagazineTests
    {
        [Test]
        public void NewMagazine_IsFullWithThreeFields()
        {
            MineMagazine magazine = new MineMagazine(8, 3);

            Assert.AreEqual(24, magazine.Count);
            Assert.AreEqual(3, magazine.FieldsLeft);
            Assert.AreEqual(0, magazine.Missing);
        }

        [Test]
        public void ShortLastField_StillCountsAsAField()
        {
            MineMagazine magazine = new MineMagazine(8, 3);
            for (int i = 0; i < 20; i++)
            {
                magazine.TryTake();
            }

            Assert.AreEqual(1, magazine.FieldsLeft);
            Assert.AreEqual(4, magazine.NextFieldSize);
        }

        [Test]
        public void TryTake_FailsWhenEmpty()
        {
            MineMagazine magazine = new MineMagazine(1, 1);

            Assert.IsTrue(magazine.TryTake());
            Assert.IsFalse(magazine.TryTake());
            Assert.IsTrue(magazine.IsEmpty);
            Assert.AreEqual(0, magazine.FieldsLeft);
        }

        [Test]
        public void Refill_AddsOnlyWhatFits()
        {
            MineMagazine magazine = new MineMagazine(8, 3);
            magazine.TryTake();
            magazine.TryTake();

            Assert.AreEqual(2, magazine.Refill(10));
            Assert.AreEqual(24, magazine.Count);
        }
    }
}
