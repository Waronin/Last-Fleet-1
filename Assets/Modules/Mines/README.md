# Mines

Working notes for minelayers and mine fields: the decisions behind them, how they are built and what is
still open. Add to the notes when mines change or are tested.

GDD references: *Kampf* (Verteidigungsplan, ruhige Phase), *Ressourcen (Munition)*, *Kleine Schiffe*.

## Why a minelayer

The second small warship next to the fighter. Agreed with the designer on 2026-11-24 after a design
discussion; the main points:

- **Orthogonal to the fighter.** The fighter deals damage; the minelayer decides where the fight happens.
  It has no guns.
- **Fits "survive with minimal losses".** Fields go where losses happen: harvesters at their rock,
  capital ships charging the jump. Pronin fly at their targets and cross the field on their own.
- **Lay and leave.** Mines need nobody to stay behind, which suits a fleet on the run.
- **Decisions in the quiet phase** without a new task to watch: one order lays a whole field.

Rejected on the way: stat classes (heavy/striker), refits and doctrine modules (too complicated), decoy
and jammer ships (a tank without fantasy fit), salvage tug for cover (no work outside belts, rewards
holding ground).

## Decisions

Change them only on purpose.

| Topic | Decision |
| --- | --- |
| Order | **One order lays a whole field.** The minelayer still flies to every spot and drops the mines one by one. |
| Field | **8 mines**: 7 on a ring of **40 units (4 km)**, one in the center. The drop order starts at the ring point facing the minelayer and ends in the center. |
| Magazine | **3 fields (24 mines).** Empty, the minelayer flies back to its hangar by itself. |
| Reload | On landing, from the fleet's metal: **10 metal per mine**. Short of metal it loads what it can and says so. No cooldown. |
| Trigger | **Only Pronin ships set mines off.** The fleet's own ships and neutral ones never do. |
| Magnet | Within **30 units** a mine locks on and falls onto a Pronin ship: slow at the edge, racing in on the last meters (pull grows with 1/distance², top speed 250 units/s). |
| Chase | (2026-11-24, after the first test: mines were too slow) A locked mine follows a target that leaves the reach on its own thrust (45 units/s²), **beyond the field, up to 120 units**. A pure magnet cannot catch a Pronin fleeing at 65 units/s, however strong the pull, because the pull fades with the distance. Beyond 120 units the mine gives up, brakes and stays armed where it stops. |
| One mine per target | **Every mine picks its own target**; a target that survives a hit draws the next mine. |
| Damage | **50 per mine**, shield first: two mines destroy a Pronin fighter (40 shield + 50 hull). Only damage, no stun, so mines and EMP stay apart. The Pronin carrier is hit too, but mines do not stop it. |
| Start | The run starts with a **squad of 2 minelayers** in the cruiser's hangar; the hangar grew from 8 to **10** slots. |
| Leaving | Mines stay behind when the fleet leaves the system; they are gone with the zone. |

## How it is built

| Piece | Role |
| --- | --- |
| `MineAttraction` (Model) | The magnetic pull: acceleration at a distance, top speed, braking. |
| `MineMagazine` (Model) | Mines aboard, fields left, refill. |
| `MineFieldLayout` (Model) | Drop points and their order. |
| `TargetClaims<TTarget, TClaimant>` (Model) | One mine per target, one target per mine. |
| `MineLayer` | On the minelayer: magazine and field values; flies the drop points, drops mines, returns when empty. `IShipAutomation`, `IResumableAutomation` (the fuel return picks the field up again). Any other order cancels the field. |
| `Mine`, `MineField` | A mine in a zone and the faint ring of the area its field covers (ring + reach, 70 units). The ring goes when its last mine is gone. |
| `MineService` (scene) | Places dropped mines, assigns targets, moves mines, deals the hit through `CombatService.DealHit` (cause "mine hit"), reloads minelayers on landing, raises notices. |
| `MineFieldTargetingInput` (scene) | **B** or the ship window button starts placing with a selected minelayer (docked or flying, an idle one first); a ring the size of the covered area follows the pointer in the viewed zone; **left click** sends it, **right click** or **B** cancels. Any zone can be chosen, the minelayer jumps there. |
| `MineInspection` (Inspection) | Ship window: mines and fields left, laying progress or the trip home, the "Lay mine field" button. |
| `MinePrefabBuilder` (Ships/Editor) | Blockout prefabs in `Mines/Prefabs`: minelayer (boxy hull, mine drum, hazard stripes), mine (red glowing sphere with a streak), field ring. Part of *Last Fleet / Rebuild Ship Prefabs*. |

Texts are in the string table `Mines`; the class name `Minelayer` is in `Ships`.

Minelayer values: hull 80, shield 60 (6/s after 4 s), crew 2, top speed 50, acceleration 18, turn rate
140°/s, fuel like a fighter, one 25-metal wreck.

## Playtest log

| Date | Setup | Result | Notes |
| --- | --- | --- | --- |
| 2026-11-24 | Same probe after the chase change (pull 6 at the edge, chase thrust 45 up to 120 units, top speed 250) | All 3 Pronin destroyed by mines within about 6 s of their arrival; 6 of 8 mines used, none lost its target | Before: 2 of 3, the third finished by the cruiser. Possibly too strong now; watch in real waves. |
| 2026-11-24 | Play mode probe: field ordered 100 units beside the cruiser at the jump point; 3 Pronin fighters spawned 90 units beyond it, heading through | Launch, flight and 8 drops took about 44 s game time. Two Pronin destroyed by two mines each, the third hit once and shot down by the cruiser; 5 of 8 mines used, the field ring stayed for the rest | Then two more fields: after the third the minelayer flew home and reloaded nothing (no metal at the start); with 150 metal it loaded 15 mines. No console errors. |

## Open

- **Values** are starting points: field size, reach, pull, damage, metal cost and laying time all need playtests.
- **Getting more minelayers**: abandoned ships only bring shuttles, harvesters and fighters so far.
- **Readability**: mines are small dots at the default zoom; the tactical zoom has no mine icons.
- **Pronin** neither see nor avoid mines.
- No queue: a new field order replaces the one being laid.
