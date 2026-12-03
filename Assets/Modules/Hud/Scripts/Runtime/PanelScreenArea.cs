using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Converts a UI Toolkit element's bounds into the screen area <c>ShipCommandInput</c> expects (pixels,
    /// origin bottom left), so UI Toolkit panels block clicks the same way the IMGUI panels do.
    /// </summary>
    public static class PanelScreenArea
    {
        /// <summary>False while the element is not laid out on a panel yet.</summary>
        public static bool TryGet(VisualElement element, out Rect screenArea)
        {
            screenArea = default;
            if (element?.panel == null)
            {
                return false;
            }
            float panelHeight = element.panel.visualTree.layout.height;
            Rect bounds = element.worldBound;
            if (panelHeight <= 0f || float.IsNaN(bounds.width) || float.IsNaN(bounds.height))
            {
                return false;
            }
            // Panel units scale uniformly to the screen; the panel's origin is top left.
            float scale = Screen.height / panelHeight;
            screenArea = new Rect(bounds.x * scale, Screen.height - bounds.yMax * scale, bounds.width * scale, bounds.height * scale);
            return true;
        }
    }
}
