using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LastFleet.Jammers.Tests
{
    public class JammerRulesTests
    {
        [Test]
        public void Ring_CatchesWhatIsWithinItsRadius()
        {
            Vector2 jammer = new Vector2(10f, 0f);
            Assert.IsTrue(JammerRules.IsInRing(jammer, 200f, new Vector2(210f, 0f)));
            Assert.IsFalse(JammerRules.IsInRing(jammer, 200f, new Vector2(211f, 0f)));
            Assert.IsTrue(JammerRules.IsInRing(jammer, 200f, jammer));
        }

        [Test]
        public void Center_IsTheMiddleOfTheCapitalShips()
        {
            List<Vector2> ships = new List<Vector2> { new Vector2(0f, 0f), new Vector2(30f, 0f), new Vector2(0f, 60f) };
            Assert.IsTrue(JammerRules.TryGetCenter(ships, out Vector2 center));
            Assert.AreEqual(10f, center.x, 1e-4f);
            Assert.AreEqual(20f, center.y, 1e-4f);
            Assert.IsFalse(JammerRules.TryGetCenter(new List<Vector2>(), out _));
        }

        [Test]
        public void HoldPoint_StaysOutOfEveryHull_SoItCanBeShot()
        {
            List<(Vector2 Center, float Radius)> hulls = new List<(Vector2 Center, float Radius)>
            {
                (new Vector2(0f, 0f), 4.5f),
                (new Vector2(12f, 0f), 6.5f)
            };
            Vector2 hold = JammerRules.ClearOfHulls(new Vector2(1f, 0f), hulls, 6f);
            foreach ((Vector2 center, float radius) in hulls)
            {
                Assert.GreaterOrEqual(Vector2.Distance(hold, center), radius + 6f - 1e-3f);
            }

            Vector2 open = new Vector2(0f, 40f);
            Assert.AreEqual(open, JammerRules.ClearOfHulls(open, hulls, 6f), "A point in the open stays where it is.");
        }

        [Test]
        public void NewCourse_ForAnotherZone_MovedShips_OrIdlingAway()
        {
            Assert.IsTrue(JammerRules.NeedsNewCourse(false, 0f, false, 0f, 20f));
            Assert.IsTrue(JammerRules.NeedsNewCourse(true, 25f, false, 0f, 20f));
            Assert.IsTrue(JammerRules.NeedsNewCourse(true, 5f, true, 40f, 20f));
            Assert.IsFalse(JammerRules.NeedsNewCourse(true, 5f, true, 10f, 20f));
            Assert.IsFalse(JammerRules.NeedsNewCourse(true, 5f, false, 300f, 20f), "Under way it keeps its course.");
        }
    }
}
