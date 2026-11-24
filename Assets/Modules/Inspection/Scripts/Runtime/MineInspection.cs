using System.Collections.Generic;
using LastFleet.Mines;
using LastFleet.Shared.Text;
using LastFleet.Ships;

namespace LastFleet.Inspection
{
    /// <summary>
    /// The minelayer part of the ship window: mines aboard and fields left, progress of the field
    /// being laid or the trip home to reload, and the button to place a field.
    /// </summary>
    public sealed class MineInspection
    {
        static readonly GameText LayFieldHint = GameText.Verbatim("B");

        readonly MineService _mines;
        readonly MineFieldTargetingInput _targeting;

        public MineInspection(MineService mines, MineFieldTargetingInput targeting)
        {
            _mines = mines;
            _targeting = targeting;
        }

        public void Describe(ShipAgent ship, List<GameText> lines)
        {
            if (!ship.TryGetComponent(out MineLayer layer))
            {
                return;
            }
            MineMagazine magazine = layer.Magazine;
            lines.Add(MineTexts.MagazineLine.Format(("count", magazine.Count), ("capacity", magazine.Capacity), ("fields", magazine.FieldsLeft)));
            if (layer.State == MineLayingState.Laying)
            {
                lines.Add(MineTexts.LayingLine.Format(("dropped", layer.DroppedInField), ("total", layer.FieldSize)));
            }
            else if (layer.State == MineLayingState.Returning)
            {
                lines.Add(MineTexts.ReturningLine.Format());
            }
        }

        public void CollectActions(IReadOnlyList<ShipAgent> ships, List<InspectionAction> actions)
        {
            MineOrderReadiness best = MineOrderReadiness.NoMines;
            bool hasLayer = false;
            foreach (ShipAgent ship in ships)
            {
                if (!ship.TryGetComponent(out MineLayer layer))
                {
                    continue;
                }
                hasLayer = true;
                MineOrderReadiness readiness = _mines.CheckOrder(layer);
                if (readiness == MineOrderReadiness.Ready)
                {
                    best = readiness;
                    break;
                }
                best = readiness;
            }
            if (!hasLayer)
            {
                return;
            }
            actions.Add(new InspectionAction(MineTexts.LayFieldAction, LayFieldHint, best == MineOrderReadiness.Ready,
                MineFieldTargetingInput.ReasonText(best), _targeting.BeginTargeting));
        }
    }
}
