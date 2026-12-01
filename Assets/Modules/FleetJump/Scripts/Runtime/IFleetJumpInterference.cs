using LastFleet.Shared.Text;

namespace LastFleet.FleetJump
{
    /// <summary>
    /// Something that keeps the fleet's large jump from charging, e.g. a Pronin jump jammer near one of the
    /// capital ships. While any registered interference holds, a running charge waits and picks up where it
    /// stopped once the interference is gone. It registers with <see cref="FleetJumpService.RegisterInterference"/>.
    /// </summary>
    public interface IFleetJumpInterference
    {
        /// <summary>Whether it interferes right now; the name says who, e.g. "Pronin Jammer 1".</summary>
        bool TryGetInterference(out GameText source);
    }
}
