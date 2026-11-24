using LastFleet.Shared.Text;

namespace LastFleet.Mines
{
    /// <summary>Texts of mines and minelayers in the string table "Mines".</summary>
    public static class MineTexts
    {
        const string Table = "Mines";

        public static readonly GameTextKey LayFieldAction = new GameTextKey(Table, "action.lay-field");

        public static readonly GameTextKey NoMines = new GameTextKey(Table, "reason.no-mines");
        public static readonly GameTextKey NoCrew = new GameTextKey(Table, "reason.no-crew");
        public static readonly GameTextKey NoViewedZone = new GameTextKey(Table, "reason.no-zone");

        /// <summary>{count}, {capacity}, {fields}</summary>
        public static readonly GameTextKey MagazineLine = new GameTextKey(Table, "line.magazine");

        /// <summary>{dropped}, {total}</summary>
        public static readonly GameTextKey LayingLine = new GameTextKey(Table, "line.laying");

        public static readonly GameTextKey ReturningLine = new GameTextKey(Table, "line.returning");

        public static readonly GameTextKey TargetingHint = new GameTextKey(Table, "feedback.targeting");
        public static readonly GameTextKey TargetingCancelled = new GameTextKey(Table, "feedback.targeting-cancelled");

        /// <summary>{ship}, {mines}</summary>
        public static readonly GameTextKey FieldOrdered = new GameTextKey(Table, "feedback.field-ordered");

        /// <summary>{ship}</summary>
        public static readonly GameTextKey FieldLaid = new GameTextKey(Table, "notice.field-laid");

        /// <summary>{ship}</summary>
        public static readonly GameTextKey ReturningToReload = new GameTextKey(Table, "notice.returning");

        /// <summary>{ship}, {mines}, {metal}</summary>
        public static readonly GameTextKey Reloaded = new GameTextKey(Table, "notice.reloaded");

        /// <summary>{ship}, {mines}, {metal}</summary>
        public static readonly GameTextKey ReloadShort = new GameTextKey(Table, "notice.reload-short");

        /// <summary>Completes "{ship} was destroyed by {cause}".</summary>
        public static readonly GameTextKey MineCause = new GameTextKey(Table, "cause.mine");
    }
}
