# HUD

Player HUD, being migrated from IMGUI to UI Toolkit. In UI Toolkit: the top bar (`HudTopBar`), the fleet
roster (`HudFleetRoster`), the context menu (`HudContextMenu`), the feed (`HudFeed`), the jump panel
(`HudJumpPanel`), the ship window of the selection (`HudSelectionPanel`), the quest panel (`HudQuestPanel`), the zone strip
(`HudZoneStrip`), the module window (`HudModuleWindow`), the dialogue window (`HudDialogueWindow`) and the end screen
(`HudRunEndWindow`). The one other IMGUI panel (prologue objective) belongs to its own module; the developer overlay
(`GenerationPreviewOverlay`) is hidden by default and shown with F1.

## Top bar (UI Toolkit, migration step 1)

`HudTopBar` with `UI/HudTopBar.uxml`, `UI/HudTopBar.uss` and the shared `UI/HudCommon.uss`. All UI Toolkit HUD
documents share `UI/HudPanelSettings.asset` (constant pixel size, like the IMGUI panels beside them).
`PanelScreenArea` reports a document's area to `ShipCommandInput.SetBlockedScreenArea`, so clicks on it do not
reach the ships.

- Time axis: elapsed share of the Pronin countdown, the remaining jump cooldown after "now" and a now marker
  (`PursuitTimeline`). After the arrival the axis disappears and the bar turns red with the time since arrival.
- Supplies as amounts (designer decision 2026-12-03: the real amounts, not countdowns); hovering shows the
  capacity and what the amount means:
  - People: total; hover: passengers, crew, room.
  - Water: fleet stock; hover: capacity and the minutes it lasts at the current population.
  - Fuel: fleet stock (not the capital ships' own tanks); hover: capacity and the full-range jumps the weakest
    capital ship can still pay from its own tank (`FleetJumpService.TryGetWeakestCapital`), because a ship
    that cannot pay stays behind.
  - Metal: fleet stock; hover: capacity.
- Gains: when people or a supply come in, a small green "+N" rises above the value and fades out (1.3 s,
  designer request 2026-12-03). Water, fuel and metal count what reaches the fleet's stores
  (`FleetSupplies.Stored`), so steady use does not shave the number; people count the change of the total.
  Gains within a second show as one number (`SupplyGainTracker`); drops show nothing.
- Module button: label and toggle come from `FleetModuleWindow`, whose own IMGUI button is switched off.
- Jump button: disabled with the remaining cooldown, opens the star map when ready, cancels a running charge.
  While charging, the status line shows only the remaining time; jamming and the ships left behind are in the
  jump panel.
- Open: a J shortcut for the jump (J is still the developer key "empty selected tanks").

## Fleet roster (UI Toolkit, migration step 2a)

`HudFleetRoster` with `UI/HudFleetRoster.uxml` and `.uss`, left below the top bar. It replaces the ship list of
the developer overlay, which now only shows developer details and sits to the right of the roster.

- Folders: one per capital ship, in fleet order (`RosterGroups`), never re-sorted. Members are the squads and
  single small ships whose home hangar belongs to that ship; small ships without a home dock get a folder of
  their own at the end.
- Rows show only deviations (`RosterAlert`): under attack (hit within the last 5 s, `RecentDamageLog`), hull
  below 50 %, tank below 30 %. Capital ships show a hull bar; squads show their size and, without an alert,
  what they do (a harvester's mining state while it mines, else its activity).
- Squads split only when they disagree (designer decision 2026-12-03, `SquadAgreement`): a squad is one row
  while all its ships are in the same place (zone or hangar), on the same task and without an alert. Otherwise
  the squad row becomes a header and each ship gets its own row with its alert or task, plus its zone when the
  ships are spread over zones. The header still selects the whole squad, a ship row only that ship. This
  answers which harvester is hit and where. `RosterShipStatus` holds these per-ship checks.
- Folders are closed by default; the caret opens them. A critical alert (attack, low hull) gives the folder a
  red frame and, while it is closed, shows only the affected ships (under their squad header).
- Click selects (Shift adds), double click raises `FocusRequested`, which the preview controller answers by
  showing the ship. The header counts small ships outside a hangar.

### Home dock by drag (migration step 2b)

`RosterDrag` lets the player drag a squad row (or any ship row of a split squad: the whole squad moves) onto
another capital ship's folder. The rules live in the Ships module (`HomeDockRules`, `HomeDockTransfer`).

- A home dock is a promise of a hangar slot (designer decision 2026-12-03): a capital ship takes a squad only
  while all small ships calling it home, the new ones included, fit its hangar. Before, the home dock was only
  a landing preference and could be overbooked; the starting fleet fits this rule.
- Ships outside keep their task and only get the new home (they land and deliver there from now on; an order
  already under way finishes as given). Ships in another hangar launch and fly over (`ShipOrder.DockAt`).
- Refused: no hangar (tanker), not enough room, and anything while the fleet charges its jump (the jump holds
  the hangars' launches). Dropping on the current home does nothing.
- While dragging, a label below the pointer names "squad → ship" and what the drop does or why it is refused;
  the folder gets a blue (possible) or red (refused) frame. The label keeps to the roster's column, because
  the IMGUI developer overlay to its right would draw over it. The result goes to the notice feed
  (`HudFleetRoster.Notice`). Rows are not rebuilt during a drag; the click that ends a drag does not select.
- Not yet: Escape to cancel a drag (releasing outside a folder cancels).

## Context menu (UI Toolkit, migration step 3)

`HudContextMenu` with `UI/HudContextMenu.uxml` and `.uss` replaces the target panel in the top right. A left
click on a deposit, a station or (on the system map) a point of interest opens it beside the object; it follows
the object while the camera moves and hides while the object is behind the camera (`ContextMenuPlacement`
keeps it right of the object, flips it left at the screen edge and keeps it below the top bar).

- Head: the target's title and, until the hover tooltip exists, all of its information lines (designer decision
  2026-12-03: nothing of the old panel is lost; the tooltip takes the lines over later and the head shrinks).
- Verbs: the target's `InspectionAction` list, in its order. Disabled verbs stay visible, greyed, with their
  reason. A verb's own shortcut shows on the right (e.g. double click for "view zone").
- The verb a right click would trigger with the current selection is highlighted and marked "right click"
  (`InspectionAction.IsRightClickCommand`, decided by `ContextCommandRules` in ShipControl, which mirrors the
  order of `ShipCommandInput`: deposit: harvesters mine, else scouts scan it while unscanned; station: scouts
  scan it while unscanned, else small ships dock).
- Closes after a verb, on Escape (before Escape leaves the zone or system map), on a click into empty space,
  on a mode switch and when the target is gone. Clicking another object opens its menu instead.
- Known limit: IMGUI panels (developer overlay, prologue objective) still draw above UI Toolkit, so they can cover
  the menu until they are migrated.
- Not yet: the hover tooltip; at most 5 verbs (a stranded, inhabited station can show 6).

## Target information architecture (approved 2026-12-03)

The player UI is being rebuilt from the approved wireframe v2
(https://claude.ai/artifact/1WVSFN9brKFhugGD95aPm9, boards: quiet phase, crisis, jump charge).
The graphic design is a later, separate step; the wireframe fixes only what is shown where.

Framework: the new player UI is built in UI Toolkit (UXML/USS), migrated panel by panel. Each IMGUI panel keeps
running until its replacement is in place; services, events and `InspectionAction` stay the source of data.
Order: top bar and zone strip, roster, context menu, feed, jump panel. The threat strip is dropped (designer
decision 2026-12-03, see Crisis below).

Rules against clutter:

1. State ≠ event: ongoing states stay at the affected object (roster row, world); only events go to the feed.
2. Show only deviations: a ship without problems is one row with a hull bar.
3. Panels appear only when needed (selection, threats, radio, jump, context menu).
4. Every fact lives in exactly one place, plus the world. Target: about 20 % screen coverage in the quiet phase.

Layout:

- Top bar: Pronin countdown, jump cooldown and the jump button on one time axis; supplies only as their
  consequence ("16 min" water, "2 jumps" fuel), exact amounts on hover. Late signals are not announced.
- Zone strip with one tab per zone (own ships, enemies), replacing the system list and minimap; the current
  objective is one line beside it.
- Fleet roster (left): capital ships are folders = home dock, collapsed by default; squads are their contents.
  The list never reorders itself. Problems give a folder a red frame and expand only the affected squads.
- Feed (right): events only (losses, new signals, successes), at most 3 visible; critical ones stay until handled.
- Selection (only with a selection): same ships aggregated, split where they differ; commands to the own
  ships live here, disabled ones name their reason. Built bottom right instead of bottom centre (designer
  decision 2026-12-03, see the selection panel).
- Targets: hovering shows a tooltip at the object. Left click opens a context menu at the object with the
  target verbs (mine, scan, explore, hail, search, dock, evacuate; at most 5, from the existing
  `InspectionAction` lists). Right click stays the smart command; its verb is marked in the menu. Disabled verbs
  stay visible, greyed, with their reason. The separate target panel goes away.
- Crisis: no threat strip (designer decision 2026-12-03: the player finds out how to deal with each enemy
  type; the HUD does not list what each one threatens). Attacks show at the affected ships (roster, world).
  Possible later: target lines in the world between attackers and the fleet ships they aim at. Compact radio
  panel (speaker, message, deadline, two answers); off-screen enemies as edge arrows.
- Jump charge: the jump panel is the only place for the jump (target, charge, jamming, "left behind" list with
  recall); the roster shows ✓ per capital ship and warns only when a tank runs low after the jump.

Home dock reassignment:

- Dragging a squad onto another capital ship makes it the squad's new home dock.
- A squad outside keeps its task; only the assignment changes. A squad in the hangar launches and flies over.
- A full dock refuses with a reason. Reassignment is blocked while the jump charges.

## Feed (UI Toolkit, migration step 4)

`HudFeed` with `UI/HudFeed.uxml` and `.uss`, top right below the top bar (timing in `FeedTimeline`). It replaces
the notice list of the developer overlay and the success toasts at the top centre.

- Every notice of the services reaches it through `GenerationPreviewController.ShowNotice`; small wins arrive as
  success entries with a green edge (designer decision 2026-12-03: one place for events, the toasts are gone).
  An event with both a notice and a success shows both entries.
- All entries weigh the same for now (designer decision 2026-12-03): at most 3, newest on top, each 6 s with a
  short fade in and out, on real time. A new entry pushes out the oldest, so the feed never lags behind.
- Plain entries only show; clicks pass through to the ships. An entry may carry one button (`HudFeed.Show(message,
  label, action)`); such an entry takes the pointer, blocks clicks behind it, holds the feed while the pointer
  rests on it and leaves the feed once the button is used.
- Revealed zones (designer decision 2026-12-03): if the player ordered the exploration from the system map and
  is still there when the zone is revealed, the view switches to the new zone at once. Otherwise (another view,
  e.g. Esc back to the fleet, or a zone revealed by something else) the view stays and the "zone revealed" entry
  gets "Ansehen", which shows the zone; after a jump to another system it says the zone lies elsewhere.
  `ScoutingService.ExplorationStarted` tells the run which zone was ordered.
- Not yet (wireframe): critical entries pinned until confirmed, warnings, and "go there" buttons for other
  events. The notices carry no severity or place yet; that needs a classification at each source.

Sources of success entries raise a `Success` event next to their `Notice` event; `SuccessFeedSources`
(GenerationPreview) connects them:
- People rescued: every time a ferry sets people down on a carrier (`FleetPopulation`), and survivors aboard a
  recovered stranded ship.
- New ship in the fleet: a recovered stranded ship (`StrandedShipRecovery`) or a recrewed abandoned ship (`CrewTransferService`).
- Water looks good: only after a low-water warning, once the water lasts at least 15 minutes again (`FleetWaterSupply`).
- Zone secured: the last enemy in a zone with fleet ships falls (`CombatService`).
- Finds secured: finds unloaded into the fleet (`RewardDelivery`).
- Deposit mined out: reported by the harvester whose extraction emptied it (`MiningCoordinator`).

## Jump panel (UI Toolkit, migration step 5)

`HudJumpPanel` with `UI/HudJumpPanel.uxml` and `.uss`, top centre below the top bar. It replaces the IMGUI jump
dialog (`FleetJumpDialog`, removed) and is the one place for the jump (designer decision 2026-12-03).

- Plan: on the galaxy map, the system selected by a click shows its plan: name, distance, the waiting quest
  step, each capital ship's cost and the jumps left after it, who cannot pay (red), and which small ships stay
  behind. If the jump cannot start (out of range, cooldown, prologue hold), the reason stands in the panel and
  "Springen" is disabled. The current system shows no panel.
- No confirmation dialog: "Springen", Enter or a double click start the charge at once; the panel already
  showed the plan. A refusal still reaches the feed through the service's notice.
- Charge: in every view the same panel shows the target, the progress, a jammer that holds the charge, and
  who stays behind if the jump fires now, grouped by squad as in the roster, with their zone or the hangar of
  a capital ship that cannot pay. "Alle zurückrufen" (also Ctrl+H) recalls exactly those ships; "Abbrechen"
  cancels the charge.
- The panel blocks world clicks behind it; galaxy clicks over HUD panels no longer select a system.
- The IMGUI developer overlay moves below the panel while it shows, because IMGUI draws above UI Toolkit.
- Not yet (wireframe): the roster's jump mode with ✓ per capital ship, and the J shortcut.

## Selection panel (UI Toolkit, migration step 6)

`HudSelectionPanel` with `UI/HudSelectionPanel.uxml` and `.uss`, bottom right as before (designer decision
2026-12-03: the bottom centre stays free for the dialogue window). It replaces the IMGUI ship
window (`InspectionPanel`, removed); the content still comes from `ShipSelectionInspection` (Inspection).

- Rows like the roster (designer decision 2026-12-03): selected ships of the same class, in the same place, on the
  same task and with the same alert share one row ("Jäger ×4 · Bereit · zone") with the lowest hull as bar
  (`SelectionGroups`). A ship that differs gets a row of its own. Docked ships name the hangar they sit in.
  A click on a row selects just its ships.
- One selected ship: its row plus "Details ▾", which unfolds every detail line of the old window (class, hull,
  shield, tank, crew, passengers, cargo, hangar, stores, …). The choice stays for the next single selection.
- Commands as buttons with their shortcut. A command that cannot run stays grey; hovering it names the reason in
  one line below the buttons (designer decision 2026-12-03), since UI Toolkit shows no tooltips at runtime.
- Feedback of a command (e.g. "squad formed") now reaches the feed; the IMGUI window dropped it.
- The panel blocks world clicks behind it.
- Not yet (wireframe): aggregated key values per row (tank min., cargo) and the control group shortcut in the head.
- Its height is capped at 50 % of the screen (was 60 %), so it never reaches the quest panel above it.

## Quest panel (UI Toolkit, migration step 7)

`HudQuestPanel` with `UI/HudQuestPanel.uxml` and `.uss`, on the right below the room the feed keeps (top 246 px).
It replaces the IMGUI quest log at the bottom centre (`QuestLogPanel`, removed). Designer decisions 2026-12-06:

- One button per quest chain with its name and step ("Meltdown 1/5"); everything else is in the quest window.
  A finished chain keeps its button with a green check (drawn from borders, no font glyph), a failed one a red ×.
  A chain that wins the run ends the run, so its check is rarely seen.
- A click opens the quest window to the left of the buttons: step and title, objective, system ("in this system"
  or its name), marked zone and the live status (e.g. a countdown). The open button is highlighted; another button
  switches the window, the same button, its × or Escape close it (Escape after the context menu).
- A button lights up for 1.5 s when its chain moves on: new chain, next step, retry, finished or failed
  (`QuestProgressWatcher`).
- Accepted station deliveries share one more button ("Lieferaufträge", with their count) whose window lists them.
- Not modal: the game keeps running. Buttons and window block world clicks behind them, the gaps between do not.
- Not yet: pinning the window open across runs. The wireframe's objective line beside the zone strip is left out:
  the quest buttons show name and step, the window the rest.

## Zone strip (UI Toolkit, migration step 8)

`HudZoneStrip` with `UI/HudZoneStrip.uxml` and `.uss`, directly below the top bar (top 64 px, full width), on the
system map and in a zone; hidden on the galaxy map. Roster, feed, jump panel (top 100 px) and quest panel
(top 246 px) moved down to make room. Designer decisions 2026-12-06:

- Only revealed zones get a tab, in the system's order, so the strip never reorders itself. Unexplored zones are
  still chosen on the system map. The tab names drop the system's name ("Station 3"); planets and moons get their
  kind in front ("Mond II-a"), since their name is only a numeral (`ZoneTabName`).
- Own ships in blue as "capital · small" ("1·7"; one number if only one kind is there), enemies as a red number
  with a red frame (`ZoneShipTally`). Docked ships count where their carrier is.
- A magenta ◆ marks a zone a quest step points to. A zone revealed while the player is in the system shows "neu"
  until it is viewed; zones already revealed on arrival do not (`ZoneNewness`).
- The viewed zone is highlighted; a click on a tab views that zone (`ZoneChosen`, answered by the preview
  controller). Tab / Shift+Tab still cycle the revealed zones.
- The strip replaces the zone list of the developer overlay for players. The overlay (seeds, zone contents, ship
  states, developer keys) stays for development: hidden by default, F1 shows or hides it.
- Not yet: a minimap, and scrolling when more tabs are revealed than fit in one row (they are cut off on the right).

## Module window (UI Toolkit, migration step 9)

`HudModuleWindow` with `UI/HudModuleWindow.uxml` and `.uss`, centred in the upper screen as the IMGUI window was. It
replaces `FleetModuleWindow` (FleetModules, removed); the rules stay in `FleetModuleService` (FleetModules README).

- The top bar's module button (slots in use, waiting modules; it stands out while one waits) or U opens it; U,
  Escape (after the context menu) or its × close it. The preview controller routes U and Escape. A new run closes it.
- Slots: installed modules with name and effect, free slots in grey. Below, the offer of the waiting module with
  "Einbauen" per module and "Modul verwerfen".
- With full slots, "Ersetzen" asks which installed module to replace (one button per module, "Zurück" to cancel).
- Not modal: the game keeps running; the window blocks world clicks behind it. Its old "Schließen" button is
  dropped for the × of the other HUD windows.

## Dialogue window (UI Toolkit, migration step 10)

`HudDialogueWindow` with `UI/HudDialogueWindow.uxml` and `.uss`, bottom centre. It replaces `DialogueWindow`
(Dialogue, removed); conversations, their queue and deadlines stay in `DialogueService` (Quests README). Designer
decisions 2026-12-06:

- Bottom centre as before, but down at the screen edge (16 px, like the selection panel). The wireframe's compact
  radio panel above the roster (note 8) was not taken: the list stays as it is, and the centre stays covered
  while a conversation is open.
- The full line always shows; there is no short version to unfold, since nodes have only one text.
- Head: speaker, and "+n" for conversations waiting behind this one (replaces the line "Weitere Funksprüche").
- A node with a deadline shows a shrinking bar and "Noch n s, dann: …"; the answer the deadline takes has a blue
  frame.
- Answers are buttons only (the number keys select control groups); a node without answers has "Weiter" or
  "Schließen". The game keeps running; only clicks on the window are kept from the ships.

## End screen (UI Toolkit, migration step 11)

`HudRunEndWindow` with `UI/HudRunEndWindow.uxml` and `.uss`; `RunEndScreenText` resolves a report's texts once when
the screen opens. It replaces `RunEndWindow` (RunEnd, removed) with the same presentation (RunEnd README:
decisions); `RunEndFlow` (GenerationPreview) still owns the run, saves the history, pauses the game and starts
the next run.

- A dark veil over the whole screen takes every click; its document sorts above all other HUD documents
  (sorting order 100), so the roster, panels and context menu stay behind it.
- Golden title, frame and total for a victory, red for a defeat. Lines keep their place from the start and
  appear one after another; the total counts up; a click anywhere skips. Points in green; the change since the
  last run in green when better, red when worse, grey when unchanged (`RunLineTone`).
- Best total, the latest runs (this one highlighted) and "Neuer Lauf" appear once the build-up is done; the
  button does nothing before that. On a small screen the box scrolls.
