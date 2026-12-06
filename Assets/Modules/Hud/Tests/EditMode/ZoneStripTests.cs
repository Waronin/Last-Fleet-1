using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public sealed class ZoneStripTests
    {
        [Test]
        public void OwnShips_ShowCapitalAndSmallApart_EnemiesCountedAlone()
        {
            ZoneShipTally tally = new ZoneShipTally();
            tally.AddOwn(2, true);
            tally.AddOwn(2, false);
            tally.AddOwn(2, false);
            tally.AddOwn(5, false);
            tally.AddOwn(7, true);
            tally.AddEnemy(5);
            tally.AddEnemy(5);

            Assert.That(tally.OwnTextOf(2), Is.EqualTo("1·2"));
            Assert.That(tally.OwnTextOf(5), Is.EqualTo("1"), "Small ships only");
            Assert.That(tally.OwnTextOf(7), Is.EqualTo("1"), "A capital ship only");
            Assert.That(tally.OwnTextOf(9), Is.Empty);
            Assert.That(tally.EnemiesIn(5), Is.EqualTo(2));
            Assert.That(tally.EnemiesIn(2), Is.Zero);

            tally.Clear();
            Assert.That(tally.OwnTextOf(2), Is.Empty);
        }

        [Test]
        public void AZoneRevealedLater_IsNewUntilViewed()
        {
            ZoneNewness newness = new ZoneNewness();
            newness.BeginSystem(4);
            newness.SeeRevealed(0);
            newness.EndLook();
            Assert.That(newness.IsNew(0), Is.False, "Revealed when the system was first seen");

            newness.SeeRevealed(0);
            newness.SeeRevealed(3);
            newness.EndLook();
            Assert.That(newness.IsNew(3), Is.True);

            newness.MarkViewed(3);
            newness.SeeRevealed(3);
            newness.EndLook();
            Assert.That(newness.IsNew(3), Is.False);
        }

        [Test]
        public void ATabName_DropsTheSystemName()
        {
            Assert.That(ZoneTabName.WithoutSystem("Oridra Minor Station 3", "Oridra Minor"), Is.EqualTo("Station 3"));
            Assert.That(ZoneTabName.WithoutSystem("Oridra Minor IV-a", "Oridra Minor"), Is.EqualTo("IV-a"));
            Assert.That(ZoneTabName.WithoutSystem("Distress Beacon", "Oridra Minor"), Is.EqualTo("Distress Beacon"), "Another name");
            Assert.That(ZoneTabName.WithoutSystem("Oridra Minor", "Oridra Minor"), Is.EqualTo("Oridra Minor"), "Nothing would be left");
            Assert.That(ZoneTabName.WithoutSystem("Oridra Minority", "Oridra Minor"), Is.EqualTo("Oridra Minority"), "Only a whole word");
        }

        [Test]
        public void ANewSystem_StartsOver_TheSameSystemKeepsItsState()
        {
            ZoneNewness newness = new ZoneNewness();
            newness.BeginSystem(1);
            newness.EndLook();
            newness.SeeRevealed(2);
            newness.EndLook();

            newness.BeginSystem(1);
            Assert.That(newness.IsNew(2), Is.True, "Same system");

            newness.BeginSystem(6);
            newness.SeeRevealed(2);
            newness.EndLook();
            Assert.That(newness.IsNew(2), Is.False, "Already revealed on arrival in the new system");
        }
    }
}
