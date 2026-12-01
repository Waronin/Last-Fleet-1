# Bombers

Working notes for the Pronin bomber and its plasma torpedoes: the decisions behind them, how they are built
and what is still open. Add to the notes when bombers change or are tested.

GDD references: *Der Feind*, *Kampf*, *Kapitalschiffe*.

## Why a bomber

The second Pronin small warship next to the fighter, and the first of the enemy types that come in step by
step during a run. Agreed with the designer on 2026-12-01 after a design discussion; the main points:

- **A new question, not more damage.** Pronin fighters hunt small ships, so the fleet's economy; the answer is
  escorting. The bomber goes for the capital ships, so for the people on board; the answer is intercepting it,
  and the cruiser's point defense.
- **Readable and threatening.** It flies straight at a capital ship and stops short of it. The player sees
  which ship it is going for; the slow violet torpedo shows the shot coming.
- **A real trade-off.** It comes after the first fighter wave: the fleet's fighters either stay in that fight
  or break off for the bomber. Mines catch its slow, straight approach; the EMP holds its charge.
- **It punishes staying.** Bombers only come with the carrier, and only from its second wave on.

Rejected or postponed on the way: a bomber that also fires at small ships in range (less readable), a
torpedo that cannot be shot down (the player could do nothing once it flies). Kept for later enemy types:
plasma clouds that deny an area ("no escape"), passive jump-drive jammers that must be destroyed before the
fleet can jump (needs a way out, so a run cannot lock up when no fighter is left), and a plasma cutter that
latches onto a capital ship's hull.

## Decisions

Change them only on purpose.

| Topic | Decision |
| --- | --- |
| Targets | **Only the fleet's capital ships**, the nearest by travel. Never small ships, never stranded hulks. It keeps its target until that ship is gone or lands. |
| Approach | Straight at the target, across zones if needed; it holds **150 units** short of it, on the side it comes from. With cover in the way it moves around the target in 40° steps until it has a free line of fire. |
| Guns | **None.** It cannot defend itself against fighters. |
| Torpedo | **200 hull damage**, guided (40 units/s, 90°/s), **12 hit points**, lifetime 20 s. Fired only within **200 units** and with a free line of fire. It goes off on rocks, wrecks, stations and other capital ships in its way and fizzles when its target lands, leaves the zone or is gone. |
| Rate of fire | **7–12 s** from launch to launch, rolled anew for every shot so several bombers do not fire in step; the last **2 s** are a visible charge. Losing the target breaks the charge off. |
| Point defense | **Only the cruiser's turrets** shoot torpedoes down, and they take torpedoes in range **before any ship**, the focus target included. Fighters never fire at torpedoes. The only exception to "no target priorities for capital ships" (see the Combat README). |
| Waves | From the **2nd fleet jump** of the run on (the prologue's jump counts), **1 bomber** with every carrier wave **from the second on** (60 s after the carrier's arrival), at most **2 living** bombers. Notice "{carrier} is launching a bomber against our capital ships!". |
| Values | Hull 150, shield 80 (5/s after 5 s), top speed 35, acceleration 10, turn rate 90°/s, tank 200, one 50-metal wreck. |

## How it is built

| Piece | Role |
| --- | --- |
| `TorpedoLauncherCycle` (Model) | Reload, charge and launch; random interval per shot. |
| `TorpedoGuidance` (Model) | Turns a heading towards the target by at most the turn rate. |
| `BomberApproach` (Model) | Hold point short of the target, when to set a new course, the flank step around cover. |
| `BomberAttack` | On the bomber: picks the target (`CombatService.FindNearestFleetCapitalShip`), flies to the hold point, charges (the nose glow swells) and launches torpedoes. `ICombatParticipant`, so the combat service hands itself over. |
| `PlasmaTorpedo` | The torpedo in its zone: steers, checks obstacles (`CombatService.IsLineBlocked`), hits through `CombatService.DealHit` with the cause "fire from Pronin Bomber N". `IInterceptable`, so point defense can find and hit it. |
| `ShipWeapons._pointDefense` (Combat) | Weapons marked as point defense fire at the nearest hostile `IInterceptable` in range first; `FiredAtInterceptable` lets `ProjectileShotView` draw the tracers. |
| `BomberWaveRules` (Pursuit) | How many bombers a carrier wave brings; `ProninAttack` launches them behind the fighters. `PursuitClock.JumpsThisRun` carries the jump count. |
| `BomberPrefabBuilder` (Ships/Editor) | Blockout prefabs in `Bombers/Prefabs`: the bomber (broad white delta, violet torpedo bay and charge glow) and the torpedo (violet ball with a trail). Part of *Last Fleet / Rebuild Ship Prefabs*. |
| `DeveloperRaidInput` (GenerationPreview) | **O** drops a bomber at the edge of the viewed zone. |

The class name `ProninBomber` is in the string table `Ships`, the wave notice in `Pursuit`.

## Playtest log

| Date | Setup | Result | Notes |
| --- | --- | --- | --- |
| 2026-12-01 | Play mode probe, 3× speed: countdown begun with 2 jumps and skipped; whole fleet idle at the jump point, nobody launched | Carrier wave 1 brought fighters only, wave 2 one bomber, wave 3 a second one; no third. Point defense shot down about half of the torpedoes (4 of 8 at the liner); the rest hit for 200. With the carrier's beams and the fighters the idle fleet was lost after about 3.5 minutes | Without any orders, so the worst case. The kill notice names the bomber. |
| 2026-12-01 | Bomber dropped 180 units from the refinery, cruiser guns off | It flew straight in, held at 150 units and fired every 7–11 s; every torpedo hit (200 each), flight about 6 s | Afterwards a cruiser parked in front of the tanker blocked the line of fire and the bomber hovered without firing; it now moves around cover. |

## Open

- **Values** are starting points: torpedo hit points against the cruiser's guns, damage, standoff, launch range
  and the wave sizes all need playtests with a player in charge.
- **More bombers later in a run**: one per wave is the introduction; more per wave in later systems is open.
- **Readability**: no tactical-zoom icon for torpedoes yet; no warning line from a charging bomber to its target.
- Bombers ignore mines and do not dodge fighters.
- The cover step was not yet tested in play mode.
