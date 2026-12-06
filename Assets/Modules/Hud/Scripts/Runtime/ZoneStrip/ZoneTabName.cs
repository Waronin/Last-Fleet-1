using LastFleet.Localization;
using LastFleet.Shared.Text;
using LastFleet.StarSystem;

namespace LastFleet.Hud
{
    /// <summary>
    /// The short name of a zone on its tab: without the system's name, which every zone of the system shares
    /// ("Oridra Minor Station 3" → "Station 3"). A planet or moon keeps only its numeral, so its kind goes in front.
    /// </summary>
    public static class ZoneTabName
    {
        public static string Of(PointOfInterest pointOfInterest, string systemName)
        {
            string shortName = WithoutSystem(pointOfInterest.Name, systemName);
            switch (pointOfInterest.Kind)
            {
                case PointOfInterestKind.Planet:
                    return GameTextResolver.Resolve(HudTexts.ZoneStripPlanet.Format(("name", GameText.Verbatim(shortName))));
                case PointOfInterestKind.Moon:
                    return GameTextResolver.Resolve(HudTexts.ZoneStripMoon.Format(("name", GameText.Verbatim(shortName))));
                default:
                    return shortName;
            }
        }

        /// <summary>The name without a leading system name; the whole name if it does not start with it.</summary>
        public static string WithoutSystem(string zoneName, string systemName)
        {
            if (string.IsNullOrEmpty(systemName) || zoneName.Length <= systemName.Length + 1 ||
                !zoneName.StartsWith(systemName + " ", System.StringComparison.Ordinal))
            {
                return zoneName;
            }
            return zoneName.Substring(systemName.Length + 1);
        }
    }
}
