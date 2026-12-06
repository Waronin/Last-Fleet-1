using System.Collections.Generic;

namespace LastFleet.Hud
{
    /// <summary>
    /// Which revealed zones of the current system the player has not looked at yet: a zone revealed while the
    /// player watches the system counts as new until it is viewed. Zones already revealed when the system is
    /// first seen (e.g. the arrival zone) are not new.
    /// </summary>
    public sealed class ZoneNewness
    {
        readonly HashSet<int> _known = new HashSet<int>();
        readonly HashSet<int> _new = new HashSet<int>();
        int _systemIndex = -1;
        bool _isFirstLook;

        /// <summary>Starts over when the system changes; the next zones seen are the ones already there.</summary>
        public void BeginSystem(int systemIndex)
        {
            if (systemIndex == _systemIndex)
            {
                return;
            }
            _systemIndex = systemIndex;
            _known.Clear();
            _new.Clear();
            _isFirstLook = true;
        }

        /// <summary>Takes a revealed zone; call for every revealed zone, then <see cref="EndLook"/>.</summary>
        public void SeeRevealed(int zoneIndex)
        {
            if (_known.Add(zoneIndex) && !_isFirstLook)
            {
                _new.Add(zoneIndex);
            }
        }

        public void EndLook()
        {
            _isFirstLook = false;
        }

        public void MarkViewed(int zoneIndex)
        {
            _new.Remove(zoneIndex);
        }

        public bool IsNew(int zoneIndex)
        {
            return _new.Contains(zoneIndex);
        }
    }
}
