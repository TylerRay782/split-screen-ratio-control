<div align="center">

# Split-screen ratio

一款为触控板用户设计的快捷 *调整分屏窗口比例* 插件

[![GitHub stars](https://img.shields.io/github/stars/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555)](https://github.com/TylerRay782/split-screen-ratio-control/stargazers)
[![Release](https://img.shields.io/github/v/release/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555&label=release)](https://github.com/TylerRay782/split-screen-ratio-control/releases/latest)

[English](README.md) · [下载](#下载)

</div>

---

## 下载

对外发布仍是 [v0.1.2](https://github.com/TylerRay782/split-screen-ratio-control/releases/tag/v0.1.2)。那一版带设置窗口。

下面的用法写的是当前工作区：无设置窗口的后台热键程序。这套行为尚未作为新版本发布。下载 v0.1.2 得到的不是这套当前用法。

运行 `SplitRatio-Setup-windows.exe`。它把程序复制到你的用户目录，在开始菜单加入 **Split-screen ratio**，并启动后台程序。

也可以直接运行 `SplitRatio-windows.exe`，不必安装。

这两个文件没有代码签名。Windows 可能拦住下载。你可以手动允许程序运行。

## 用法

一个窗口按 `Win+Left`，另一个按 `Win+Right`。按住 `Ctrl+Alt`，再按顶排的一个键。

上下贴靠也可以用同一套键。

顶排从 `1` 到 `0`，然后是 `0` 右边的横线键。`6` 在正中。工作区宽 2880 像素时，左侧是 1440 像素。

程序留在托盘。重复启动不会再开一份。找不到窗口时会有托盘提示。托盘菜单有两项：用法、退出。

## 键位

| 键 | 分割线 |
| --- | --- |
| `1` | 最左，留一条缝。左侧窗口还在。 |
| `2` | 工作区从左起十分之一。 |
| `3` | 工作区从左起十分之二。 |
| `4` | 工作区从左起十分之三。 |
| `5` | 工作区从左起十分之四。 |
| `6` | 正中。左右相等。 |
| `7` | 工作区从左起十分之六。 |
| `8` | 工作区从左起十分之七。 |
| `9` | 工作区从左起十分之八。 |
| `0` | 工作区从左起十分之九。 |
| `-` | 最右，留一条缝。 |

置顶窗口不算分屏的一侧。调整比例时，它留在原来的位置。

## 它不做的事

| | 拖分割线 | FancyZones | Split-screen ratio |
| --- | --- | --- | --- |
| 分割线靠什么定位 | 在两个贴靠窗口之间拖 | 先画好区域再贴靠 | 按顶排的一个键 |
| 分屏已经存在 | 是 | 区域先存在 | 是 |
| 正中是一个键 | 不是 | 只有你事先画了那个区域 | `6` |

- 要自定义区域形状，用 FancyZones。
- 要用 Windows 的贴靠布局，按 `Win+Z`。那是另一套选择器。
- 置顶窗口留在原地。这个程序不移动它。

---
MIT
