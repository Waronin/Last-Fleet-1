namespace LastFleet.Hud
{
    /// <summary>Why a roster row stands out; ordered from harmless to most urgent.</summary>
    public enum RosterAlertKind
    {
        None,
        LowTank,
        LowHull,
        UnderAttack
    }

    /// <summary>
    /// The roster shows only deviations (README: rules against clutter): a ship or squad without an alert is
    /// a plain row. Critical alerts (attack, low hull) give the folder a red frame and open it.
    /// </summary>
    public readonly struct RosterAlert
    {
        public const float LowHullFraction = 0.5f;
        public const float LowTankFraction = 0.3f;

        RosterAlert(RosterAlertKind kind, float fraction)
        {
            Kind = kind;
            Fraction = fraction;
        }

        public RosterAlertKind Kind { get; }

        /// <summary>The hull or tank share the alert is about; 0 for an attack.</summary>
        public float Fraction { get; }

        public bool IsCritical => Kind == RosterAlertKind.LowHull || Kind == RosterAlertKind.UnderAttack;

        /// <summary>The most urgent alert for the lowest hull and tank shares of a ship or squad.</summary>
        public static RosterAlert Of(float hullFraction, float tankFraction, bool underAttack)
        {
            if (underAttack)
            {
                return new RosterAlert(RosterAlertKind.UnderAttack, 0f);
            }
            if (hullFraction < LowHullFraction)
            {
                return new RosterAlert(RosterAlertKind.LowHull, hullFraction);
            }
            if (tankFraction < LowTankFraction)
            {
                return new RosterAlert(RosterAlertKind.LowTank, tankFraction);
            }
            return default;
        }

        /// <summary>The more urgent of two alerts, e.g. a folder's own and its squads'.</summary>
        public static RosterAlert MoreUrgent(RosterAlert first, RosterAlert second)
        {
            return second.Kind > first.Kind ? second : first;
        }
    }
}
