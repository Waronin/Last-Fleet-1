using UnityEngine;

namespace LastFleet.Hud
{
    /// <summary>
    /// Where the context menu goes beside its object, in panel coordinates (origin top left): right of the
    /// object, slightly raised; left of it when there is no room on the right; always inside the bounds.
    /// </summary>
    public static class ContextMenuPlacement
    {
        public const float GapPixels = 28f;
        public const float RaisePixels = 20f;

        /// <param name="anchor">The object's position on the panel.</param>
        /// <param name="menuSize">The menu's laid-out size.</param>
        /// <param name="bounds">The free area of the screen the menu must stay in.</param>
        /// <returns>The menu's top left corner.</returns>
        public static Vector2 Place(Vector2 anchor, Vector2 menuSize, Rect bounds)
        {
            float left = anchor.x + GapPixels;
            if (left + menuSize.x > bounds.xMax)
            {
                left = anchor.x - GapPixels - menuSize.x;
            }
            left = Mathf.Clamp(left, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - menuSize.x));
            float top = Mathf.Clamp(anchor.y - RaisePixels, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - menuSize.y));
            return new Vector2(left, top);
        }
    }
}
