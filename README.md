# Selective Tending

A RimWorld mod that lets you choose which health conditions your doctors tend.

## Description

<!-- DESCRIPTION:START -->
**Selective Tending** lets you choose which health conditions your doctors tend.
Why spend medicine and doctor time on a prisoner's wounds when you are going to release them anyway?

### How to use

- Open a pawn's **Health** tab and **right-click** a condition.
- Choose **Don't tend** to make doctors skip it. A red cross marks the condition in the health tab.
- Right-click it again and choose **Tend again** to undo.

### Details

- Works for pawns under your control: colonists, slaves, prisoners, guests, and your mechanoids.
  Other pawns, such as raiders or released prisoners back with their faction, tend everything as usual.
- The choice is saved with the game.
- Ignored conditions no longer count as needing treatment, so the pawn is not kept in bed or rushed to a doctor for them.
- Safe to add to an existing save. Removing it only drops the saved choices.

### Compatibility

- [Nice Health Tab](https://steamcommunity.com/sharedfiles/filedetails/?id=3328729902) (and add-ons such as
  Nicer Health Tab): the cross and the right-click toggle work on its condition rows, in both the new and the
  legacy view. Clicking a body part on the doll (or a body part header) also lists the toggles for that part's
  conditions at the top of its surgery menu, as do the legacy view's condition rows.

### Links

- [Source code](https://github.com/SlavRim/SelectiveTending)
<!-- DESCRIPTION:END -->

## Requirements

- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)

## Supported versions

<!-- VERSIONS:START -->
| Configuration | Game | Target framework | Reference package |
|---|---|---|---|
| `1.3` / `1.3_DEBUG` | 1.3 | `net48` | `Krafs.Rimworld.Ref 1.3.3389` |
| `1.4` / `1.4_DEBUG` | 1.4 | `net48` | `Krafs.Rimworld.Ref 1.4.3901` |
| `1.5` / `1.5_DEBUG` | 1.5 | `net48` | `Krafs.Rimworld.Ref 1.5.4409` |
| `1.6` / `1.6_DEBUG` | 1.6 | `net48` | `Krafs.Rimworld.Ref 1.6.4871` |
| `1.7` / `1.7_DEBUG` | 1.7 | `net10.0` | `Krafs.Rimworld.Ref 1.7.5028` |
<!-- VERSIONS:END -->

## Building

Built with [SlavRim.ModSdk](https://github.com/SlavRim/ModSdk). See its documentation and
[AGENTS.md](AGENTS.md) for building, deploying and releasing. The description and the
supported-versions table above are read and written by `rim-mod-tool sync`: keep their markers.
