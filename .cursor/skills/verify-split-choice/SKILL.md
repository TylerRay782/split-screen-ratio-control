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
dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --check-choice
dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --self-test
dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --check-behavior
```

Pass prints `center 1440/2880`, then `check-choice pass`, and the self-test prints `0.5 -> 0.3`. `--check-behavior` prints `check-behavior pass`. Exit code 0 on all three commands. The choice check also prints `live topmost stayed` and the popup's rectangle. That rectangle follows the monitor work area, so the numbers are not a fixed expectation. `1440/2880` is half.

A failing line names the scene. `live choice uses the topmost window` means a real topmost hwnd was chosen. `snapped pair ignores the topmost window` means the geometric pair was dropped. `6 is not half` means `NumberRow.Part` moved the center. Those are product bugs. A failure that only complains about a new legal window field, or about a width outside 64 to 4000, is drift in the check. Update the check and this skill together, then rerun. Do not loosen a scene to hide a topmost hwnd in `Start` or `End`.

## What is covered

Tool: the repo's `dotnet` SDK runs `NumberRow.Part` and `SnapChoice.Choose` in `src/SplitRatio/Domain.cs`. There is no C# verifier in this repo. The question is whether those functions accept every input in the bounds below, so the check executes the real functions. It is not a separate model.

`--check-choice` bounds and assumptions:

- Widths 64 through 4000. Even widths must put index 5 at exactly half. Every width must land within one pixel of half. From width 480 up, the eleven indexes move rightward. From width 96 up, the left inset plus the right inset equals the width.
- Four named scenes on a 1000 by 1000 work area. A topmost overlay is listed first. The snapped pair is kept when the foreground is the left window and when the foreground is the overlay. A 30 pixel gap must not select the overlay. A topmost right window must not be the end window.
- 300 generated scenes from `Random(20261203)`, six windows, odd hwnd values marked topmost.
- One live `WS_EX_TOPMOST` popup, read back through `Desktop.TryRead`. Its hwnd must not be chosen, and its outer rectangle must be unchanged. The rectangle numbers follow the monitor work area.

`SnapChoice.Choose` treats `Pairing.IsCandidate` as the gate. That gate rejects `WindowFacts.Topmost`. `Arrange.Find` calls `Choose` and does not keep a z-order fallback.

`--self-test` creates two real windows, places them at half and then at three tenths, and prints the measured ratios.

`--check-behavior` runs the real `Pairing.TryPair`, `SnapChoice.Choose`, `Hotkeys.Register`, and `Arrange.ApplyDigit` functions:

- Named vertical scenes on a 1000 by 1000 work area. `TryPair` keeps the top window as start. A topmost overlay is not chosen. A topmost bottom window is not resized. One live vertical pair is created, read, and destroyed afterwards.
- Hotkeys: the eleven top-row indexes map to `1` through `0` and the hyphen. Modifiers are Ctrl+Alt. `Hotkeys.Register` registers the eleven chords on a real window. No ratio key press is required.
- Live horizontal pair: applying index 5 (key 6) puts the divider at half; applying another index moves it; a topmost popup stays put. The check foregrounds the test pair when other desktop windows could make the pair ambiguous.

## Not covered

A window that stays visually above others without `WS_EX_TOPMOST` is not this check. Passing does not cover Windows SmartScreen or the installer.

## Kept in step

Files: `src/SplitRatio/Domain.cs` (`NumberRow`, `SnapChoice`, `Pairing`), `src/SplitRatio/ChoiceCheck.cs`, `src/SplitRatio/CheckWindows.cs` (`CreateTopmostPopup`), `src/SplitRatio/Arrange.cs` (`Find`, `ApplyDigit`), `src/SplitRatio/Desktop.cs` (`TryRead`), `src/SplitRatio/Hotkeys.cs`, `src/SplitRatio/BehaviorCheck.cs`, `src/SplitRatio/Host.cs` (hotkey registration).

Last rerun after the slim of task 6. `--check-choice`, `--self-test`, and `--check-behavior` all passed. `--check-behavior` printed `live hotkeys registered 11`. Move this commit forward only after you rerun the three commands and the check still describes the code at the new commit.

## Seen failing

An early return was added at the start of `SnapChoice.Choose` that picked the first topmost window as `End`. `--check-choice` exited 1 and printed `snapped pair ignores the topmost window`, `topmost foreground does not replace the snapped pair`, `a gap does not hand the right side to the topmost window`, and `a topmost right window is not resized`. The return was removed. The pass lines above are from the restored code.
