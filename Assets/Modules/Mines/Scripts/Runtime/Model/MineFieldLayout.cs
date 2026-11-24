using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// Where the mines of a field go: one in the center and the rest evenly on a ring around it
    /// (a single mine goes to the center). The drop order starts at the ring point nearest the
    /// minelayer, goes once around the ring and ends in the center, so the layer never doubles back.
    /// </summary>
    public static class MineFieldLayout
    {
        /// <summary>Fills <paramref name="result"/> with the zone-local drop points in the order they are flown.</summary>
        public static void DropPoints(Vector3 center, int mineCount, float ringRadiusUnits, Vector3 layerPosition, List<Vector3> result)
        {
            if (mineCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(mineCount), "A field needs at least one mine.");
            }
            if (ringRadiusUnits <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(ringRadiusUnits), "The ring radius must be positive.");
            }

            result.Clear();
            center.y = 0f;
            int ringCount = mineCount - 1;
            if (ringCount > 0)
            {
                Vector3 toLayer = layerPosition - center;
                toLayer.y = 0f;
                // Start on the ring where the layer comes from, then go around.
                float startRadians = toLayer.sqrMagnitude > 1e-6f ? Mathf.Atan2(toLayer.z, toLayer.x) : 0f;
                float stepRadians = 2f * Mathf.PI / ringCount;
                for (int i = 0; i < ringCount; i++)
                {
                    float angle = startRadians + stepRadians * i;
                    result.Add(center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ringRadiusUnits);
                }
            }
            result.Add(center);
        }
    }
}
