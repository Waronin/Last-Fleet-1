namespace LastFleet.Mines
{
    /// <summary>What a minelayer is doing.</summary>
    public enum MineLayingState
    {
        Inactive,

        /// <summary>Flying from drop point to drop point and dropping a mine at each.</summary>
        Laying,

        /// <summary>Magazine empty: flying back to its hangar to reload.</summary>
        Returning
    }

    /// <summary>Whether a minelayer can take an order for a mine field now, and why not.</summary>
    public enum MineOrderReadiness
    {
        Ready,
        NoMines,
        NoCrew
    }
}
