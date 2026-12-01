# CLAUDE.md

Guidance for Claude (and humans) working in this repository.

## What this is
A retro, Windows 95 style desktop companion for Windows 11: a pixel-art creature (currently
Biscuit the cat) that lives on the taskbar, wanders, naps, talks in speech balloons and reacts to
the mouse. The plan for upcoming work is in `docs/ROADMAP.md`; check it before starting a feature
and tick items off there when they land.

## Build, run, test
Requires the .NET 11 SDK (`winget install Microsoft.DotNet.SDK.11`).

```
dotnet build DesktopCompanion.slnx
dotnet test DesktopCompanion.slnx
dotnet run --project src/Companion.App
dotnet publish src/Companion.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The App targets `net11.0-windows`. `EnableWindowsTargeting` is on, so it *builds* on Linux/macOS
(useful for compile checks and CI) but only *runs* on Windows. Core and tests run anywhere.

## Layout
- `src/Companion.Core` - platform-neutral: `Behaviour/CompanionBrain` (state machine, timers),
  `Creatures/` (definition, line keys, animation names + fallbacks), `Sprites/` (frames, timed
  animations), `Packs/` (Aseprite sheet parser, creature.json loader, catalog), `Settings/`.
  Core never loads images: frames are just sheet paths + rectangles. **No WinForms, no P/Invoke,
  no `DateTime.Now`/`Random.Shared` inside logic**: time, cursor and screen arrive via `World`,
  randomness via an injected `Random`. This keeps behaviour deterministic and unit-testable.
- `src/Companion.App` - Windows host: `CompanionForm` (input -> brain, brain -> window position
  and drawing), `SpeechBalloon`, `SpriteRenderer`, `Native` (Win32 interop), tray and menus.
  Keep this layer thin: if it makes a decision, it probably belongs in Core.
- `tests/Companion.Core.Tests` - xUnit tests for Core. They use a placeholder pack in
  `TestData/creatures/testcat` (complete: every animation, effect and line key).
- `creatures/` - built-in creature packs (format: `docs/creature-packs.md`), copied next to the exe.
  Holds the classic `biscuit` pack (original art). Only art that may be redistributed goes here.
- `local-creatures/` - git-ignored private packs (art without a redistribution license). Copied
  for local runs, excluded from publish. **Never commit it or move its art into `creatures/`.**
- `legacy/` - the original single-file PowerShell prototype. Reference only; don't extend it.

## Conventions
- C# latest, nullable enabled, file-scoped namespaces, `var` where the type is obvious.
- Package versions live in `Directory.Packages.props` (central package management).
- Coordinates: the brain works in **screen pixels**; sprites/particles in **art pixels**;
  `Scale` converts. The canvas is bottom-aligned (feet on the ground) and centred horizontally.
- Display size: `AppSettings.ScaleFor` = pack `scale` x display scaling x Size-menu zoom, rounded
  to a whole number so pixel art stays crisp.
- Liveliness numbers (sit/walk durations, run/turn/curiosity chances, nap timing) live in
  `ActivityProfile`, one per Activity level; tune there rather than in `CompanionBrain`.
- Flight and landing tuning (drag, throw cap, crouch length, skid friction) is in `Physics`.
  Cats land feet first and never bounce off the floor; gravity and walk speed come from
  the pack. Throw velocity needs precise timestamps: pass the real event time to `DragTo`/`EndDrag`.
- `World.Platforms` are surfaces the companion can stand on (top edge counts); `World.Arena` bounds
  flight (walls, ceiling). Keep them in screen pixels.
- Simulation runs at `CompanionBrain.TicksPerSecond` (20). Express durations in ticks or `TimeSpan`.
- Behaviours reference animations by `AnimationNames` and speech by `LineKeys`, never by literal
  strings, so creature packs and translations can be validated.
- Creature-specific things (art, lines, speed, effect positions) belong in the creature pack,
  not in behaviour code. A new creature should never need changes to `CompanionBrain`.
- New behaviour animations: add the name to `AnimationNames` with a fallback, so existing packs
  keep working, and document it in `docs/creature-packs.md`.
- User-facing text is never hard-coded: creature speech goes in the pack's `lines.<lang>.json`
  (read via `LocalizedLines`), interface text in `src/Companion.App/Strings/ui.<lang>.json` (read via
  `UiText`, `T("key")` in `CompanionForm`). Add a new key to **every** language file; the tests
  enforce matching keys and `{placeholders}`. German uses Swiss spelling (ss, no ß).
- Win32 interop goes in `Native.cs` with a comment saying what it's for.
- Add or update tests in `Companion.Core.Tests` for any behaviour change.

## Gotchas
- The companion window is a per-pixel-alpha layered window: `CompanionForm` draws with
  `Native.UpdateLayered` every tick, never in `OnPaint`. Don't set `TransparencyKey`/`Opacity` on it.
  Fully transparent pixels let mouse clicks through.
- `SpeechBalloon` still uses a magenta colour key, so its drawing must stay aliased.
- Companion windows must never steal focus: keep `ShowWithoutActivation` and the
  `WS_EX_TOOLWINDOW` / `WS_EX_NOACTIVATE` styles.
- Topmost is re-asserted every couple of seconds because the taskbar can cover the companion.
- Only one instance runs at a time (named mutex in `Program.cs`).
- Ctrl+Alt+Shift+Q is a global quit hotkey (`RegisterHotKey`). Ctrl+C in Git Bash does not stop
  `dotnet run` (mintty doesn't forward it, and the app is a GUI exe), so use the hotkey instead.

## Commits
Small, focused commits with an imperative subject line ("Add throwing physics").
