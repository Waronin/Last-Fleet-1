# Jammers

Working notes for the Pronin jump jammer: the decisions behind it, how it is built and what is still open.
Add to the notes when jammers change or are tested.

GDD references: *Der Feind*, *Der Sprung*, *Kampf*.

## Why a jammer

The third Pronin enemy type, after the fighter and the bomber. Agreed with the designer on 2026-12-01 after a
design discussion; the main points:

- **Every type threatens something else.** Fighters go for the economy (small ships), bombers for the people
  (capital ships), the jammer for **the escape**. Until now the jump was the safety valve: the carrier comes,
  the drive is ready, the fleet is gone. With a jammer the Pronin's arrival is a trap that snaps shut.
- **Cause and effect stay visible.** The jammer leaves the carrier with the first wave and jumps to the fleet
  together with the fighters; it never appears out of nowhere.
- **Never a dead end.** It only holds the large fleet jump, never zone jumps, and only within its ring. The
  fleet can always destroy it, fly out of its ring or jump to another zone. It is slower than the capital
  ships, so getting away works, but takes time.
- **A high-stakes finale, on purpose.** It also comes during Meltdown's supernova; there is no special case.

## Decisions

Change them only on purpose.

| Topic | Decision |
| --- | --- |
| First appearance | From the **4th fleet jump** of the run on (the prologue's jump counts): a new enemy type every 2 jumps. |
| Launch | **One per attack**, with the **first wave**, as the first ship out of the carrier (6 fighters and the jammer use 7 of its 8 slots). A destroyed jammer is not replaced. Notice "{carrier} is launching a jump jammer!". |
| Course | To the zone with most of the fleet's capital ships (also where they are still jumping to), then to their middle, kept **6 units off every hull** so a hull never shields it from fire. It follows them through the system. |
| Ring | **200 units**, shown as a pulsing acid-green ring. While any capital ship of the fleet is inside a working jammer's ring, the fleet jump's **charge pauses** and picks up where it stopped once nobody is inside. Confirming a jump while jammed is allowed; the charge just waits. |
| Not jammed | Zone jumps inside the system; small ships. |
| EMP | A stunned jammer does not jam (the ring disappears) for as long as the stun lasts. An addition of the implementation, in line with how the EMP stops other ships' systems. |
| Values | Unarmed; hull 400, shield 150 (6/s after 6 s), top speed 10 (capital ships 14), acceleration 3, turn rate 60°/s, zone-jump charge 4 s, tank 200, one 60-metal wreck. |
| Finale | No special case during the supernova. |

### The last defense during the jump charge (FleetJump)

Decided together with the jammer: while the fleet jump charges, the **player may launch** ships again as a
last defense: with L, "Launch" in the ship window, or any order to a docked ship (a right click on an enemy, a
point or a ship, laying a mine field; `PlayerLaunches`). **The player decides when they come back**. Whoever is outside
when the fleet jumps stays behind, as before. Hangars still launch nothing **on their own** while it charges
(`Hangar.LaunchesHeld`), so no harvester or shuttle goes back to work and is left behind by accident. A capital
ship charging a zone jump still launches nothing. The jump status shows live how many small ships are outside
and would stay behind, and whether a jammer holds the charge; launching during the charge gives a warning.

## How it is built

| Piece | Role |
| --- | --- |
| `JammerRules` (Model) | Ring check, the capital ships' middle, the hold point clear of hulls, when to set a new course. |
| `JumpJammer` | On the jammer: ring radius and the pulsing ring; `IsJamming` (in space, Pronin side, not stunned). |
| `JammerService` (scene) | Steers every jammer and is the fleet jump's `IFleetJumpInterference`: it names the jammer whose ring holds a capital ship. |
| `IFleetJumpInterference` (FleetJump) | What can hold the jump. `FleetJumpService` pauses the charge (`FleetJumpDrive.Advance(…, isChargePaused)`), raises "jammed" and "free again" notices, and gives `InterferenceSource` and `SmallShipsLeftBehindIfJumpingNow` to the jump status. |
| `Hangar.LaunchByPlayer` (Ships) + `PlayerLaunches` (ShipControl) | A launch on purpose that goes through the hold; `HangarCommandInput.LaunchShips`, the right-click commands of `ShipCommandInput` and `MineFieldTargetingInput` use it. |
| `JammerWaveRules` (Pursuit) | Whether a wave brings a jammer; `ProninAttack` launches it first. |
| `JammerPrefabBuilder` (Ships/Editor) | Blockout prefab in `Jammers/Prefabs`: white disc with four antenna spikes, acid-green emitter dome and ring. Part of *Last Fleet / Rebuild Ship Prefabs*. |
| `DeveloperRaidInput` (GenerationPreview) | **I** drops a jammer at the edge of the viewed zone. |

The class name `ProninJammer` is in the string table `Ships`, the launch notice in `Pursuit`, the jump status
lines and notices in `FleetJump`, the launch warning in `ShipControl`.

## Playtest log

| Date | Setup | Result | Notes |
| --- | --- | --- | --- |
| 2026-12-01 | Carrier attack begun with 4 jumps at the jump point | The jammer left the carrier first with the notice, then 6 fighters; it jammed the fleet about 6 s later. The second wave brought a bomber | Faster than the "about 15 s" planned: its zone jump put it close to the fleet. Watch; a longer zone-jump charge would give more warning. |
| 2026-12-01 | Jammer dropped 300 units from the fleet; drive ready; charge started; 4 fighters launched during the charge and sent at the jammer | It crept in at 10 units/s and jammed after about 8 s. The charge stood at 30 s; the fighters launched, the status counted 4 ships outside. Jammer destroyed about 23 s later, "free again", the charge went on from 30 s; the 4 fighters not recalled stayed behind | First try: it parked right on the refinery's center, inside its hull, and no shot could reach it; it now holds clear of hulls. |

## Open

- **Values** are starting points: ring size, speed, toughness and the warning time before it jams.
- **Readability**: no tactical-zoom icon for jammers; the ring is thin at the default zoom.
- Pronin do not protect their jammer on purpose; fighters just hunt as before.
- Fleet modules or tactical weapons against jammers (e.g. a jammer-killer missile) are open ideas.
