using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// One ordered mine field: its zone, its center and how many mines it gets. The mines dropped for
    /// it share one <see cref="MineField"/>, which <see cref="MineService"/> creates with the first mine.
    /// </summary>
    public sealed class MineFieldPlan
    {
        public MineFieldPlan(ZoneView zone, Vector3 centerLocal, int size)
        {
            Zone = zone;
            CenterLocal = centerLocal;
            Size = size;
        }

        public ZoneView Zone { get; }
        public Vector3 CenterLocal { get; }
        public int Size { get; }

        /// <summary>The field in the zone, once its first mine is dropped.</summary>
        public MineField Field { get; set; }
    }
}
