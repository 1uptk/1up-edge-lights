# 1up Edge Lights

**REMATCH accessibility overlay for Windows** · Made by 1up TK · Discord: TK.comp

Edge Lights turns visible minimap markers into light cues around the display for players who have difficulty distinguishing closely spaced objects. The app estimates teammate direction, proximity and ball possession in real time. A held light can show an earlier position.

## Start an administrative review

1. Read the [six-page technical review](docs/1up-Edge-Lights-Technical-Review.pdf) or [plain-text overview](docs/1up-Technical-Overview.txt).
2. Inspect the [complete production source](src/1upEdgeLights.cs) and [code map](docs/Review.md).
3. Compare the [reviewed Windows executable](release/1upEdgeLights.exe) with the hash below and rebuild it locally.

**Review status** · The included tests check behavior and internal consistency. The game or competition administrator decides whether to permit this overlay. The package contains no claim of anti-cheat approval.

## How it works

Windows screen capture supplies visible desktop pixels. The app finds the circular minimap, samples the player's triangle color and matches nearby markers between frames. It reads the camera cone when visible, falls back to labeled map directions and highlights likely possession in a separate color. A transparent Windows overlay draws the lights.

Automatic calibration scans a larger region in the lower-right corner. Manual alignment temporarily reads the entire selected client area. The app saves preferences in %LOCALAPPDATA%\EdgeLights\settings.txt. Review the [capture and storage details](docs/Review.md) before running it.

![Settings preview with separate colors for teammates and the ball carrier](docs/1up-menu.png)

## Build, verify and test

Use PowerShell 7 in the repository root on Windows with the .NET Framework 4.x compiler. Review scripts before running them.

    .\Build.ps1
    .\Verify.ps1 -Original .\release\1upEdgeLights.exe
    .\Test.ps1

Build outputs go to rebuilt/. The verification checks the exact original SHA-256 and compares the rebuild outside its compiler timestamp and module ID. Offsets depend on the compiler version. The synthetic tests run without REMATCH or private footage. They compile a test copy of the release code with a separate entry point. See [test scope](docs/Review.md) for the optional private replay test.

**Original EXE SHA-256**

    35A1473E701906BFEFD5CF721337AD5993C4B5254F99B720F4267E359A127065

## Repository contents

| Path | Contents |
| --- | --- |
| [src](src/) | Single production C# source file |
| [assets](assets/) | Embedded application icon |
| [release](release/) | Original reviewed executable |
| [tests](tests/) | Development test source |
| [docs](docs/) | Technical PDF, source references, settings image and overview |
| [history](history/) | Earlier C# prototypes and branding diff, excluded from the production build |
| [tools](tools/) | Optional PDF generation script using Python, ReportLab, pypdf and Windows fonts |
| [SHA256SUMS.txt](SHA256SUMS.txt) | File hashes for this snapshot, excluding the manifest itself |

Icon.ps1 recreates the icon under rebuilt/. Running python tools/make-review.py from the root recreates the review PDF under rebuilt/. Neither is required to build the application. The historical prototypes differ from the reviewed program. Use only src/1upEdgeLights.cs for the current build.

## Controls

Use borderless or windowed mode. Hold Ctrl + Alt with the indicated key.

| Key | Action | Key | Action |
| --- | --- | --- | --- |
| Q | Quit | P | Pause or resume |
| B | Switch glow or bar | W | Toggle size |
| R | Bind foreground window and preview map | M | Manual alignment |
| T | Test lights | K | Resample team color |
| F | Toggle map mode | D | Rotate camera cues 180 degrees |

For a screen-sharing check, share the entire display and confirm the test lights with a viewer. Sharing a single game window can omit the separate overlay.
