# Split-screen ratio 执行流程

本文说明当前留存代码如何协作。产品只做一件事：用户按下 `Ctrl+Alt` 加顶排一个键后，找到已经贴靠的分屏窗口，并把分割线移到对应位置。

约束：

- 键 `6` 把分割线放到工作区正中。
- 选窗和改比例时不移动置顶窗口。
- 修饰键固定为 `Ctrl+Alt`。

## 1. 启动

```
用户启动 Split-screen-ratio.exe
  -> Program.Main
       Desktop.EnableDpi()
       若参数是 --check-choice / --self-test / --check-behavior
         -> 对应检查，然后退出。这三项不走单实例限制。
       否则
         Instance.TryOwn()
           若已有 Host 进程
             托盘通知「已经在运行」，然后退出
             不注册热键，不弹对话框
           否则
             Application.Run(Host)
               Host 创建隐藏窗口和托盘
               Host.OnHandleCreated
                 Hotkeys.Register(Handle)
                   向 Windows 注册 11 个 Ctrl+Alt 热键
                 若这台电脑第一次成功启动
                   托盘通知「可以改分割线了」
                   用 %LOCALAPPDATA%\SplitRatio\shown-usage 记住
                 若有键注册失败
                   只发托盘通知，不弹对话框
                   部分失败：「有的快捷键没能启用」
                   全部失败：「快捷键都没能启用」
                   托盘继续留着
               之后每次普通启动只出现托盘图标
               消息循环等待 WM_HOTKEY、托盘「用法」或托盘「退出」
```

`Host.SetVisibleCore` 会创建窗口句柄，但始终不显示设置窗口。热键必须挂在一个真实窗口句柄上，所以隐藏窗不能省。

托盘悬停文字是 `Split-screen ratio · Ctrl+Alt+顶排键`。写入前按 63 个字符截断，避免 `NotifyIcon.Text` 超长抛异常。

托盘菜单顺序是「用法」「退出」。「用法」再发一次用法通知，不打开窗口。

## 2. 按键改比例

```
用户按下 Ctrl+Alt+6
  -> Windows 向 Host 发送 WM_HOTKEY，wParam = 热键 id
  -> Host.WndProc
       Arrange.ApplyDigit(id - 1)
         Desktop.TopLevel()          枚举顶层窗口
         Pairing.IsCandidate()       丢掉隐藏、最小化、置顶窗口
         Desktop.Foreground()        当前前台窗口
         Desktop.TryWorkAreaAtCursor 光标所在工作区
         Arrange.Find
           Desktop.TryWorkArea       每个窗口所属工作区
           SnapChoice.Choose         选出一对窗口
         NumberRow.Part(index, 宽或高)
         Arrange.Place
           Desktop.Fit               按分割线重放两侧窗口
```

`SnapChoice.Choose` 的选择顺序：

1. 包含前台窗口的贴靠对。
2. 否则，两窗中心都在光标工作区里的贴靠对。
3. 否则，只调整非置顶的前台窗口。

`Pairing.TryPair` 判定两窗是否贴成左右一对或上下一对。缝隙超过 16 像素则不算一对。置顶窗口进不了 `IsCandidate`，因此不会被选中。`Arrange.FitAllowed` 在真正改尺寸前再读一次 `Topmost`，置顶窗口保持原位。

`NumberRow.Part` 把索引 `0..10` 映射到工作区长度。索引 `5`（键 `6`）在正中。索引 `0` 和 `10` 两端各留 48 像素，两侧窗口都还在。

找不到可调整的窗口时，`Arrange.ApplyDigit` 抛出 `InvalidOperationException`。`Host` 发托盘通知「现在改不了比例」，不用对话框。同一原因 4 秒内只提示一次。成功改比例时保持安静。

## 3. 退出

```
用户点托盘「退出」
  -> Host.Quit
       Hotkeys.Unregister
       隐藏并释放托盘图标和菜单
       Application.Exit

用户点托盘「用法」
  -> Host.ShowUsage
       托盘通知「怎么改分割线」
```

## 4. 检查怎么跑

三项检查和产品编在同一个项目里。它们不参与日常改比例，只证明核心约束还在。

```
--check-choice
  ChoiceCheck
    NumberRow.Part          宽度 64..4000 上，键 6 在正中
    SnapChoice.Choose       命名场景和 300 个随机场景不选置顶窗口
    CheckWindows + Desktop  真实置顶窗保持原位

--self-test
  SelfTest
    CheckWindows.CreatePair / PlaceHorizontal
    Desktop.TryRead
    Pairing.TryPair         先量 0.5，再量 0.3
    打印 0.5 -> 0.3

--check-behavior
  BehaviorCheck
    竖向配对，置顶窗口不被选中
    Hotkeys.Register        真实窗口上注册 11 个键
    Arrange.ApplyDigit      横向实机：键 6 到正中，另一个键移动分割线
    置顶窗保持原位
```

`CheckWindows` 只负责创建、摆放、销毁测试窗口。读窗口和 `Fit` 仍走 `Desktop`。

## 5. 模块

### `Program`

- 作用：进程入口。打开 DPI 感知，然后进入检查或启动宿主。
- 输入：命令行参数。
- 输出：检查退出码，或进入消息循环。
- 依赖：`Desktop`、`Instance`、`Host`、`ChoiceCheck`、`SelfTest`、`BehaviorCheck`。
- 失败：检查失败时返回非 0。第二次日常启动发托盘通知后退出。无参数且拿到单实例时不返回，直到退出。

### `Instance`

- 作用：日常启动只允许一个 Host。第二次启动发托盘通知。记住这台电脑是否已经看过首次用法。
- 输入：命名互斥量、本地标记文件。
- 输出：是否拿到单实例；第二次启动的托盘通知；是否第一次显示用法。
- 依赖：`AppIcon`、`Host.HoverText`、`%LOCALAPPDATA%\SplitRatio\shown-usage`。
- 失败：已有实例时不启动 Host。检查参数不经过这里。

### `Host`

- 作用：隐藏窗口、托盘、热键生命周期。把 `WM_HOTKEY` 转成 `Arrange.ApplyDigit`。
- 输入：Windows 热键消息、托盘「用法」、托盘「退出」。
- 输出：调用 `Arrange`；启动、用法、热键失败和找不到窗口时发托盘通知。
- 依赖：`Hotkeys`、`Arrange`、`AppIcon`、`Instance`。
- 失败：热键被占用时只发托盘通知。找不到窗口时发托盘通知，4 秒内不重复。

### `Hotkeys`

- 作用：把 11 个顶排键注册成 `Ctrl+Alt` 全局热键，并在退出时注销。
- 输入：宿主窗口句柄。
- 输出：注册失败的热键 id 列表。
- 依赖：`RegisterHotKey` / `UnregisterHotKey`，`NumberRow.LastIndex`。
- 失败：某个组合已被其他程序占用时，该 id 进入失败列表。`MOD_NOREPEAT` 避免按住连发。

键位映射：

| 热键 id | 顶排 | 虚拟键 |
| --- | --- | --- |
| 1..9 | `1`..`9` | `0x31`..`0x39` |
| 10 | `0` | `0x30` |
| 11 | `-` | `0xBD` |

`Host` 用 `id - 1` 得到 `NumberRow` 索引。

### `Arrange`

- 作用：找当前要调整的窗口，计算分割线像素位置，并放置窗口。
- 输入：顶排索引 `0..10`。
- 输出：两侧窗口的新矩形。
- 依赖：`Desktop`、`Pairing`、`SnapChoice`、`NumberRow`。
- 失败：索引越界，或找不到窗口。

### `Domain`：`NumberRow`、`Pairing`、`SnapChoice`

- `NumberRow.Part`：索引到分割线位置。键 `6` 必须是正中。
- `Pairing.IsCandidate`：可见、未最小化、非置顶。
- `Pairing.TryPair`：两窗是否贴成左右或上下一对，并给出起点窗口和比例。
- `SnapChoice.Choose`：从候选窗口里选出要调整的一对，排除置顶窗口。
- 依赖：只依赖窗口事实和工作区矩形，不直接调用 Win32。

共用数据结构：

- `WindowBox`：屏幕矩形。
- `WindowFacts`：句柄、可见、最小化、外框、是否置顶。
- `DeskWindow`：窗口事实加上它所属的工作区。
- `SnapPair`：一对窗口的轴、两侧句柄和比例。比例目前只被 `--self-test` 读取。
- `Axis`：横向或竖向。

### `Desktop`

- 作用：产品唯一的窗口系统边界。枚举、读取、判断工作区、按目标外框放置窗口。
- 输入：窗口句柄、目标矩形。
- 输出：`WindowFacts`、工作区、移动后的窗口。
- 依赖：`user32`、`dwmapi`。
- 失败：读不到窗口或工作区时返回 false。`Fit` 最多校正 5 次，用来消化 DWM 外框和 `GetWindowRect` 的差值。

### `AppIcon`

- 作用：给托盘提供图标。优先读输出目录的 `icon.ico`，否则从 exe 提取，再否则用系统图标。
- 依赖：文件系统、WinForms 图标 API。

### `ChoiceCheck`、`SelfTest`、`BehaviorCheck`、`CheckWindows`

- 作用：验证正中、置顶窗口、配对、热键注册和实机改比例。
- 输入：检查进程自己创建的测试窗口，以及当前桌面上的其他窗口。
- 输出：通过时打印固定句子并返回 0；失败时打印场景名并返回 1。
- 依赖：产品里的 `Domain`、`Desktop`、`Hotkeys`、`Arrange`，以及 `CheckWindows`。

## 6. 模块关系

```
Program
  ├─ Desktop.EnableDpi
  ├─ ChoiceCheck / SelfTest / BehaviorCheck     仅检查参数，不走单实例
  │    ├─ Domain
  │    ├─ Desktop
  │    ├─ CheckWindows
  │    ├─ Hotkeys                               BehaviorCheck
  │    └─ Arrange                               BehaviorCheck
  ├─ Instance                                   日常运行
  └─ Host                                       日常运行
       ├─ AppIcon
       ├─ Hotkeys
       ├─ Instance
       └─ Arrange
            ├─ Desktop
            └─ Domain
                 NumberRow / Pairing / SnapChoice
```

日常改比例只走：`Host -> Hotkeys / Arrange -> Desktop + Domain`。

## 7. 留存代码为什么还在

运行路径：

| 文件 | 去掉之后会怎样 |
| --- | --- |
| `Program.cs` | 进程没有入口。 |
| `Instance.cs` | 第二次启动会再开一份 Host，并可能再注册热键。 |
| `Host.cs` | 没有窗口接收热键，也没有托盘退出。 |
| `Hotkeys.cs` | 系统不会把 `Ctrl+Alt` 加顶排键交给本程序。 |
| `Arrange.cs` | 热键无法变成窗口位置。 |
| `Domain.cs` | 无法计算正中，也无法判断哪两扇窗是一对。 |
| `Desktop.cs` | 无法读窗口、工作区，也无法改窗口大小。 |
| `AppIcon.cs` | 托盘没有图标。 |
| `icon.ico` | 程序和托盘没有应用图标。 |
| `SplitRatio.csproj` | 无法编译。 |

检查路径：用户要求保留精简检查和 CI。这四个文件不参与日常改比例，但去掉后就无法自动证明键 `6` 在正中、置顶窗口不被移动。

| 文件 | 作用 |
| --- | --- |
| `ChoiceCheck.cs` | `--check-choice` |
| `SelfTest.cs` | `--self-test` |
| `BehaviorCheck.cs` | `--check-behavior` |
| `CheckWindows.cs` | 检查用的测试窗口 |

`Program.cs` 里的三个检查开关和 `AttachConsole` 只为这些检查服务。

## 8. 当前规模

按含空行的行数统计，`src/SplitRatio` 下 `.cs` 和 `.csproj` 合计 1535 行。其中运行路径约 780 行，检查路径约 755 行。

删减前，产品和探针合计约 4205 行。设置窗口、改键、动画、铺满、交换、左右步进、版本检查、探针进程、重复 Win32、已下架界面和录屏材料都已拿掉。
