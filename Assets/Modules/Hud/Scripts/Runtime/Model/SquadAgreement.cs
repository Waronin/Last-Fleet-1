using System.Collections.Generic;

namespace LastFleet.Hud
{
    /// <summary>What one ship of a squad is doing, as far as the roster compares squad members.</summary>
    public readonly struct SquadMemberState
    {
        public SquadMemberState(object place, int task, RosterAlertKind alert)
        {
            Place = place;
            Task = task;
            Alert = alert;
        }

        /// <summary>Where the ship is: its zone, or the hangar it sits in.</summary>
        public object Place { get; }

        /// <summary>What it does, as a comparable code (activity or mining state).</summary>
        public int Task { get; }

        public RosterAlertKind Alert { get; }
    }

    /// <summary>
    /// A squad shows as one roster row only while it acts as one: all ships in the same place, on the same
    /// task and without an alert. Otherwise it splits into single ships, so the roster names which ship is
    /// hit and where (designer decision 2026-12-03).
    /// </summary>
    public static class SquadAgreement
    {
        public static bool IsSplit(IReadOnlyList<SquadMemberState> members)
        {
            if (members.Count == 0)
            {
                return false;
            }
            SquadMemberState first = members[0];
            foreach (SquadMemberState member in members)
            {
                if (member.Alert != RosterAlertKind.None || !Equals(member.Place, first.Place) || member.Task != first.Task)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
