<div align="center">

# Split-screen ratio

A plugin for trackpad users to quickly adjust the split-screen ratio.

[![GitHub stars](https://img.shields.io/github/stars/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555)](https://github.com/TylerRay782/split-screen-ratio-control/stargazers)
[![Release](https://img.shields.io/github/v/release/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555&label=release)](https://github.com/TylerRay782/split-screen-ratio-control/releases/latest)

[中文](README.zh-CN.md) · [Download](#download)

</div>

---

## Download

The public release is still [v0.1.2](https://github.com/TylerRay782/split-screen-ratio-control/releases/tag/v0.1.2). That build has a settings window.

The usage below describes the current workspace: a background hotkey app with no settings window. That behavior has not been published as a new version. The v0.1.2 download is not that current usage.

Run `SplitRatio-Setup-windows.exe`. It copies the program into your user folder, adds **Split-screen ratio** to the Start menu, and starts the background app.

Or run `SplitRatio-windows.exe` and skip the installer.

Windows may block the download because those files are not code-signed. You can allow the program to run.

## How to use

Press `Win+Left` on one window and `Win+Right` on the other. Hold `Ctrl+Alt`, then press one key on the top row.

The same keys also work after you snap one window to the top and the other to the bottom.

The top row runs from `1` through `0`, then the hyphen key to the right of `0`. `6` is the center. On a work area 2880 px wide, the left side is 1440 px.

The program stays in the tray. Starting it again does not open a second copy. If no window can be adjusted, a tray notice appears. The tray menu has two items: `用法` and `退出`.

## Keys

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

An always-on-top window is not a side of the split. Changing the ratio leaves it where it is.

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
