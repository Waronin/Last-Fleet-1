using NUnit.Framework;
using UnityEngine;

namespace LastFleet.Hud.Tests
{
    public class ContextMenuPlacementTests
    {
        static readonly Rect Screen = new Rect(8f, 64f, 1264f, 648f);
        static readonly Vector2 MenuSize = new Vector2(260f, 200f);

        [Test]
        public void WithRoom_TheMenuSitsRightOfTheObject()
        {
            Vector2 corner = ContextMenuPlacement.Place(new Vector2(500f, 300f), MenuSize, Screen);

            Assert.AreEqual(500f + ContextMenuPlacement.GapPixels, corner.x);
            Assert.AreEqual(300f - ContextMenuPlacement.RaisePixels, corner.y);
        }

        [Test]
        public void NearTheRightEdge_TheMenuFlipsToTheLeft()
        {
            Vector2 corner = ContextMenuPlacement.Place(new Vector2(1150f, 300f), MenuSize, Screen);

            Assert.AreEqual(1150f - ContextMenuPlacement.GapPixels - MenuSize.x, corner.x);
        }

        [Test]
        public void NearTheTopOrBottom_TheMenuStaysInside()
        {
            Assert.AreEqual(Screen.yMin, ContextMenuPlacement.Place(new Vector2(500f, 20f), MenuSize, Screen).y);
            Assert.AreEqual(Screen.yMax - MenuSize.y, ContextMenuPlacement.Place(new Vector2(500f, 700f), MenuSize, Screen).y);
        }

        [Test]
        public void ATallerMenuThanTheScreen_StartsAtTheTop()
        {
            Vector2 corner = ContextMenuPlacement.Place(new Vector2(500f, 300f), new Vector2(260f, 900f), Screen);

            Assert.AreEqual(Screen.yMin, corner.y);
        }
    }
}
