<div align="center">

# Split-screen ratio

A plugin for trackpad users to quickly adjust the split-screen ratio.

[![GitHub stars](https://img.shields.io/github/stars/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555)](https://github.com/TylerRay782/split-screen-ratio-control/stargazers)
[![Release](https://img.shields.io/github/v/release/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555&label=release)](https://github.com/TylerRay782/split-screen-ratio-control/releases/latest)

[中文](README.zh-CN.md) · [Download](#download)

</div>

---

## Download

The current release is [v0.1.2](https://github.com/TylerRay782/split-screen-ratio-control/releases/tag/v0.1.2).

Run `SplitRatio-Setup-windows.exe`. It copies the program into your user folder, adds **Split-screen ratio** to the Start menu, and opens the settings window.

Or run `SplitRatio-windows.exe` and skip the installer.

Windows may block the download because those files are not code-signed. You can allow the program to run.

## How to use

Press `Win+Left` on one window and `Win+Right` on the other. Hold the modifier, then press one key on the top row.

The default modifier is `Ctrl+Alt`. The top row runs from `1` through `0`, then the hyphen key to the right of `0`. `6` is the center. On a work area 2880 px wide, the left side is 1440 px.

`Ctrl+Alt+Left` moves the divider one tenth of the work area to the left. `Ctrl+Alt+Right` moves it one tenth to the right. Both sides stay visible. Holding the key does not accelerate.

## Keys

The table uses `Ctrl+Alt`. Key `1` and the hyphen both keep the divider.

| Key | Divider |
| --- | --- |
| `1` | Far left, with a gap. The left window stays. |
| `2` | One tenth of the work area from the left. |
| `3` | Two tenths of the work area from the left. |
| `4` | Three tenths of the work area from the left. |
| `5` | Four tenths of the work area from the left. |
| `6` | The center. The two sides are equal. |
| `7` | Six tenths of the work area from the left. |
| `8` | Seven tenths of the work area from the left. |
| `9` | Eight tenths of the work area from the left. |
| `0` | Nine tenths of the work area from the left. |
| `-` | Far right, with a gap. |
| `Left` | One tenth of the work area to the left. |
| `Right` | One tenth of the work area to the right. |

An always-on-top window is not a side of the split. Changing the ratio leaves it where it is.

## Press again

Press the same key again within 700 ms and the two windows swap. The divider stays.

When key `1` is set to fill, `Ctrl+Alt+1` makes the right window fill the work area. Press it again while that fill is on and the divider comes back.

When the hyphen is set to fill, `Ctrl+Alt+-` makes the left window fill the work area. Press it again while that fill is on and the divider comes back.

The other keys only move the divider.

## Settings

Open **Split-screen ratio**.

Select **Ctrl**, **Alt**, **Shift**, or **Win**. At least one modifier has to stay on. The program saves the change when you change a control. The next time you open the window, the modifiers are the ones you selected.

The shortcut list shows the chord for each of the 11 ratio keys, plus **左** and **右**. Click a chord, press the new combination, and release every key. The program saves only after the keys are released. While it is recording, that keypress does not move the divider. The new chord still needs at least one modifier. If the new chord cannot be registered, the previous chord stays and the window shows the conflict. Rebound chords are stored in `%APPDATA%\SplitRatio\settings.json`. An older settings file without those fields keeps the default chords.

Key `1` is the far left. The hyphen is the far right. Each one can keep the divider or fill the work area.

Animation milliseconds is how long the divider takes to move. The default is 400. The range is 50 to 2000. The settings window labels these controls in Chinese: `数字 1`, `横线`, `留分割线`, `铺满`, `动画毫秒`, `左`, and `右`.

## What it does not do

| | Drag the edge | FancyZones | Split-screen ratio |
| --- | --- | --- | --- |
| You place the divider by | Dragging between two snapped windows | Drawing zones before you snap | A key on the top row |
| The split already exists | Yes | The zones exist first | Yes |
| Center is one key | No | Only if you drew that zone | `6` |

- Custom zone shapes belong to FancyZones.
- Windows Snap Layouts (`Win+Z`) are a different control.
- An always-on-top window stays where it is. This program does not move it.

---
MIT
