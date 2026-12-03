# Split-screen ratio

**Moves the divider between two snapped windows from the top row of the keyboard. `1` is the far left. `6` is the center. The hyphen key is the far right.**

[![GitHub stars](https://img.shields.io/github/stars/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555)](https://github.com/TylerRay782/split-screen-ratio-control/stargazers)
[![Release](https://img.shields.io/github/v/release/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555&label=release)](https://github.com/TylerRay782/split-screen-ratio-control/releases/latest)
[![中文](https://img.shields.io/badge/%E4%B8%AD%E6%96%87-555555?style=flat-square)](README.zh-CN.md)

[Download](#download) · [Shortcuts](#shortcuts) · [Settings](#settings) · [It's working if…](#its-working-if)

---

Snap the windows, then press a key on the top row.

- *"Ctrl+Alt+6 puts the divider in the center. The two sides are equal."*
- *"Ctrl+Alt+1 moves the divider to the far left and leaves a gap."*
- *"Ctrl+Alt+- moves the divider to the far right and leaves a gap."*
- *"Press the same shortcut again within 700 ms and the two windows swap. The divider stays."*

The default modifier is `Ctrl+Alt`. The top row runs from `1` through `0`, then the hyphen key to the right of `0`.

---

## Download

The current release is [v0.1.0](https://github.com/TylerRay782/split-screen-ratio-control/releases/tag/v0.1.0).

Run `SplitRatio-Setup.exe`. It copies the program into your user folder, adds **Split-screen ratio** to the Start menu, and opens the settings window.

Or run `SplitRatio.exe` and skip the installer.

Windows may block the download because those files are not code-signed. You can allow the program to run.

## Shortcuts

Press `Win+Left` on one window. Press `Win+Right` on the other. Hold the modifier, then press one key from the table.

The table uses `Ctrl+Alt` and **留分割线**.

| Shortcut | Function |
| --- | --- |
| `Ctrl+Alt+1` | Moves the divider to the far left. A gap remains. |
| `Ctrl+Alt+2` | Moves the divider to one tenth of the work area from the left. |
| `Ctrl+Alt+3` | Moves the divider to two tenths of the work area from the left. |
| `Ctrl+Alt+4` | Moves the divider to three tenths of the work area from the left. |
| `Ctrl+Alt+5` | Moves the divider to four tenths of the work area from the left. |
| `Ctrl+Alt+6` | Moves the divider to the center. The two sides are equal. |
| `Ctrl+Alt+7` | Moves the divider to six tenths of the work area from the left. |
| `Ctrl+Alt+8` | Moves the divider to seven tenths of the work area from the left. |
| `Ctrl+Alt+9` | Moves the divider to eight tenths of the work area from the left. |
| `Ctrl+Alt+0` | Moves the divider to nine tenths of the work area from the left. |
| `Ctrl+Alt+-` | Moves the divider to the far right. A gap remains. |
| The same shortcut again within 700 ms | Swaps the two windows. The divider stays. |
| `Ctrl+Alt+1` when **数字 1** is **铺满** | The right window fills the work area. |
| `Ctrl+Alt+1` again while that fill is on | Restores the divider. |
| `Ctrl+Alt+-` when **横线** is **铺满** | The left window fills the work area. |
| `Ctrl+Alt+-` again while that fill is on | Restores the divider. |

An always-on-top window is not a side of the split. Changing the ratio leaves it where it is.

## Settings

Open **Split-screen ratio**.

Select **Ctrl**, **Alt**, **Shift**, or **Win**. At least one modifier has to stay on.

**数字 1** is the far left. **横线** is the far right. Each one can be **留分割线** or **铺满**. The other keys only move the divider.

The program saves the change when you change a control.

## How it compares

| | Drag the edge | FancyZones | Split-screen ratio |
| --- | --- | --- | --- |
| You place the divider by | Dragging between two snapped windows | Drawing zones before you snap | A key on the top row |
| The split already exists | Yes | The zones exist first | Yes |
| Center is one key | No | Only if you drew that zone | `6` |

## It's working if…

- `Ctrl+Alt+6` places the divider at half the work area. On a work area 2880 px wide, the left side is 1440 px.
- `Ctrl+Alt+1` leaves a gap. The left window does not disappear.
- The same shortcut within 700 ms swaps the two windows, and the divider stays.
- A window marked always-on-top keeps its rectangle.
- The settings window shows the modifier you selected the next time you open it.

## When not to use this

- You want a custom zone shape. FancyZones draws the zones.
- You want Windows Snap Layouts (`Win+Z`). That picker is a different control.
- The window you care about is always-on-top. This program will not move it.

---

Source and releases live in [TylerRay782/split-screen-ratio-control](https://github.com/TylerRay782/split-screen-ratio-control). This repository has no license file yet.
