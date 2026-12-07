# 宣传录屏执行手册

一次录屏、无方向键步进。自动播放页：`docs/demo-recording-autoplay.html`。

## 1. 打开方式

在资源管理器中双击，或在浏览器地址栏打开（路径按本机调整）：

```text
file:///D:/03_Dev/Projects/Split-screen%20ratio%20control/docs/demo-recording-autoplay.html?record=1&duration=55&focus=keyboard
```

### 常用查询参数

| 参数 | 值 | 作用 |
| --- | --- | --- |
| `record` | `1` | 隐藏顶部品牌与右上角调试 HUD；锁定 1920×1080 画幅 |
| `duration` | `40` / `55` | 紧凑版 40.0s / 完整版 ~54.8s |
| `focus` | `keyboard` / `screen` | 是否显示下方键盘区；`screen` 时在屏内显示快捷键浮动条 |
| `beat` | `opening` … `finale` | **仅定格某一关键帧**（不自动播放），用于截图核对 |

手动调试（非录屏）：省略 `record=1`，可用 `Space` 暂停/继续、`R` 重播；仍保留 `ArrowLeft`/`ArrowRight` 单步（仅非 `record` 模式）。

## 2. 浏览器与分辨率

| 项 | 建议 |
| --- | --- |
| 浏览器 | Edge 或 Chrome（Chromium）最新稳定版 |
| 窗口 | `?record=1` 时页面逻辑尺寸 **1920×1080**；将浏览器窗口拖至 ≥1920 宽、≥1080 高，或全屏录单显示器 |
| 缩放 | 浏览器 **100%**（不要用 125% 系统缩放导致录进模糊 UI） |
| 录屏区域 | 仅录页面黑边内 1920×1080 内容区（OBS：窗口捕获 → 裁剪到 viewport） |

## 3. 预期时长

| `duration` | 实测（JS 时间轴合计） |
| --- | --- |
| `40` | 40.0 s |
| `55` | 54.8 s |

终场动画（键盘下沉、图标放大）已含在最后一镜时长内；录屏请在动画完全结束后多停 **0.5–1s** 再停录。

## 4. 录前检查清单

- [ ] URL 含 `record=1` 与选定的 `duration` / `focus`
- [ ] 浏览器缩放 100%；书签栏/扩展叠层不挡画面
- [ ] `docs/app-icon.png`、`docs/video-still.jpg` 与 HTML 同目录（相对路径可加载）
- [ ] 系统通知、勿扰模式开启
- [ ] OBS：1080p30 或 1080p60，码率按平台要求；**勿录麦克风**（除非另行配音）
- [ ] 预演一遍：打开后 **自动开始**，确认无需按键
- [ ] 核对字幕与键位：默认修饰键 `Ctrl+Alt`；`6` 正中；`3`/`8` 为十分之二、十分之七；对调文案与 README「700ms 内再按同一键」一致

## 5. 关键帧截图（交付验收）

```text
# 键盘版
demo-recording-autoplay.html?record=1&beat=opening&focus=keyboard
demo-recording-autoplay.html?record=1&beat=pain&focus=keyboard
demo-recording-autoplay.html?record=1&beat=ratio6&focus=keyboard
demo-recording-autoplay.html?record=1&beat=ratio3&focus=keyboard
demo-recording-autoplay.html?record=1&beat=ratio8&focus=keyboard
demo-recording-autoplay.html?record=1&beat=swap&focus=keyboard
demo-recording-autoplay.html?record=1&beat=finale&focus=keyboard
```

保存到 `docs/keyframes/`，命名：`01-opening-keyboard.png` …（`screen` 版同理）。

## 6. 旧版手动步进页

`demo-recording.html` 仍可用 **方向键** 排练；**最终成片请用 autoplay 页**，避免录进按键步进。

## 7. 相关文档

- 分镜与 A/B 结论：[recording-storyboard.md](./recording-storyboard.md)
- 产品键位：[README.zh-CN.md](../README.zh-CN.md)