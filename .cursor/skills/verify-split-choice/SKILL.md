---
name: verify-split-choice
description: Check that top-row index 6 is the center and that snap selection never moves a topmost window. Use when changing NumberRow, SnapChoice, Pairing, Arrange.Find, or the top-row hotkeys.
---

# Verify split choice

The number row puts key 6 at half of the work area. Choosing windows for a ratio change never returns a topmost window, so Arrange does not move it.

Harm if this breaks: the divider leaves the center when the user presses 6, or an always-on-top window is resized into one side of the split.

## Run

From the repo root:

```
dotnet run --project src/SnapProbe/SnapProbe.csproj -c Release -- --check-choice
dotnet run --project src/SnapProbe/SnapProbe.csproj -c Release -- --self-test
dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --check-behavior
```

Pass prints `center 1440/2880`, then `check-choice pass`, and the self-test prints `0.5 -> 0.3`. `--check-behavior` prints `check-behavior pass`. Exit code 0 on all three commands. The choice check also prints `live topmost stayed` and the popup's rectangle. That rectangle follows the monitor work area, so the numbers are not a fixed expectation. `1440/2880` is half.

A failing line names the scene. `live choice uses the topmost window` means a real topmost hwnd was chosen. `snapped pair ignores the topmost window` means the geometric pair was dropped. `6 is not half` means `NumberRow.Part` moved the center. `two presses of key 3 within 700 ms swap sides` means the double press did not swap. `repeat fill key 1 restores the left window` means fill restore left the minimized side hidden. Those are product bugs. A failure that only complains about a new legal window field, or about a width outside 64 to 4000, is drift in the check. Update the check and this skill together, then rerun. Do not loosen a scene to hide a topmost hwnd in `Start` or `End`.

## What is covered

Tool: the repo's `dotnet` SDK runs `NumberRow.Part` and `SnapChoice.Choose` in `src/SnapProbe/Domain.cs`. There is no C# verifier in this repo. The question is whether those functions accept every input in the bounds below, so the check executes the real functions. It is not a separate model.

`--check-choice` bounds and assumptions:

- Widths 64 through 4000. Even widths must put index 5 at exactly half. Every width must land within one pixel of half. From width 480 up, the eleven indexes move rightward. From width 96 up, the left inset plus the right inset equals the width.
- Four named scenes on a 1000 by 1000 work area. A topmost overlay is listed first. The snapped pair is kept when the foreground is the left window and when the foreground is the overlay. A 30 pixel gap must not select the overlay. A topmost right window must not be the end window.
- 300 generated scenes from `Random(20261203)`, six windows, odd hwnd values marked topmost.
- One live `WS_EX_TOPMOST` popup, read back through `Win32.TryRead`. Its hwnd must not be chosen, and its outer rectangle must be unchanged. The rectangle numbers follow the monitor work area.

`SnapChoice.Choose` treats `Pairing.IsCandidate` as the gate. That gate rejects `WindowFacts.Topmost`. `Arrange.Find` calls `Choose` and does not keep a z-order fallback.

`--check-behavior` runs the real `Pairing.TryPair`, `SnapChoice.Choose`, `Hotkeys.Register`, `Arrange.ApplyDigit`, `Arrange.ApplyNudge`, `SettingsFile`, and `ChordRecord` functions:

- Named vertical scenes on a 1000 by 1000 work area. `TryPair` keeps the top window as start. A topmost overlay is not chosen. A topmost bottom window is not resized. One live vertical pair is created, read, and destroyed afterwards.
- Hotkeys: the eleven top-row indexes map to `1` through `0` and the hyphen. Default modifiers are Ctrl+Alt. `Hotkeys.Register` fails closed when no modifier is selected, then registers the thirteen chords on a real window. No ratio key press is required.
- Rebind persistence: an old `settings.json` without new fields keeps `Ctrl+Alt+6` and `Ctrl+Alt+Left` / `Ctrl+Alt+Right`. A rebound chord is saved and loaded back. The check restores the previous settings file afterwards.
- Recording: `ChordRecord` installs a low-level keyboard hook, pumps messages, and injects a real key from another thread. Pass prints `record observed vk 135 in` and the elapsed milliseconds. A missing message pump previously saw 0 keys in 250 ms.
- Live horizontal pair: two presses of key 3 within 700 ms swap sides and keep the divider. A press after 700 ms does not swap. The check foregrounds the test pair when other desktop windows could make the pair ambiguous.
- Fill and restore: key 1 set to Fill fills the right window and minimizes the left; a repeat while that fill is active must restore the saved divider. Hyphen set to Fill fills the left window and minimizes the right; a repeat must restore the saved divider. A topmost popup must stay put.
- Left and Right: `ApplyNudge` moves the divider by one tenth of the work area, then back. Repeated Right clamps with both sides still visible.

## Not covered

A window that stays visually above others without `WS_EX_TOPMOST` is not this check. Passing does not cover Windows SmartScreen or the installer.

## Kept in step

Files: `src/SnapProbe/Domain.cs` (`NumberRow`, `SnapChoice`, `Pairing`), `src/SnapProbe/ChoiceCheck.cs`, `src/SnapProbe/Win32Boundary.cs` (`TryRead`, `CreateTopmostPopup`), `src/SplitRatio/Arrange.cs` (`Find`, `ApplyDigit`, `ApplyNudge`), `src/SplitRatio/Desktop.cs` (`TryRead`), `src/SplitRatio/Hotkeys.cs`, `src/SplitRatio/SettingsFile.cs`, `src/SplitRatio/ChordRecord.cs`, `src/SplitRatio/BehaviorCheck.cs`, `src/SplitRatio/MainForm.cs` (hotkey registration and rebind).

Last rerun on the working tree based on commit `17aa740b2239342dc760f538f70e28db4ecbc696`, plus the uncommitted fill-restore, rebind, and Left/Right work. `--check-choice`, `--self-test`, and `--check-behavior` all passed. `--check-behavior` printed `live hotkeys registered 13`, `rebind persisted Ctrl+Alt+Shift+6 Ctrl+Shift+Left`, `record observed vk 135 in 54 ms`, and `nudge step 192 from 960 to 1152`. Move this commit forward only after you rerun the three commands and the check still describes the code at the new commit.

## Seen failing

An early return was added at the start of `SnapChoice.Choose` that picked the first topmost window as `End`. `--check-choice` exited 1 and printed `snapped pair ignores the topmost window`, `topmost foreground does not replace the snapped pair`, `a gap does not hand the right side to the topmost window`, and `a topmost right window is not resized`. The return was removed. The pass lines above are from the restored code.

`--check-behavior` once exited 1 on fill restore. After key 1 Fill, the left window was minimized, so `Arrange.Find` no longer saw the pair. The repeat press resized the remaining window and left the minimized side hidden. The named lines were `repeat fill key 1 restores the left window`, `repeat fill key 1 restores the saved divider`, `repeat fill hyphen restores the right window`, and `repeat fill hyphen restores the saved divider`. The restore path now keeps the filled pair. Those scenes must stay. Do not loosen them.
