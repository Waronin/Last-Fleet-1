using NUnit.Framework;
using UnityEngine;

namespace LastFleet.Bombers.Tests
{
    public class BomberGeometryTests
    {
        [Test]
        public void Steer_TurnsByAtMostTheTurnRate()
        {
            Vector2 heading = TorpedoGuidance.Steer(Vector2.up, Vector2.right, 30f);
            Assert.AreEqual(30f, Vector2.Angle(Vector2.up, heading), 1e-3f);
            Assert.Greater(heading.x, 0f, "It turns towards the target's side.");
            Assert.AreEqual(1f, heading.magnitude, 1e-4f);
        }

        [Test]
        public void Steer_PointsStraightAtATargetWithinTheTurnRate()
        {
            Vector2 toTarget = new Vector2(1f, 1f);
            Vector2 heading = TorpedoGuidance.Steer(Vector2.up, toTarget, 90f);
            Assert.AreEqual(0f, Vector2.Angle(toTarget, heading), 1e-3f);
        }

        [Test]
        public void Steer_KeepsItsHeadingOnTopOfTheTarget()
        {
            Assert.AreEqual(Vector2.up, TorpedoGuidance.Steer(Vector2.up, Vector2.zero, 90f));
        }

        [Test]
        public void HoldPoint_LiesShortOfTheTarget_OnTheBombersSide()
        {
            Vector2 hold = BomberApproach.HoldPoint(new Vector2(100f, 0f), new Vector2(-300f, 0f), 150f, 450f);
            Assert.AreEqual(-50f, hold.x, 1e-4f);
            Assert.AreEqual(0f, hold.y, 1e-4f);
        }

        [Test]
        public void HoldPoint_StaysInsideTheZone()
        {
            Vector2 hold = BomberApproach.HoldPoint(new Vector2(400f, 0f), new Vector2(1f, 0f), 150f, 450f);
            Assert.AreEqual(450f, hold.magnitude, 1e-3f);
        }

        [Test]
        public void NewCourse_ForAnotherZone_AMovedTarget_OrIdlingOutOfRange()
        {
            Assert.IsTrue(BomberApproach.NeedsNewCourse(false, 0f, 30f, false, 100f, 200f, false));
            Assert.IsTrue(BomberApproach.NeedsNewCourse(true, 31f, 30f, false, 100f, 200f, false));
            Assert.IsTrue(BomberApproach.NeedsNewCourse(true, 0f, 30f, true, 250f, 200f, false));
            Assert.IsFalse(BomberApproach.NeedsNewCourse(true, 10f, 30f, true, 150f, 200f, false));
            Assert.IsFalse(BomberApproach.NeedsNewCourse(true, 10f, 30f, false, 250f, 200f, true), "Under way it keeps its course.");
            Assert.IsTrue(BomberApproach.NeedsNewCourse(true, 10f, 30f, true, 150f, 200f, true), "Cover in the way: it moves around the target.");
        }

        [Test]
        public void Rotate_TurnsCounterclockwiseForPositiveAngles()
        {
            Vector2 turned = BomberApproach.Rotate(Vector2.right, 90f);
            Assert.AreEqual(0f, turned.x, 1e-4f);
            Assert.AreEqual(1f, turned.y, 1e-4f);
        }
    }
}
