using System.Collections.Generic;
using LastFleet.Ships;

namespace LastFleet.ShipControl
{
    /// <summary>
    /// A player's order to a docked ship is also a launch on purpose. While hangars hold their automatic
    /// launches (the fleet charges its jump), such an order would otherwise wait in the hangar; this sends
    /// the ship out anyway, as a last defense. Automatic orders, e.g. a harvester going back to work, stay held.
    /// </summary>
    public static class PlayerLaunches
    {
        /// <summary>Launches the docked ships among them that got orders but wait in a held hangar; returns how many.</summary>
        public static int LaunchHeldShipsWithOrders(IReadOnlyList<ShipAgent> ships)
        {
            int launched = 0;
            foreach (ShipAgent ship in ships)
            {
                // Unity's overloaded equality treats a destroyed ship as null.
                if (ship == null || !ship.IsDocked || ship.QueuedOrderCount == 0 || !ship.DockedIn.LaunchesHeld)
                {
                    continue;
                }
                ship.DockedIn.LaunchByPlayer(ship);
                launched++;
            }
            return launched;
        }
    }
}
