using System;

namespace LastFleet.Pursuit
{
    /// <summary>
    /// Whether a carrier wave brings a jump jammer: from the given fleet jump of the run on (the prologue's
    /// jump counts), exactly one, with the wave on the carrier's arrival, so it springs the trap together
    /// with the first fighters. A destroyed jammer is not replaced, or the carrier could pin the fleet down
    /// for good.
    /// </summary>
    public static class JammerWaveRules
    {
        /// <param name="waveNumber">1 for the wave on the carrier's arrival.</param>
        /// <param name="jumpsThisRun">Fleet jumps between systems since the run started.</param>
        public static int JammersToLaunch(int waveNumber, int jumpsThisRun, int firstJump)
        {
            if (waveNumber < 1 || jumpsThisRun < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(waveNumber), "Waves count from 1; jumps must not be negative.");
            }
            return waveNumber == 1 && jumpsThisRun >= firstJump ? 1 : 0;
        }
    }
}
