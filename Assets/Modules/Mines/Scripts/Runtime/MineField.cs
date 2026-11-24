using System.Collections.Generic;
using LastFleet.Shared.Blockout;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// A field of mines in a zone: its mines and a faint ring showing the area they cover. The ring stays
    /// while at least one of its mines is left; <see cref="MineService"/> removes the field afterwards.
    /// </summary>
    public sealed class MineField : MonoBehaviour
    {
        const int RingSegments = 64;

        [SerializeField] LineRenderer _ring;

        readonly List<Mine> _mines = new List<Mine>();

        public int MineCount => _mines.Count;
        public MineFieldPlan Plan { get; private set; }

        public void Show(MineFieldPlan plan, float coverageRadiusUnits)
        {
            Plan = plan;
            if (_ring == null)
            {
                Debug.LogError("MineField needs its ring.", this);
                return;
            }
            BlockoutPrimitives.SetCircle(_ring, Vector3.zero, coverageRadiusUnits, RingSegments);
        }

        public void Add(Mine mine)
        {
            _mines.Add(mine);
        }

        public void Remove(Mine mine)
        {
            _mines.Remove(mine);
        }
    }
}
