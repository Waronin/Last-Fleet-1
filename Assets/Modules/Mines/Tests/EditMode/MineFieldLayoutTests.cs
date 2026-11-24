using System.Collections.Generic;
using LastFleet.Mines;
using NUnit.Framework;
using UnityEngine;

namespace LastFleet.Mines.Tests
{
    public class MineFieldLayoutTests
    {
        [Test]
        public void EightMines_AreSevenOnTheRingAndOneInTheCenter()
        {
            List<Vector3> points = new List<Vector3>();
            Vector3 center = new Vector3(100f, 0f, 50f);

            MineFieldLayout.DropPoints(center, 8, 40f, Vector3.zero, points);

            Assert.AreEqual(8, points.Count);
            for (int i = 0; i < 7; i++)
            {
                Assert.AreEqual(40f, Vector3.Distance(points[i], center), 1e-3f);
            }
            Assert.AreEqual(center, points[7]);
        }

        [Test]
        public void FirstDrop_IsTheRingPointFacingTheLayer()
        {
            List<Vector3> points = new List<Vector3>();
            Vector3 center = new Vector3(100f, 0f, 0f);

            MineFieldLayout.DropPoints(center, 8, 40f, Vector3.zero, points);

            Assert.AreEqual(60f, points[0].x, 1e-3f);
            Assert.AreEqual(0f, points[0].z, 1e-3f);
        }

        [Test]
        public void NeighbouringRingPoints_AreEvenlySpaced()
        {
            List<Vector3> points = new List<Vector3>();

            MineFieldLayout.DropPoints(Vector3.zero, 8, 40f, Vector3.right, points);

            float spacing = Vector3.Distance(points[0], points[1]);
            for (int i = 1; i < 6; i++)
            {
                Assert.AreEqual(spacing, Vector3.Distance(points[i], points[i + 1]), 1e-3f);
            }
        }

        [Test]
        public void SingleMine_GoesToTheCenter()
        {
            List<Vector3> points = new List<Vector3>();

            MineFieldLayout.DropPoints(new Vector3(5f, 0f, 5f), 1, 40f, Vector3.zero, points);

            Assert.AreEqual(1, points.Count);
            Assert.AreEqual(new Vector3(5f, 0f, 5f), points[0]);
        }
    }
}
