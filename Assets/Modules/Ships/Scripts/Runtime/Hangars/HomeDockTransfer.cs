using System;
using System.Collections.Generic;

namespace LastFleet.Ships
{
    /// <summary>What a home dock change would do, for a preview while the player drags a squad.</summary>
    public readonly struct HomeDockPlan
    {
        public HomeDockPlan(HomeDockRefusal refusal, int moving, int launching, int assigned, int capacity)
        {
            Refusal = refusal;
            Moving = moving;
            Launching = launching;
            Assigned = assigned;
            Capacity = capacity;
        }

        public HomeDockRefusal Refusal { get; }
        public bool IsPossible => Refusal == HomeDockRefusal.None;

        /// <summary>Ships that get the new home dock.</summary>
        public int Moving { get; }

        /// <summary>Of those, ships sitting in another hangar: they launch and fly over.</summary>
        public int Launching { get; }

        /// <summary>Ships already calling the target home.</summary>
        public int Assigned { get; }

        public int Capacity { get; }
    }

    /// <summary>
    /// Gives small ships a new home dock (Hud README: home dock reassignment). Ships outside keep their task, only their home
    /// changes, so they land and deliver there later. Ships sitting in another hangar launch and fly over.
    /// </summary>
    public static class HomeDockTransfer
    {
        public static HomeDockPlan Plan(IReadOnlyList<ShipAgent> ships, Hangar target, IReadOnlyList<ShipAgent> fleet)
        {
            if (ships == null || fleet == null)
            {
                throw new ArgumentNullException(ships == null ? nameof(ships) : nameof(fleet));
            }
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            int moving = 0;
            int launching = 0;
            bool jumpCharging = target.LaunchesHeld;
            foreach (ShipAgent ship in ships)
            {
                if (ship == null || ship.IsCapital || ship.HomeHangar == target)
                {
                    continue;
                }
                moving++;
                if (ship.IsDocked && ship.DockedIn != target)
                {
                    launching++;
                }
                // The fleet jump holds the launches of every jumping hangar while it charges.
                jumpCharging |= ship.HomeHangar != null && ship.HomeHangar.LaunchesHeld;
                jumpCharging |= ship.IsDocked && ship.DockedIn.LaunchesHeld;
            }

            int assigned = 0;
            foreach (ShipAgent ship in fleet)
            {
                if (ship != null && !ship.IsCapital && ship.HomeHangar == target)
                {
                    assigned++;
                }
            }

            HomeDockRefusal refusal = HomeDockRules.Check(moving, assigned, target.Capacity, jumpCharging);
            return new HomeDockPlan(refusal, moving, launching, assigned, target.Capacity);
        }

        /// <summary>Carries out the change if the plan allows it; returns the plan either way.</summary>
        public static HomeDockPlan Apply(IReadOnlyList<ShipAgent> ships, Hangar target, IReadOnlyList<ShipAgent> fleet)
        {
            HomeDockPlan plan = Plan(ships, target, fleet);
            if (!plan.IsPossible)
            {
                return plan;
            }
            foreach (ShipAgent ship in ships)
            {
                if (ship == null || ship.IsCapital || ship.HomeHangar == target)
                {
                    continue;
                }
                ship.SetHomeHangar(target);
                if (ship.IsDocked && ship.DockedIn != target)
                {
                    // An order makes a docked ship launch to carry it out.
                    ship.Order(ShipOrder.DockAt(target), false);
                }
            }
            return plan;
        }
    }
}
