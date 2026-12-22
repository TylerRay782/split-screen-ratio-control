<div align="center">

# Split-screen ratio

一款为触控板用户设计的快捷 *调整分屏窗口比例* 插件

[![GitHub stars](https://img.shields.io/github/stars/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555)](https://github.com/TylerRay782/split-screen-ratio-control/stargazers)
[![Release](https://img.shields.io/github/v/release/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555&label=release)](https://github.com/TylerRay782/split-screen-ratio-control/releases/latest)

[English](README.md) · [下载](#下载)

</div>

---

## 下载

当前发布是 [v0.1.2](https://github.com/TylerRay782/split-screen-ratio-control/releases/tag/v0.1.2)。

运行 `SplitRatio-Setup-windows.exe`。它把程序复制到你的用户目录，在开始菜单加入 **Split-screen ratio**，并打开设置窗口。

也可以直接运行 `SplitRatio-windows.exe`，不必安装。

这两个文件没有代码签名。Windows 可能拦住下载。你可以手动允许程序运行。

## 用法

一个窗口按 `Win+Left`，另一个按 `Win+Right`。按住修饰键，再按顶排的一个键。

默认修饰键是 `Ctrl+Alt`。顶排从 `1` 到 `0`，然后是 `0` 右边的横线键。`6` 在正中。工作区宽 2880 像素时，左侧是 1440 像素。

`Ctrl+Alt+Left` 把分割线向左移动工作区的十分之一。`Ctrl+Alt+Right` 向右移动十分之一。两侧都保持可见。按住不放不会加速。

## 键位

下表使用 `Ctrl+Alt`。**数字 1** 和 **横线** 都是 **留分割线**。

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
| `Left` | 向左移动工作区的十分之一。 |
| `Right` | 向右移动工作区的十分之一。 |

置顶窗口不算分屏的一侧。调整比例时，它留在原来的位置。

## 再按一次

700 毫秒内再按同一个键，两个窗口对调。分割线不动。

**数字 1** 为 **铺满** 时，`Ctrl+Alt+1` 让右侧窗口铺满工作区。这次铺满仍有效时再按一次，分割线回来。

**横线** 为 **铺满** 时，`Ctrl+Alt+-` 让左侧窗口铺满工作区。这次铺满仍有效时再按一次，分割线回来。

其余的键只移动分割线。

## 设置

打开 **Split-screen ratio**。

选择 **Ctrl**、**Alt**、**Shift** 或 **Win**。至少留一个修饰键。改一个控件，程序就保存。再次打开时，修饰键仍是你上次选的那些。

快捷键列表列出 11 个比例键，以及 **左** 和 **右**。点一个组合，按下新的组合键，然后全部松开。程序只在松手后保存。录制期间，这次按键不会移动分割线。新组合仍要至少一个修饰键。如果新组合注册失败，原来的组合保持不变，窗口会写出冲突。改过的组合写在 `%APPDATA%\SplitRatio\settings.json`。没有这些字段的旧设置文件仍用默认组合。

**数字 1** 是最左。**横线** 是最右。这两个键可以选择 **留分割线** 或 **铺满**。

**动画毫秒** 是分割线移动的时长。默认 400，可在 50 到 2000 之间调整。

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
