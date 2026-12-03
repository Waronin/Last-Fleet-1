using System;

namespace LastFleet.Ships
{
    /// <summary>Why a capital ship does not become the new home dock of some small ships.</summary>
    public enum HomeDockRefusal
    {
        None,

        /// <summary>The ships already call it home.</summary>
        AlreadyHome,

        /// <summary>The fleet charges its jump; nobody changes docks now.</summary>
        JumpCharging,

        /// <summary>Its hangar cannot take all the ships that would call it home.</summary>
        NotEnoughRoom
    }

    /// <summary>
    /// Rules for giving small ships a new home dock (designer decisions 2026-12-03): a home dock is a promise
    /// of a hangar slot, so a capital ship takes new ships only while every ship calling it home still fits
    /// its hangar. No dock changes while the fleet charges its jump.
    /// </summary>
    public static class HomeDockRules
    {
        /// <param name="movingShips">Ships that would get the new home dock and do not have it yet.</param>
        /// <param name="alreadyAssigned">Ships that already call the target home.</param>
        /// <param name="hangarCapacity">Slots of the target's hangar.</param>
        public static HomeDockRefusal Check(int movingShips, int alreadyAssigned, int hangarCapacity, bool jumpCharging)
        {
            if (movingShips < 0 || alreadyAssigned < 0 || hangarCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(movingShips), "Ship counts and capacity must not be negative.");
            }
            if (movingShips == 0)
            {
                return HomeDockRefusal.AlreadyHome;
            }
            if (jumpCharging)
            {
                return HomeDockRefusal.JumpCharging;
            }
            return alreadyAssigned + movingShips > hangarCapacity ? HomeDockRefusal.NotEnoughRoom : HomeDockRefusal.None;
        }
    }
}
