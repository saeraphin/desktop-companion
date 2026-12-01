# Creature packs

A creature pack is a folder with a `creature.json`, one or more sprite sheets, and speech lines.
No code is needed to add a creature.

## Where packs are found

1. `creatures/` next to `DesktopCompanion.exe` (built-in; in the repo at `/creatures`).
2. `%APPDATA%\DesktopCompanion\creatures\` (your own packs; right-click the companion >
   Creature > *Open my creatures folder*).

A pack in the user folder with the same `id` as a built-in one replaces it. A pack that fails to
load is skipped; the reason is written to `%APPDATA%\DesktopCompanion\pack-errors.log` and shown
in a tray notification.

For development, `local-creatures/` in the repo (git-ignored) is copied next to the exe on
`dotnet build`/`run` but **never** into `dotnet publish` output. Use it for art you may not
redistribute.

## Layout

Example (the names inside the folder are up to the pack; `creature.json` points to them):

```
creatures/biscuit/
  creature.json     manifest (below)
  biscuit.json      sprite sheet data (Aseprite export)
  biscuit.png       sprite sheet image
  effects.json/png  optional: "heart" and "zzz" effects
  lines.en.json     speech lines
```

## creature.json

```jsonc
{
  "id": "biscuit",                 // unique, used in settings
  "name": "Biscuit",               // the creature's name, used in speech ("I'm {name}") and menus
  "title": "Biscuit (classic)",    // optional menu title for the pack
  "credits": "Who made the art",   // shown in Creature > Credits...
  "scale": 4,                      // art pixels -> screen pixels at 100% display scaling and
                                   // "Small" size; the Size menu multiplies this (Large = 2x)
  "pixelArt": true,                // nearest-neighbour scaling (false = smooth, for painted art)
  "canvas": { "width": 20, "height": 24 },  // window size in art pixels; frames sit bottom-centre.
                                   // Leave headroom above the sprite for hearts and Zzz.
  "facing": "right",               // which way un-suffixed animations face
  "walkSpeed": 0.5,                // art pixels per tick (20 ticks per second)
  "gravity": 0.5,                  // art pixels per tick squared
  "lines": "lines.en.json",
  "effects": {
    "sheet": "effects.json",       // sheet with "heart" and/or "zzz" tags
    "hearts": { "minX": 3, "maxX": 11, "y": 5 },   // where hearts appear (canvas art pixels)
    "zzz": { "x": 13, "y": 11 }                    // where Zzz appears; mirrored when facing left
  },
  "animations": {                  // optional: behaviour name -> sheet tag, or "tag:frameIndex"
    "fall": "walk:1",
    "drag": "blink"
  },
  "defaultVariant": "orange",
  "variants": [                    // coats/colours; each has its own sheet, same tags
    { "id": "orange", "name": "Orange tabby", "sheet": "biscuit.json" }
  ]
}
```

## Sprite sheets

Export from [Aseprite](https://www.aseprite.org/) with *File > Export Sprite Sheet*:
JSON Data on, *Hash* or *Array*, **Tags** on, rotation off. Trimming is fine. Each tag is an
animation; tag direction (forward, reverse, ping-pong) and per-frame durations are respected.
Any tool that writes the same JSON works.

### Animation names

Behaviours ask for these names. Name your tags this way, or map them in `"animations"`:

| Name    | Used when              | If missing, uses |
|---------|------------------------|------------------|
| `sit`   | idle (**required**)    | -                |
| `walk`  | walking (**required**) | -                |
| `run`   | running, rushing to the cursor | `walk` (played faster) |
| `blink` | idle blink             | `sit`            |
| `happy` | petted / fed           | `sit`            |
| `sleep` | napping                | `sit`            |
| `fall`  | falling                | `walk`           |
| `drag`  | being carried          | `sit`            |
| `land`  | crouching after a hard landing | `sit`    |

**Directions:** `walk-left` / `walk-right` (any name plus `-left`/`-right`) are used when
present. Otherwise the plain animation is mirrored according to `"facing"`, and a pack with only
`walk-left` gets it mirrored for walking right.

## Speech lines

`lines.en.json` maps line keys to one or more variants; one is picked at random.
`{name}` is replaced by the creature's name. Keys are listed in
`src/Companion.Core/Creatures/LineKeys.cs`. Missing keys show the key itself, so gaps are visible.

Translations sit next to it as `lines.<lang>.json` (`lines.de.json`, `lines.fr.json`, `lines.de-CH.json`...).
The companion uses the language chosen in the Language menu (or the Windows display language), the
closest match available (`de-CH` falls back to `de`), and borrows any key a translation lacks from
English. The manifest's `"lines"` value is the file prefix (`"lines"`, or one of the files such as
`"lines.en.json"`).
