using System.Collections.Generic;

namespace LastFleet.Hud
{
    /// <summary>
    /// Counts ships per zone for the zone strip: own capital ships and small ships apart ("1·7"), enemies as one
    /// number. Zones are keyed by their point of interest index in the current system.
    /// </summary>
    public sealed class ZoneShipTally
    {
        readonly Dictionary<int, Counts> _countsByZone = new Dictionary<int, Counts>();

        public void Clear()
        {
            _countsByZone.Clear();
        }

        public void AddOwn(int zoneIndex, bool isCapital)
        {
            Counts counts = CountsOf(zoneIndex);
            if (isCapital)
            {
                counts.Capital++;
            }
            else
            {
                counts.Small++;
            }
            _countsByZone[zoneIndex] = counts;
        }

        public void AddEnemy(int zoneIndex)
        {
            Counts counts = CountsOf(zoneIndex);
            counts.Enemies++;
            _countsByZone[zoneIndex] = counts;
        }

        public int EnemiesIn(int zoneIndex)
        {
            return CountsOf(zoneIndex).Enemies;
        }

        /// <summary>"1·7" with capital ships, "3" with small ships only, "" without own ships.</summary>
        public string OwnTextOf(int zoneIndex)
        {
            Counts counts = CountsOf(zoneIndex);
            if (counts.Capital == 0 && counts.Small == 0)
            {
                return string.Empty;
            }
            if (counts.Capital == 0)
            {
                return counts.Small.ToString();
            }
            return counts.Small == 0 ? counts.Capital.ToString() : counts.Capital + "·" + counts.Small;
        }

        Counts CountsOf(int zoneIndex)
        {
            return _countsByZone.TryGetValue(zoneIndex, out Counts counts) ? counts : default;
        }

        struct Counts
        {
            public int Capital;
            public int Small;
            public int Enemies;
        }
    }
}
