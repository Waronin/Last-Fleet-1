using LastFleet.Shared.Text;

namespace LastFleet.Hud
{
    /// <summary>HUD texts in the string table "Hud". Times are preformatted as "m:ss".</summary>
    public static class HudTexts
    {
        const string Table = "Hud";

        public static readonly GameTextKey PursuitLabel = new GameTextKey(Table, "top-bar.pursuit-label");

        public static readonly GameTextKey PursuitArrived = new GameTextKey(Table, "top-bar.pursuit-arrived");

        /// <summary>{remaining}</summary>
        public static readonly GameTextKey JumpCoolingDown = new GameTextKey(Table, "top-bar.jump-cooling-down");

        public static readonly GameTextKey JumpReady = new GameTextKey(Table, "top-bar.jump-ready");

        /// <summary>{remaining}</summary>
        public static readonly GameTextKey JumpCharging = new GameTextKey(Table, "top-bar.jump-charging");


        /// <summary>{count} with the language's thousands separator</summary>
        public static readonly GameTextKey Count = new GameTextKey(Table, "top-bar.count");

        public static readonly GameTextKey PeopleLabel = new GameTextKey(Table, "top-bar.people");
        public static readonly GameTextKey WaterLabel = new GameTextKey(Table, "top-bar.water");
        public static readonly GameTextKey FuelLabel = new GameTextKey(Table, "top-bar.fuel");
        public static readonly GameTextKey MetalLabel = new GameTextKey(Table, "top-bar.metal");

        /// <summary>{minutes}</summary>
        public static readonly GameTextKey WaterMinutes = new GameTextKey(Table, "top-bar.water-minutes");

        public static readonly GameTextKey WaterStable = new GameTextKey(Table, "top-bar.water-stable");

        /// <summary>{passengers}, {crew}, {capacity}</summary>
        public static readonly GameTextKey PeopleDetail = new GameTextKey(Table, "top-bar.people-detail");

        /// <summary>{amount}, {capacity}</summary>
        public static readonly GameTextKey StockDetail = new GameTextKey(Table, "top-bar.stock-detail");

        /// <summary>{ship}, {jumps}: the capital ship that limits the jumps and its full-range jumps left</summary>
        public static readonly GameTextKey FuelDetail = new GameTextKey(Table, "top-bar.fuel-detail");

        public static readonly GameTextKey RosterTitle = new GameTextKey(Table, "roster.title");

        /// <summary>{count}: small ships in space, not in a hangar</summary>
        public static readonly GameTextKey RosterOutside = new GameTextKey(Table, "roster.outside");

        /// <summary>{count}: ships in the squad</summary>
        public static readonly GameTextKey RosterSquadSize = new GameTextKey(Table, "roster.squad-size");

        public static readonly GameTextKey RosterNoHome = new GameTextKey(Table, "roster.no-home");
        public static readonly GameTextKey RosterUnderAttack = new GameTextKey(Table, "roster.under-attack");

        /// <summary>{percent}</summary>
        public static readonly GameTextKey RosterLowHull = new GameTextKey(Table, "roster.low-hull");

        /// <summary>{percent}</summary>
        public static readonly GameTextKey RosterLowTank = new GameTextKey(Table, "roster.low-tank");

        /// <summary>{squad}, {carrier} - first line while a squad is dragged over a capital ship.</summary>
        public static readonly GameTextKey RosterDockTarget = new GameTextKey(Table, "roster.dock-target");

        public static readonly GameTextKey RosterDockHint = new GameTextKey(Table, "roster.dock-hint");

        public static readonly GameTextKey RosterDockKeepsTask = new GameTextKey(Table, "roster.dock-keeps-task");

        /// <summary>{count} - ships that launch from their current hangar and fly over.</summary>
        public static readonly GameTextKey RosterDockLaunches = new GameTextKey(Table, "roster.dock-launches");

        public static readonly GameTextKey RosterDockAlreadyHome = new GameTextKey(Table, "roster.dock-already-home");

        public static readonly GameTextKey RosterDockNoHangar = new GameTextKey(Table, "roster.dock-no-hangar");

        public static readonly GameTextKey RosterDockJumpCharging = new GameTextKey(Table, "roster.dock-jump-charging");

        /// <summary>{free}, {needed}</summary>
        public static readonly GameTextKey RosterDockNoRoom = new GameTextKey(Table, "roster.dock-no-room");

        /// <summary>{squad}, {carrier}</summary>
        public static readonly GameTextKey RosterDockChanged = new GameTextKey(Table, "roster.dock-changed");

        /// <summary>{squad}, {carrier}, {reason}</summary>
        public static readonly GameTextKey RosterDockRefused = new GameTextKey(Table, "roster.dock-refused");

        public static readonly GameTextKey JumpPanelPlanCaption = new GameTextKey(Table, "jump-panel.plan-caption");

        public static readonly GameTextKey JumpPanelChargingCaption = new GameTextKey(Table, "jump-panel.charging-caption");

        /// <summary>{distance} in light years</summary>
        public static readonly GameTextKey JumpPanelDistance = new GameTextKey(Table, "jump-panel.distance");

        /// <summary>{elapsed}, {total} in whole seconds</summary>
        public static readonly GameTextKey JumpPanelProgress = new GameTextKey(Table, "jump-panel.progress");

        public static readonly GameTextKey JumpPanelLeftBehindHeader = new GameTextKey(Table, "jump-panel.left-behind-header");

        /// <summary>{count} ships of one squad that stay behind</summary>
        public static readonly GameTextKey JumpPanelShipCount = new GameTextKey(Table, "jump-panel.ship-count");

        /// <summary>{carrier}: where a docked ship is</summary>
        public static readonly GameTextKey InHangarOf = new GameTextKey(Table, "ship.in-hangar-of");

        public static readonly GameTextKey JumpPanelAllCanPay = new GameTextKey(Table, "jump-panel.all-can-pay");

        public static readonly GameTextKey JumpPanelRecallAll = new GameTextKey(Table, "jump-panel.recall-all");

        public static readonly GameTextKey SelectionDetails = new GameTextKey(Table, "selection.details");

        /// <summary>{step}, {count}, {title}: the current step in the quest window</summary>
        public static readonly GameTextKey QuestDetailStep = new GameTextKey(Table, "quests.detail-step");

        /// <summary>Button and window title of the accepted station deliveries</summary>
        public static readonly GameTextKey QuestRequests = new GameTextKey(Table, "quests.requests");

        /// <summary>{name}: a planet on its zone tab, e.g. "Planet IV"</summary>
        public static readonly GameTextKey ZoneStripPlanet = new GameTextKey(Table, "zone-strip.planet");

        /// <summary>{name}: a moon on its zone tab, e.g. "Mond IV-a"</summary>
        public static readonly GameTextKey ZoneStripMoon = new GameTextKey(Table, "zone-strip.moon");

        /// <summary>A revealed zone not viewed yet</summary>
        public static readonly GameTextKey ZoneStripNew = new GameTextKey(Table, "zone-strip.new");

        public static readonly GameTextKey JumpButton = new GameTextKey(Table, "top-bar.jump-button");

        /// <summary>{remaining}</summary>
        public static readonly GameTextKey JumpButtonCoolingDown = new GameTextKey(Table, "top-bar.jump-button-cooling-down");
    }
}
