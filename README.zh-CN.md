# Split-screen ratio

**用键盘顶排移动两个贴靠窗口之间的分割线。`1` 在最左。`6` 在正中。`0` 右边的横线键在最右。**

[![GitHub stars](https://img.shields.io/github/stars/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555)](https://github.com/TylerRay782/split-screen-ratio-control/stargazers)
[![Release](https://img.shields.io/github/v/release/TylerRay782/split-screen-ratio-control?style=flat-square&color=555555&label=release)](https://github.com/TylerRay782/split-screen-ratio-control/releases/latest)
[![English](https://img.shields.io/badge/English-555555?style=flat-square)](README.md)

[下载](#下载) · [快捷键](#快捷键) · [设置](#设置) · [这样算正常](#这样算正常)

---

先把两个窗口贴靠，再按顶排的键。

- *「Ctrl+Alt+6 把分割线放在正中。左右相等。」*
- *「Ctrl+Alt+1 把分割线移到最左，缝还在。」*
- *「Ctrl+Alt+- 把分割线移到最右，缝还在。」*
- *「700 毫秒内再按同一个快捷键，两个窗口对调。分割线不动。」*

默认修饰键是 `Ctrl+Alt`。顶排从 `1` 到 `0`，然后是 `0` 右边的横线键。

---

## 下载

当前发布是 [v0.1.1](https://github.com/TylerRay782/split-screen-ratio-control/releases/tag/v0.1.1)。

运行 `SplitRatio-Setup.exe`。它把程序复制到你的用户目录，在开始菜单加入 **Split-screen ratio**，并打开设置窗口。

也可以直接运行 `SplitRatio.exe`，不必安装。

这两个文件没有代码签名。Windows 可能拦住下载。你可以手动允许程序运行。

## 快捷键

在一个窗口上按 `Win+Left`。在另一个窗口上按 `Win+Right`。按住修饰键，再按表里的一个键。

下表使用 `Ctrl+Alt` 和 **留分割线**。

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl+Alt+1` | 把分割线移到最左。缝还在。 |
| `Ctrl+Alt+2` | 把分割线移到工作区从左起十分之一处。 |
| `Ctrl+Alt+3` | 把分割线移到工作区从左起十分之二处。 |
| `Ctrl+Alt+4` | 把分割线移到工作区从左起十分之三处。 |
| `Ctrl+Alt+5` | 把分割线移到工作区从左起十分之四处。 |
| `Ctrl+Alt+6` | 把分割线移到正中。左右相等。 |
| `Ctrl+Alt+7` | 把分割线移到工作区从左起十分之六处。 |
| `Ctrl+Alt+8` | 把分割线移到工作区从左起十分之七处。 |
| `Ctrl+Alt+9` | 把分割线移到工作区从左起十分之八处。 |
| `Ctrl+Alt+0` | 把分割线移到工作区从左起十分之九处。 |
| `Ctrl+Alt+-` | 把分割线移到最右。缝还在。 |
| 700 毫秒内再按同一个快捷键 | 交换两个窗口。分割线不动。 |
| **数字 1** 为 **铺满** 时按 `Ctrl+Alt+1` | 右侧窗口铺满工作区。 |
| 这次铺满仍有效时再按 `Ctrl+Alt+1` | 恢复分割线。 |
| **横线** 为 **铺满** 时按 `Ctrl+Alt+-` | 左侧窗口铺满工作区。 |
| 这次铺满仍有效时再按 `Ctrl+Alt+-` | 恢复分割线。 |

置顶窗口不算分屏的一侧。调整比例时，它留在原来的位置。

## 设置

打开 **Split-screen ratio**。

选择 **Ctrl**、**Alt**、**Shift** 或 **Win**。至少留一个修饰键。

**数字 1** 是最左。**横线** 是最右。这两个键可以选择 **留分割线** 或 **铺满**。其余键只移动分割线。

你改一个控件，程序就保存这次更改。

## 和别的做法相比

| | 拖分割线 | FancyZones | Split-screen ratio |
| --- | --- | --- | --- |
| 分割线靠什么定位 | 在两个贴靠窗口之间拖 | 先画好区域再贴靠 | 按顶排的一个键 |
| 分屏已经存在 | 是 | 区域先存在 | 是 |
| 正中是一个键 | 不是 | 只有你事先画了那个区域 | `6` |

## 这样算正常

- `Ctrl+Alt+6` 把分割线放在工作区的一半。工作区宽 2880 像素时，左侧是 1440 像素。
- `Ctrl+Alt+1` 留着一条缝。左侧窗口不会消失。
- 700 毫秒内再按同一个快捷键，两个窗口对调，分割线不动。
- 设为置顶的窗口保持原来的矩形。
- 再次打开设置窗口时，修饰键仍是你上次选的那些。

## 不适合用它的时候

- 你要自定义区域形状。FancyZones 负责画区域。
- 你要用 Windows 的贴靠布局（`Win+Z`）。那是另一套选择器。
- 你在意的窗口是置顶的。这个程序不会移动它。

---

源代码和发布在 [TylerRay782/split-screen-ratio-control](https://github.com/TylerRay782/split-screen-ratio-control)。这个仓库还没有许可证文件。
