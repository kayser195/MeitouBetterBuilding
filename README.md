# MeitouBetterBuilding

A MeitouClient code mod that does what **Slopeless** (workshop 1740462542) and **Better Building System** do, for every building and furniture
piece, vanilla or modded, with no FCS records of its own. Version 1.1.0. Steam Workshop item 3857485248.

## Requirements

- Kenshi with MeitouClient 0.33.0 or later (code-mod API 5). It also runs on MeitouClient 0.34.0 and 0.35.0 (built and tested against
  0.33.0 and 0.35.0, built against 0.34.0).
- To build: the .NET 11 SDK; the `Meitou.References` 0.33.0 package is restored by the build.

## Build and install

Build: `~/.dotnet/dotnet build -c Release`, then copy the whole `bin/Release/MeitouBetterBuilding/` folder to
`<Kenshi>/mods/MeitouBetterBuilding/` and enable it. Don't enable it alongside the original Slopeless or Better Building System `.mod` files.

The folder holds `MeitouBetterBuilding.dll`, `meitou.json`, `MeitouBetterBuilding.mod`, the Workshop identity `_MeitouBetterBuilding.info`
and `_MeitouBetterBuilding.img`, `LICENSE` and `licenses/`. The `.info` names Workshop item 3857485248, so FCS updates that item instead of
making a new one; the build fails if it is missing or its id is 0. `MeitouBetterBuilding.mod` is the Workshop copy (FCS type 17, no records,
the author and the description): **raise its header version by one before each upload** (it is 2 for 1.1.0; the Workshop's 1.0.0 had 1).

Tests: `~/.dotnet/dotnet run -c Debug --project tests/MeitouBetterBuilding.Tests` (against MeitouClient 0.33.0 by default; add
`-p:MeitouGameDir=$HOME/.local/share/Meitou/versions/0.35.0` for another release).

## Credits

- **Slopeless** by Gyropilot2 (Steam Workshop 1740462542): the idea of the slope, door-footprint, height-range and farm rules, re-implemented
  in code here. Slopeless states no licence; no file of it is included.
- **Better Building System** by SCARaw (<https://www.nexusmods.com/kenshi/users/16691049>), licensed CC BY-SA 4.0: the furniture rules (any
  slope, furniture allowed to touch), re-implemented in code here. Its licence file is in `licenses/` and ships in the mod folder. No file of
  it is included; the changes from it are listed under [How this mod does it](#how-this-mod-does-it) and [Not ported](#not-ported).

## What the originals change

| | Slopeless | Better Building System |
|---|---|---|
| `max slope` | 9999 on 462 BUILDINGs | 99 on ~255 BUILDINGs |
| `affects footprint` | off on houses' and gates' own parts, on (with `above ground`, `footprint vertical`) on their door parts | off on ~12 furniture parts |
| `vertical position tolerance` | 40 to 137 on 63 houses, doors and gates | 20 to 70 on a few nodes and seats |
| other | `match slope` off on 27 farms; gates in normal build mode | use nodes moved on ~100 furniture records, 3 collision XMLs, 5 new seats/storage records |

## Build profiles

*Build profile* (top of the mod's settings, or Ctrl+Shift+P in game) sets the switches below, and the page shows the result:

| | Strict | Balanced (default) | Freebuild |
|---|---|---|---|
| Slope | base game | Slopeless, within the sink/lift limits | anywhere, no limits |
| Overlap | base game | furniture inside its building, walls, defences | every building |
| Doorway keep-out / characters block | on | on | off |
| Power and farming keep spacing | off | on | off |
| Farms levelled on slopes (next start) | off (base game) | on | on |
| Keep gateways walkable | off | on | off |
| Indoor-only furniture outside / outdoor-only buildings inside | off | off | on |

Strict is the base game once the game has restarted with it: farm levelling and the sunken door footprints are made when the game starts, so
after choosing Strict (or turning Slopeless off with Ctrl+Shift+L) they stay as they were until the next start; the notice says so.
Freebuild places anything anywhere: characters can get trapped and buildings can overlap, and it also lets indoor-only furniture stand outside
and rain collectors stand under a roof.

Changing a governed switch by hand makes the profile *Custom*. The sink/lift limits, the keep-out distance, the gateway headroom and the
next-start footprint settings are yours in every profile.

Settings saved by 1.0.0 load unchanged (every key kept). A 1.0.0 file with a named profile gets that profile's values for the switches new in
1.1.0; with Strict, farm levelling is turned off (1.0.0 kept it on in every profile). A Balanced or Freebuild player who had turned farm
levelling off keeps it off, as Custom.

## Settings

| Setting (key) | Default (Balanced) | What it does |
|---|---|---|
| Build profile (`Profile`) | Balanced | the preset above |
| Explain placement decisions (`ExplainPlacement`) | off | says on the notice line why a spot was allowed or blocked |
| Slopeless (`Slopeless`) | on | any slope, within the limits below; Ctrl+Shift+L |
| Limit sinking and floating (`LimitGroundReach`) | on | keeps the two limits below |
| Deepest sink below the ground (`MaxSink`) | 150 | world units below the lowest ground under the footprint |
| Highest lift above the ground (`MaxLift`) | 60 | world units above the highest ground under the footprint |
| Sink buildings into hills (next start) (`SinkIntoTerrain`) | on | door-only footprints for buildings with doors |
| Height adjustment range (next start) (`VerticalTolerance`) | 60 | the least height range of those buildings |
| Level farms on slopes (next start) (`LevelFarms`) | on | farms stop tilting with the ground; off in Strict |
| Better Building System (`BuildingSystem`) | on | the furniture and wall rules below; Ctrl+Shift+B |
| Furniture may touch indoors / outdoors (`FurnitureOverlap`, `OutdoorFurnitureOverlap`) | on / on | furniture may touch, keeping to its building or out of buildings |
| Furniture may straddle doorways and walls (`DoorwayOverlap`) | off | one building's wall may be crossed |
| Keep doorways clear (`KeepDoorwaysClear`), Doorway keep-out distance (`DoorwayRadius`) | on, 12 | no furniture in front of a door's leaf |
| Furniture on any slope (`FurnitureAnySlope`) | on | furniture ignores the slope |
| Walls and gates on slopes and against buildings (`FreeWalls`) | on | walls, gates and linking pieces skip the slope and overlap refusals |
| Any building may overlap (`AnyBuildingOverlap`) | off | lifts "Too close to another building" for everything |
| Characters still block placement (`CharactersBlock`) | on | the game's characters-in-the-way test after a lifted overlap |
| Indoor-only furniture may stand outside (`InsideOnlyOutdoors`) | off (Freebuild on) | new in 1.1.0, see below |
| Outdoor-only buildings may stand inside (`OutsideOnlyIndoors`) | off (Freebuild on) | new in 1.1.0, see below |
| Defences and walls: sink and overlap freely (`DefencesFree`) | on | walls, gates and turrets: no sink limit (gates: see the next row), may overlap |
| Keep gateways walkable (`GatewaysWalkable`), Gateway headroom (`GatewayHeadroom`) | on, 20 | new in 1.1.0, see below |
| Power and farming: level on slopes, keep spacing (`PowerFarmingRules`) | on | |
| Storage and interiors: follow furniture rules (`StorageLikeFurniture`) | on | |

## How this mod does it

- **Placement rule (live):** lifts "Ground needs to be more level." and "Too close to another building." through `AddPlacementRule`.
  - Slopeless: any slope for every building, wall piece and indoor ghost, within *Deepest sink* below the lowest ground and *Highest lift* above
    the highest ground under the footprint (*Limit sinking and floating*).
  - Better Building System: furniture on any slope and allowed to touch. Indoors it must stay inside its own building; outdoors it must not
    reach into one (*Furniture may straddle doorways and walls* allows one building). Walls skip both refusals; *Any building may overlap*
    lifts overlap for everything.
  - By category: defences (walls, gates, turrets) sink without limit and overlap freely; power and farming level on slopes but never overlap;
    storage and interior pieces follow the furniture rules. Categories come from record facts first (linking, turrets, `farm data`, power
    fields, furniture flags), then the `building category` text.
  - Safety checks after a lifted overlap: a character in the footprint refuses it with the game's own text, and furniture within *Doorway
    keep-out distance* of a door's leaf is refused with "Too close to a doorway."
  - **Keep gateways walkable** (new in 1.1.0; Balanced): a gate (a building that links to walls or is a wall gate, with a door) is refused
    with "Gateway too low to walk through." when the ground under its door comes closer than *Gateway headroom* (default 20 world units: a
    character is 19 tall and the navigation mesh needs 18) to the top of the door. The ground is read at nine points under the lintel, across the
    opening and through the gate. It is checked on every gate outdoors, also on flat ground, where the base game sets no limit (its height keys
    move a gate up to 1000 units). The door comes from the gate's own door meshes, read once per gate through the game's mesh lookup; a gate
    whose door cannot be read is not checked. On the gates of the author's load order the deepest a gate may now be sunk on flat ground is its
    door's top minus 20: Storm Wall Gate 18.8, Concrete Gate 22.6, Wall B Defensive Gate 48, Makeshift Gate 57.9, Defensive Gate III 63.7,
    Defensive Gate IV 75.8, Defensive Gate II 116, Defensive Gate V 107 to 130 units (1.0.0: no limit).
  - **Indoor-only furniture may stand outside** (new in 1.1.0; Freebuild): lifts "Must be placed inside a building." for interior furniture
    that is neither exterior furniture nor a node, while no corner reaches into a building (one with the straddle setting). Power and farming
    (hydroponics, batteries, rooftop solar panels) and building pieces (stairs, what snaps onto a building, doors, what has rooms, and what the
    build menu files under a buildings category, such as Forgotten Buildings' interior stairs) stay indoors. The game's checks after it
    (overlap with the characters in the way, ground, slope) still run. Outdoors it counts as outside: no shelter.
  - **Outdoor-only buildings may stand inside** (new in 1.1.0; Freebuild): lifts "Must be placed outside or on a roof." (rain collectors on a
    covered floor, where they collect no rain).
  - Both inside/outside options also need *Better Building System* on, so Ctrl+Shift+B turns them off with the rest.
  - *Explain placement decisions* (off by default) says on the notice line why a refusal was lifted or kept, e.g. "Blocked: 1.4 m too deep below
    the lowest terrain corner", throttled to one change every 0.75 s and one repeat every 4 s.
- **Data pass (next start, `EditLateData`):** farms get `match slope` off (Balanced, Freebuild, or Custom with the switch on; never in Strict).
  With Slopeless on, buildings with doors get the door-only footprint (shared parts cloned per building, list order kept) and their height
  range raised to *Height adjustment range*. Only values that differ are written. MeitouClient reads the height range only for the building
  being placed, so door records and wall gates are left as they are (1.0.0 also raised it on 31 door records and 11 wall gates, which changed
  nothing in game).
- **Original mods:** if `Slopeless.mod` or `Better Building System.mod` is in the load order, a warning goes to the log and a notice appears
  each time a world is entered.
- **Keys** (Controls page): Ctrl+Shift+L Slopeless, Ctrl+Shift+B Better Building System, Ctrl+Shift+P next profile.

## Not ported

- Better Building System's hand-placed use nodes, its custom collision meshes and its five extra records (per-asset art fixes).
- Slopeless's disabling of a third-party mod's "Single Mode" gate copies.
- Pitch and roll keys: build mode has yaw plus the game's own tilt keys, and mods have no access to the ghost's transform.
- **"Can't build too close to another town."** cannot be lifted by any mod: MeitouClient never asks a placement rule about it
  (`PlacementCheck.Refused`), and the simulation applies the town block again when a site is confirmed (`ConstructionSystem.Blocked`). Lifting
  it would need a MeitouClient API that both honour.
- Every other refusal (ownership, water, snap nodes, research) stands.

## Changes

- **1.1.0:** wall gates and door records no longer get the height range (MeitouClient never reads it there); only values that change are
  written (on the author's load order 238 queued changes instead of 339, the same game data otherwise); farm levelling follows the profile
  (off in Strict); "Keep gateways walkable" with "Gateway headroom"; the Freebuild options "Indoor-only furniture may stand outside" and
  "Outdoor-only buildings may stand inside"; clearer labels ("Walls and gates on slopes and against buildings"); restart notes on profile
  changes and the Slopeless key; the Workshop identity, licences and tests in the project; the settings file is also looked for in
  MeitouClient's data folder.
- **1.0.0:** first release.

## Licence

This mod is licensed under the Creative Commons Attribution-ShareAlike 4.0 International licence ([`LICENSE`](LICENSE)), the licence of
Better Building System, whose ShareAlike terms apply to work adapted from it. When you share it or a work based on it, credit SCARaw and
Gyropilot2 as above, and keep the licence.
