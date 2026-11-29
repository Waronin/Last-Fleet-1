using NUnit.Framework;
using UnityEngine;

namespace LastFleet.Ships.Tests
{
    public class ThrusterFiringTests
    {
        static readonly Vector3 RearLeft = new Vector3(-0.5f, 0f, -0.8f);

        [Test]
        public void NozzleBlowingBackward_FiresWhenPushingAhead()
        {
            float intensity = ThrusterFiring.Intensity(RearLeft, Vector3.back, Vector3.forward, 0f);

            Assert.AreEqual(1f, intensity, 1e-4f);
        }

        [Test]
        public void NozzleBlowingBackward_StaysOffWhenPushingBackOrSideways()
        {
            Assert.AreEqual(0f, ThrusterFiring.Intensity(RearLeft, Vector3.back, Vector3.back, 0f));
            Assert.AreEqual(0f, ThrusterFiring.Intensity(RearLeft, Vector3.back, Vector3.right, 0f));
        }

        [Test]
        public void Intensity_FollowsTheThrottle()
        {
            float intensity = ThrusterFiring.Intensity(RearLeft, Vector3.back, Vector3.forward * 0.5f, 0f);

            Assert.AreEqual(0.5f, intensity, 1e-4f);
        }

        [Test]
        public void WeakSidePush_IsDropped()
        {
            Vector3 mostlySideways = new Vector3(1f, 0f, 0.05f);

            Assert.AreEqual(0f, ThrusterFiring.Intensity(RearLeft, Vector3.back, mostlySideways, 0f));
        }

        [Test]
        public void SideNozzles_FireByTheirLeverArmForTurns()
        {
            Vector3 frontLeft = new Vector3(-0.5f, 0f, 0.8f);
            Vector3 rearRight = new Vector3(0.5f, 0f, -0.8f);

            // Turning clockwise seen from above swings the nose to starboard: the front pushes right
            // (blowing left), the rear pushes left (blowing right).
            Assert.Greater(ThrusterFiring.Intensity(frontLeft, Vector3.left, Vector3.zero, 1f), 0.5f);
            Assert.Greater(ThrusterFiring.Intensity(rearRight, Vector3.right, Vector3.zero, 1f), 0.5f);
            Assert.AreEqual(0f, ThrusterFiring.Intensity(frontLeft, Vector3.left, Vector3.zero, -1f));
            Assert.AreEqual(0f, ThrusterFiring.Intensity(frontLeft, Vector3.right, Vector3.zero, 1f));
        }

        [Test]
        public void VerticalNozzle_NeverFires()
        {
            Assert.AreEqual(0f, ThrusterFiring.Intensity(RearLeft, Vector3.up, Vector3.forward, 1f));
        }
    }
}
