using System;

namespace LastFleet.Pursuit
{
    /// <summary>
    /// How many bombers a carrier wave brings: none before the given fleet jump of the run (the prologue's
    /// jump counts), none with the first waves, then a few per wave up to a limit of living bombers. The
    /// first wave of fighters ties the fleet's fighters down; the bombers that come after ask whether
    /// they stay in that fight or go for the bombers.
    /// </summary>
    public static class BomberWaveRules
    {
        /// <param name="waveNumber">1 for the wave on the carrier's arrival.</param>
        /// <param name="jumpsThisRun">Fleet jumps between systems since the run started.</param>
        public static int BombersToLaunch(int waveNumber, int jumpsThisRun, int livingBombers, int firstJump, int firstWave,
            int bombersPerWave, int maximumBombers)
        {
            if (waveNumber < 1 || jumpsThisRun < 0 || livingBombers < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(waveNumber), "Waves count from 1; jumps and living bombers must not be negative.");
            }
            if (jumpsThisRun < firstJump || waveNumber < firstWave)
            {
                return 0;
            }
            return Math.Max(0, Math.Min(bombersPerWave, maximumBombers - livingBombers));
        }
    }
}
