# 1up Edge Lights | Administration review

Made by 1up TK
Discord: TK.comp

## Release under review

The application reads the visible REMATCH minimap and draws directional lights on the screen edges. Its intended use is visual accessibility. It automatically infers teammate positions, relative distance, camera direction and likely ball possession. These features process gameplay information in real time. Approval for use is for the relevant administrators to decide.

The complete production source is src/1upEdgeLights.cs. The compiler takes this one C# file and assets/1up.ico. No test code, recording, previous build, separate service or PowerShell script is needed at runtime. The application uses Windows Forms, System.Drawing, .NET Framework and Windows system APIs.

Original file  1upEdgeLights.exe
Size           50,176 bytes
SHA-256        35A1473E701906BFEFD5CF721337AD5993C4B5254F99B720F4267E359A127065

The release folder contains the reviewed executable. Personal settings, gameplay footage and raw video frames are excluded. Paths below are relative to the repository root.

## Code map and data access

Line references apply to src/1upEdgeLights.cs.

- Lines 1-118 contain native API declarations, window selection, camera orientation and team color sampling. Automatic selection uses the foreground window title. A user can manually select another foreground window. The process ID check excludes this app's own windows.
- Lines 119-252 locate the circular map in a lower-right square measuring 75% of the game window height per side. Manual calibration captures a still of the full selected client area in memory. The user clicks its center marker and rim.
- Lines 253-327 handle live capture and rendering controls. Graphics.CopyFromScreen reads visible desktop pixels in the selected region. Other windows covering that region can be included. The app targets one map sample per 66 ms. Actual performance varies.
- Lines 328-463 identify colored markers, interpret the ball ring, estimate camera heading, and use map directions when heading is unavailable. The five-a-side logic prioritizes the likely ball carrier among up to four teammate positions during possession.
- Lines 464-587 associate detections across frames, briefly retain missing tracks, adjust brightness by distance, and draw a topmost click-through layered window. The camera rotation setting can invert directions. A held light can show a previous position. Occlusion, similar colors and HUD changes can cause false or missed detections.
- Lines 588 onward contain the calibration window, settings, global hotkeys and entry point. The settings file is %LOCALAPPDATA%\EdgeLights\settings.txt. It stores preferences including colors, brightness, size, style, calibration values and direction options. The named mutex prevents duplicate instances.

Review of this release source found no game memory access, game file modifications, injected code, network calls, simulated gameplay inputs, automatic startup, or screen capture exclusion API. It registers discrete shortcuts. Its screen captures are processed in memory. The app does not write captured images to disk. The separate development tests write a settings preview and test preferences. A screen share of just the game window may omit a separate overlay. Verify visibility using full-display sharing.

## Keyboard shortcuts

Hold Ctrl + Alt with one of the following keys.

| Key | Action |
| --- | --- |
| Q | Quit |
| P | Pause or resume |
| W | Toggle size |
| B | Switch glow or bar |
| R | Bind the focused window and preview the map |
| M | Align the map using a frozen frame |
| T | Display test bars |
| K | Resample the center marker |
| F | Toggle map-relative directions |
| D | Toggle 180-degree rotation of camera-relative lights |

## Rebuild and compare

Review all scripts before execution. Use PowerShell 7 on Windows from the extracted directory. The build used the Framework64 v4.0.30319 C# compiler, file version 4.8.9221.0. No dependency download is needed. Build.ps1 creates rebuilt/1upEdgeLights.exe without launching it.

    .\Build.ps1
    .\Verify.ps1
    .\Verify.ps1 -Original .\release\1upEdgeLights.exe

Verify.ps1 checks the original hash when supplied. It compares the rebuild against a reference hash computed from the original after clearing the four PE timestamp bytes at offset 136 and sixteen module ID bytes at offset 42420 in memory. These offsets are specific to this release. Local rebuilds matched outside those fields. The original module ID is 83353b84-b3ea-4527-88a0-ab6cdf6d7056. A different compiler or resource layout may require manual comparison. The normalized comparison is separate from exact file identification.

## Development materials

- tests/playtest.cs is the actual development test source compiled for the branded build. It includes the application implementation with a test runner in place of the normal entry point.
- Test.ps1 runs the synthetic portion by default. It writes only to rebuilt/. The full replay requires the private maps.raw input supplied separately.
- docs/1up-menu.png is the settings preview from the branded build.
- history/EdgeLightsPlay.cs is the preceding source used for branding. history/Branding.diff records the source changes. Neither is compiled by Build.ps1.
- Icon.ps1 recreates the icon in rebuilt/. The original icon is included. The local recreation matched its SHA-256.
- The PowerShell helpers and diff were prepared for review. They reproduce the relevant operations and are not a verbatim shell history.

    .\Test.ps1
    .\Test.ps1 -Maps 'C:\path\to\maps.raw'

The original release test compiled work/playtest.cs as a console program with /nologo /optimize+ /out:work\playtest.exe and ran it from the original workspace. Test.ps1 isolates regenerated files in rebuilt/. The replay input was previously made from the supplied 1146 by 720 clip using the following FFmpeg arguments, with the source path anonymized.

    ffmpeg -loglevel error -i input.mp4 -vf "fps=15,format=bgra,crop=320:320:811:385" -pix_fmt bgra -f rawvideo work/maps.raw

Replay input SHA-256
9AB069155AE7343F9402D532167C2B8BB145460344FB2E8C4A60819D48DAA3F4

## Local verification results

The settings test restored lime and a disabled rotation flag. All 128 synthetic direction and color-release checks passed. During the first 180 replay samples the detector marked 70 as teammate possession. Each of those produced exactly one carrier track and one carrier lamp. This is an internal consistency test. It does not establish ground-truth accuracy, live compatibility, or permission to use the app in competition.

