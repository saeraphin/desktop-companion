# Desktop Companion

A retro desktop companion for Windows 11, in the spirit of the Windows 95 desktop pets.
Meet **Biscuit**, a pixel-art tabby who lives on your taskbar, wanders around, naps, and talks in
old-school speech balloons. Creatures come as packs (art + a little JSON), so you can add your own:
see [docs/creature-packs.md](docs/creature-packs.md).

## Run it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download):

```
winget install Microsoft.DotNet.SDK.11
dotnet run --project src/Companion.App
```

To build a single `.exe` you can copy anywhere:

```
dotnet publish src/Companion.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The result is in `src/Companion.App/bin/Release/net11.0-windows/win-x64/publish/`.

## Controls

| Action        | What happens                                        |
|---------------|-----------------------------------------------------|
| Click         | Pet her (purrs, hearts)                             |
| Drag          | Pick her up; flick and let go to throw her (she lands on her feet, crouches and skids to a stop) |
| Double-click  | A cat joke                                          |
| Right-click   | Treat, nap, follow my mouse, reminders, creature/coat, size, activity, language, hide, exit |
| Tray icon     | Show/hide or exit                                   |
| Ctrl+Alt+Shift+Q | Quit from anywhere (handy while developing)      |

## Project

- `creatures/` - built-in creature packs; see `docs/creature-packs.md` to make your own
- `src/Companion.Core` - behaviour, creature packs, settings (no Windows code, unit tested)
- `src/Companion.App` - the Windows app
- `tests/` - tests (`dotnet test`)
- `docs/ROADMAP.md` - what's next: languages, physics,
  climbing on windows, peeking behind windows, sounds
- `legacy/` - the original no-install PowerShell version
