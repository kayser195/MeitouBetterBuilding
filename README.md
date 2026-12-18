# MeitouBetterBuilding

A MeitouClient (0.33.0 or later) code mod that does what **Slopeless** (workshop 1740462542) and **Better Building System** do, for every building and furniture
piece, vanilla or modded, with no FCS records of its own.

## Requirements

- Kenshi with MeitouClient 0.33.0 or later (code-mod API 5).
- To build: the .NET 11 SDK; the `Meitou.References` 0.33.0 package is restored by the build.

## Build and install

Build: `~/.dotnet/dotnet build -c Release`, then copy `bin/Release/MeitouBetterBuilding/` to `<Kenshi>/mods/MeitouBetterBuilding/` and enable it.
Don't enable it alongside the original Slopeless or Better Building System `.mod` files.

## Credits

- **Slopeless** by Gyropilot2 (Steam Workshop 1740462542): the slope, door-footprint, height-range and farm rules this mod reproduces in
  code. Slopeless states no licence; no file of it is included here.
- **Better Building System** by SCARaw (<https://www.nexusmods.com/kenshi/users/16691049>): the furniture rules (any slope, furniture
  allowed to touch) this mod reproduces in code. Licensed CC BY-SA 4.0; its licence file is in `licenses/`. No file of it is included; the
  changes from it are listed under [How this mod does it](#how-this-mod-does-it) and [Not ported](#not-ported).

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
| Startup farm levelling | kept | kept | kept |

Changing a governed switch by hand makes the profile *Custom*. The sink/lift limits, the keep-out distance and the next-start settings are
yours in every profile.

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
  - *Explain placement decisions* (off by default) says on the notice line why a refusal was lifted or kept, e.g. "Blocked: 1.4 m too deep below
    the lowest terrain corner", throttled to one change every 0.75 s and one repeat every 4 s.
- **Data pass (next start, `EditLateData`):** farms get `match slope` off (every profile). With Slopeless on, buildings with doors get the
  door-only footprint (shared parts cloned per building, list order kept) and a raised height range, as do wall gates.
- **Original mods:** if `Slopeless.mod` or `Better Building System.mod` is in the load order, a warning goes to the log and a notice appears
  each time a world is entered.
- **Keys** (Controls page): Ctrl+Shift+L Slopeless, Ctrl+Shift+B Better Building System, Ctrl+Shift+P next profile.

## Not ported

- Better Building System's hand-placed use nodes, its custom collision meshes and its five extra records (per-asset art fixes).
- Slopeless's disabling of a third-party mod's "Single Mode" gate copies.
- Pitch and roll keys: build mode has yaw plus the game's own tilt keys, and mods have no access to the ghost's transform.
- Every other refusal (town block, water, ownership, snap nodes) stands.

## Licence

This mod is licensed under the Creative Commons Attribution-ShareAlike 4.0 International licence ([`LICENSE`](LICENSE)), the licence of
Better Building System, whose ShareAlike terms apply to work adapted from it. When you share it or a work based on it, credit SCARaw and
Gyropilot2 as above, and keep the licence.
