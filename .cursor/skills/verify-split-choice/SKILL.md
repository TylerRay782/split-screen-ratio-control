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
```

Pass prints `center 1440/2880`, then `check-choice pass`, and the self-test prints `0.5 -> 0.3`. Exit code 0 on both commands. The check also prints `live topmost stayed` and the popup's rectangle. That rectangle follows the monitor work area, so the numbers are not a fixed expectation. `1440/2880` is half.

A failing line names the scene. `live choice uses the topmost window` means a real topmost hwnd was chosen. `snapped pair ignores the topmost window` means the geometric pair was dropped. `6 is not half` means `NumberRow.Part` moved the center. Those are product bugs. A failure that only complains about a new legal window field, or about a width outside 64 to 4000, is drift in the check. Update the check and this skill together, then rerun. Do not loosen a scene to hide a topmost hwnd in `Start` or `End`.

## What is covered

Tool: the repo's `dotnet` SDK runs `NumberRow.Part` and `SnapChoice.Choose` in `src/SnapProbe/Domain.cs`. There is no C# verifier in this repo. The question is whether those functions accept every input in the bounds below, so the check executes the real functions. It is not a separate model.

Bounds and assumptions:

- Widths 64 through 4000. Even widths must put index 5 at exactly half. Every width must land within one pixel of half. From width 480 up, the eleven indexes move rightward. From width 96 up, the left inset plus the right inset equals the width.
- Four named scenes on a 1000 by 1000 work area. A topmost overlay is listed first. The snapped pair is kept when the foreground is the left window and when the foreground is the overlay. A 30 pixel gap must not select the overlay. A topmost right window must not be the end window.
- 300 generated scenes from `Random(20261203)`, six windows, odd hwnd values marked topmost.
- One live `WS_EX_TOPMOST` popup, read back through `Win32.TryRead`. Its hwnd must not be chosen, and its outer rectangle must be unchanged. The rectangle numbers follow the monitor work area.

`SnapChoice.Choose` treats `Pairing.IsCandidate` as the gate. That gate rejects `WindowFacts.Topmost`. `Arrange.Find` calls `Choose` and does not keep a z-order fallback.

## Not covered

Hotkey registration, the 700 ms double press, fill and restore, and vertical pairs beyond what `Pairing.TryPair` already decides. A window that stays visually above others without `WS_EX_TOPMOST` is not this check. Passing does not cover Windows SmartScreen or the installer.

## Kept in step

Files: `src/SnapProbe/Domain.cs` (`NumberRow`, `SnapChoice`, `Pairing.IsCandidate`), `src/SnapProbe/ChoiceCheck.cs`, `src/SnapProbe/Win32Boundary.cs` (`TryRead`, `CreateTopmostPopup`), `src/SplitRatio/Arrange.cs` (`Find`), `src/SplitRatio/Desktop.cs` (`TryRead`).

Last confirmed on the working tree based on commit `7cf396bbf1bed7357f59f7eaa6ebd7394db869bd`. Move this commit forward only after you rerun both commands and the check still describes the code at the new commit.

## Seen failing

An early return was added at the start of `SnapChoice.Choose` that picked the first topmost window as `End`. `--check-choice` exited 1 and printed `snapped pair ignores the topmost window`, `topmost foreground does not replace the snapped pair`, `a gap does not hand the right side to the topmost window`, and `a topmost right window is not resized`. The return was removed. The pass lines above are from the restored code.
