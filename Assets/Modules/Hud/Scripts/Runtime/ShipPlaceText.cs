using LastFleet.Localization;
using LastFleet.Ships;

namespace LastFleet.Hud
{
    /// <summary>Where a ship is, for HUD rows: the hangar it sits in, or its zone.</summary>
    public static class ShipPlaceText
    {
        public static string Of(ShipAgent ship)
        {
            if (ship.IsDocked)
            {
                return GameTextResolver.Resolve(HudTexts.InHangarOf.Format(("carrier", ship.DockedIn.Carrier.DisplayName)));
            }
            return ship.Zone != null ? ship.Zone.Record.PointOfInterest.Name : string.Empty;
        }
    }
}
