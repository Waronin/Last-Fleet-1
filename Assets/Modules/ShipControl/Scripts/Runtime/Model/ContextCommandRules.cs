using System;
using System.Collections.Generic;
using LastFleet.Exploration;
using LastFleet.Mining;
using LastFleet.Ships;
using LastFleet.Zones;

namespace LastFleet.ShipControl
{
    /// <summary>What a right click on a target makes the selected ships do.</summary>
    public enum ContextCommand
    {
        /// <summary>Nothing is selected.</summary>
        None,
        Move,
        Mine,
        Scan,
        Dock
    }

    /// <summary>
    /// Which command a right click on a deposit or station gives the current selection, so the context menu
    /// can mark that verb. Mirrors the order in <see cref="ShipCommandInput"/>: on a deposit harvesters mine,
    /// else scouts scan it while it is unscanned; on a station scouts scan it while it is unscanned, else
    /// small ships dock; otherwise the ships move there.
    /// </summary>
    public static class ContextCommandRules
    {
        public static ContextCommand ForDeposit(bool anySelected, bool anyHarvester, bool anyScout, bool isScanned)
        {
            if (!anySelected)
            {
                return ContextCommand.None;
            }
            if (anyHarvester)
            {
                return ContextCommand.Mine;
            }
            return anyScout && !isScanned ? ContextCommand.Scan : ContextCommand.Move;
        }

        public static ContextCommand ForStation(bool anySelected, bool anySmallShip, bool anyScout, bool isScanned)
        {
            if (!anySelected)
            {
                return ContextCommand.None;
            }
            if (anyScout && !isScanned)
            {
                return ContextCommand.Scan;
            }
            return anySmallShip ? ContextCommand.Dock : ContextCommand.Move;
        }

        public static ContextCommand ForDeposit(IReadOnlyList<ShipAgent> selection, IScanTarget deposit)
        {
            SelectionTraits traits = SelectionTraits.Of(selection);
            return ForDeposit(traits.AnySelected, traits.AnyHarvester, traits.AnyScout, Require(deposit).IsScanned);
        }

        public static ContextCommand ForStation(IReadOnlyList<ShipAgent> selection, IScanTarget station)
        {
            SelectionTraits traits = SelectionTraits.Of(selection);
            return ForStation(traits.AnySelected, traits.AnySmallShip, traits.AnyScout, Require(station).IsScanned);
        }

        static IScanTarget Require(IScanTarget target)
        {
            return target ?? throw new ArgumentNullException(nameof(target));
        }

        readonly struct SelectionTraits
        {
            SelectionTraits(bool anySelected, bool anyHarvester, bool anyScout, bool anySmallShip)
            {
                AnySelected = anySelected;
                AnyHarvester = anyHarvester;
                AnyScout = anyScout;
                AnySmallShip = anySmallShip;
            }

            public bool AnySelected { get; }
            public bool AnyHarvester { get; }
            public bool AnyScout { get; }
            public bool AnySmallShip { get; }

            public static SelectionTraits Of(IReadOnlyList<ShipAgent> selection)
            {
                bool anySelected = false;
                bool anyHarvester = false;
                bool anyScout = false;
                bool anySmallShip = false;
                if (selection != null)
                {
                    foreach (ShipAgent ship in selection)
                    {
                        if (ship == null)
                        {
                            continue;
                        }
                        anySelected = true;
                        anyHarvester |= ship.TryGetComponent(out HarvesterMining _);
                        anyScout |= ship.TryGetComponent(out ShipScanner scanner) && scanner.IsScout;
                        anySmallShip |= !ship.IsCapital;
                    }
                }
                return new SelectionTraits(anySelected, anyHarvester, anyScout, anySmallShip);
            }
        }
    }
}
