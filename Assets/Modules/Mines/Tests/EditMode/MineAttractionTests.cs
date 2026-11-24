using LastFleet.Mines;
using NUnit.Framework;

namespace LastFleet.Mines.Tests
{
    public class MineAttractionTests
    {
        const float StepSeconds = 0.02f;
        const float ProninTopSpeed = 65f;

        static MineAttraction CreateAttraction()
        {
            return new MineAttraction(30f, 6f, 1f, 45f, 120f, 250f, 40f);
        }

        [Test]
        public void Pull_AtTheEdge_IsTheEdgeAcceleration()
        {
            Assert.AreEqual(6f, CreateAttraction().AccelerationAt(30f), 1e-4f);
        }

        [Test]
        public void Pull_AtHalfTheDistance_IsFourTimesStronger()
        {
            Assert.AreEqual(24f, CreateAttraction().AccelerationAt(15f), 1e-4f);
        }

        [Test]
        public void Pull_StopsGrowingAtTheMinimumDistance()
        {
            MineAttraction attraction = CreateAttraction();

            Assert.AreEqual(attraction.AccelerationAt(1f), attraction.AccelerationAt(0f), 1e-4f);
        }

        [Test]
        public void BeyondTheReach_TheMineChasesOnItsOwnThrust()
        {
            Assert.AreEqual(45f, CreateAttraction().AccelerationAt(31f), 1e-4f);
        }

        [Test]
        public void Accelerate_NeverExceedsTheTopSpeed()
        {
            Assert.AreEqual(250f, CreateAttraction().Accelerate(240f, 1f, 1f), 1e-4f);
        }

        [Test]
        public void FallOntoAResting_TargetFromTheEdge_StartsSlowAndEndsFast()
        {
            MineAttraction attraction = CreateAttraction();
            float distance = 30f;
            float speed = 0f;
            float seconds = 0f;
            float speedAtHalfway = -1f;
            while (distance > 0f && seconds < 20f)
            {
                speed = attraction.Accelerate(speed, distance, StepSeconds);
                distance -= speed * StepSeconds;
                seconds += StepSeconds;
                if (speedAtHalfway < 0f && distance <= 15f)
                {
                    speedAtHalfway = speed;
                }
            }

            Assert.Less(seconds, 3f, "A mine should reach a resting target within a few seconds.");
            Assert.Less(speedAtHalfway, 25f, "Halfway in the mine should still be slow.");
            Assert.Greater(speed, 1.5f * ProninTopSpeed, "On the last meters the mine should be far faster than a Pronin fighter.");
        }

        [TestCase(10f)]
        [TestCase(30f)]
        public void AProninFleeingAtTopSpeed_IsCaughtWithinTheChaseRange(float startDistance)
        {
            MineAttraction attraction = CreateAttraction();
            float distance = startDistance;
            float speed = 0f;
            float seconds = 0f;
            while (distance > 1f && seconds < 15f)
            {
                speed = attraction.Accelerate(speed, distance, StepSeconds);
                distance += (ProninTopSpeed - speed) * StepSeconds;
                seconds += StepSeconds;
                Assert.IsTrue(attraction.IsInChaseRange(distance), $"The target got away at {distance} units after {seconds} s.");
            }

            Assert.Less(seconds, 6f);
        }

        [Test]
        public void Brake_StopsAtZero()
        {
            Assert.AreEqual(0f, CreateAttraction().Brake(10f, 1f), 1e-4f);
        }

        [Test]
        public void Reach_LocksOnAndChaseRange_KeepsTheTarget()
        {
            MineAttraction attraction = CreateAttraction();

            Assert.IsTrue(attraction.IsInReach(30f));
            Assert.IsFalse(attraction.IsInReach(30.1f));
            Assert.IsTrue(attraction.IsInChaseRange(120f));
            Assert.IsFalse(attraction.IsInChaseRange(120.1f));
        }
    }
}
