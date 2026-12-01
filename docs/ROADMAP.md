# Roadmap

Each step is meant to land as one (or a few) commits, with the app working after every step.

## 1. Compiled app  ✅
- .NET 11 / C# 15, Windows Forms.
- `Companion.Core` (behaviour, creatures, no Windows code) + `Companion.App` (windows, tray, P/Invoke) + tests.
- Behaviour identical to the PowerShell prototype (kept in `legacy/`).

## 2. Creature packs + PNG sprites  ✅
- `creatures/<id>/creature.json`: name, canvas size, feet anchor, walk speed, which behaviours it supports and how often.
- Sprite sheet PNG + frame JSON (the Aseprite "JSON Array" export format), real alpha transparency.
- Switch the window to a per-pixel-alpha layered window (`UpdateLayeredWindow`) so soft and high-res
  edges look right. Pixel art is scaled by whole numbers with nearest-neighbour sampling.
- Biscuit's text-grid art converted to PNG: the built-in `biscuit` pack.
- Variants (coats) per pack, directional animations (`walk-left`/`walk-right`) with mirroring fallback,
  and fallbacks for missing animations (e.g. `happy` -> `sit`).
- Settings file in `%APPDATA%\DesktopCompanion\settings.json` (active creature and coat).
- Format documented in `docs/creature-packs.md`.
- Size menu (Small 1x, Medium 1.5x, Large 2x default, Extra large 3x), saved in settings.
- Startup picks the saved creature, else the first installed pack.
- Later: a higher-res original built-in creature; remember toggles and position.

## 2b. Livelier behaviour  ✅
- Activity setting: Lazy / Normal (default) / Playful (`ActivityProfile`), saved in settings.
- Cursor curiosity: a quick cursor movement nearby, or lingering close by, sometimes makes the
  companion run over, then lose interest. Head turns towards a nearby cursor while sitting.
- Occasional runs (optional `run` animation, else a faster `walk`) and turning around mid-walk.

## 3. Languages  ✅
- Speech: `creatures/<id>/lines.<lang>.json` keyed by `LineKeys`; missing keys borrow from English.
- Interface: `src/Companion.App/Strings/ui.<lang>.json`, embedded in the exe, read through `UiText`.
- Follows the Windows display language (`de-CH` uses `de`), falls back to English; Language menu
  (Automatic / English / Deutsch / Français) saved in settings.
- English, German (Swiss spelling: "ss", no "ß") and French, with localised jokes and keyboard names.
- Tests check every shipped translation has every English key and the same `{placeholders}`.
- Later: Italian; per-language font if a script needs it.

## 4. Physics  ✅
- Flight with gravity (from the pack), air drag, and walls/ceiling pushing it back (`Physics`
  holds the tuning).
- Cat-like landings: no bounce; a hard landing gets a short crouch (optional `land` animation,
  else `sit`), longer for harder falls, and sideways speed becomes a skid that slows to a stop.
- Throwing: release velocity from the last 100 ms of drag samples, capped; holding still before
  letting go is a plain drop. "thrown" speech lines.
- Arena = the whole virtual screen, so throws can cross monitors; the floor is the current
  monitor's taskbar edge.
- Platforms in Core (`World.Platforms`): land on their top edge, stand and walk on them, fall when
  walking off the edge or when the platform disappears. Not fed by the app yet: step 5.

## 5. Windows as terrain
- Enumerate top-level windows (`EnumWindows`), real bounds via `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`,
  skip invisible, minimised, cloaked (`DWMWA_CLOAKED`) and tool windows.
- Window tops become floors, sides become walls; climb animations.
- Ride a window when it moves; fall when it closes or minimises.
- Track changes with `SetWinEventHook` (location change, show/hide) plus a slow poll as a safety net.

## 6. Peeking behind windows
- Drop topmost and insert the companion just below the target window (`SetWindowPos(hwnd, target)`),
  so Windows occludes it naturally and only the head pokes out past an edge.
- Restore topmost when the peek ends or the target moves/closes.

## 7. Sounds
- Per-creature WAV files referenced from `creature.json`.
- Off by default; mute, volume and quiet hours in the tray menu.

## 8. Packaging
- `dotnet publish` single-file, self-contained `.exe` for sharing.
- "Start with Windows" toggle (Run registry key).
- Optional: GitHub Actions build that produces the `.exe` on every tag.

## Later / ideas
- Per-monitor DPI change handling while running (`DpiChanged`).
- Hide automatically when a full-screen app or game is in front.
- More creatures (a bird that flies, a slime that squishes).
- C# 15 union types for behaviour states once the state machine grows.
