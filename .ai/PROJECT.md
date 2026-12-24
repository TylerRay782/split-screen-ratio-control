# 项目长期记忆

只记录不经常变化、且已经确认的事实。猜测必须标明“待确认”。

## 项目是什么

- 目标：给已经用 Windows 贴靠分屏的人，用顶排一个键调整分割线位置。面向触控板用户。
- 使用者：Windows 上需要快速改左右（或上下）分屏比例的人。
- 当前阶段：产品已收缩为后台热键程序。当前对外发布版本仍是 0.1.2，那一版还带设置窗口。

## 技术事实

- 技术栈：C#、.NET 11、Windows Forms。唯一项目是 `src/SplitRatio/SplitRatio.csproj`，目标框架 `net11.0-windows`。
- 如何安装：运行 GitHub Release 里的 `SplitRatio-Setup-windows.exe`。安装到 `%LOCALAPPDATA%\SplitRatio`，开始菜单快捷方式名为 Split-screen ratio。也可直接运行便携包 `SplitRatio-windows.exe`。
- 如何运行：启动后没有设置窗口。程序留在托盘，托盘菜单是「用法」「退出」。固定热键是 `Ctrl+Alt` 加顶排 `1` 到 `0` 和横线键。`6` 在正中。两端留缝，不铺满。重复启动不会再开一份。找不到可调整窗口时发托盘通知。当前工作区版本号是 0.1.3，尚未对外发布。
- 如何测试：
  - `dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --check-choice`
  - `dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --self-test`
  - `dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --check-behavior`
  - 改 `NumberRow`、`SnapChoice`、`Pairing`、`Arrange` 或顶排热键时，按 `.cursor/skills/verify-split-choice/SKILL.md` 执行
  - `.github/workflows/ci.yml` 在 `windows-latest` 上跑上述三项检查和 Release 构建。
- 关键目录：
  - `src/SplitRatio/`：产品和检查
  - `packaging/`：安装脚本和发布打包
- 执行流程：`EXECUTION.md`
- 仓库：`https://github.com/TylerRay782/split-screen-ratio-control`。本地当前分支是 `main`，跟踪远程 `origin/cursor/snap-ratio-probe`。
- 许可证：MIT。

## 约束

- 必须遵守：数字 6 对应工作区正中。选窗和改比例时不移动置顶窗口。修饰键固定为 `Ctrl+Alt`。
- 明确不做：自定义区域形状（交给 FancyZones）。不替代 `Win+Z` 贴靠布局。不移动置顶窗口。当前产品不再提供设置窗口、改键、动画、铺满、再按交换和左右步进。

## 重要决定

- 结论：发布包文件名带 `windows` 后缀，即 `SplitRatio-Setup-windows.exe` 和 `SplitRatio-windows.exe`。原因：标明系统。代价：旧的无后缀文件名不再作为当前下载名。日期：2026-12。
- 结论：安装包和便携包目前没有代码签名。原因：尚未办理签名。代价：Windows 可能拦截下载。日期：以当前 README 为准。
- 结论：2026-12-22 按用户确认，把产品收缩为固定 `Ctrl+Alt` 的后台热键程序，并删除设置、改键、动画、铺满、交换、左右步进、SnapProbe 工程、`shelved/` 和 `docs/`。原因：用户要求在保留核心功能的前提下尽量删代码。代价：旧用户的可配置项全部消失；对外发布的 0.1.2 仍是旧行为。

## 已知且仍有效的问题

- 发布文件没有代码签名，Windows 可能拦住下载。
- GitHub 默认分支名仍是 `cursor/snap-ratio-probe`。
- 当前工作区行为尚未发成新版本。对外下载仍是带设置窗口的 v0.1.2。
- 托盘通知和菜单的实机观感、安装包重打包、竖向实机改比例、真人按键仍未由用户确认。
- `--check-behavior` 不启动 `Host`，因此隐藏窗口收热键这条路径目前靠实机观察，没有自动检查。Host 正在运行时，这项检查会因热键被占用而失败。
- 已安装旧版若仍在运行，挡不住新的 0.1.3 进程，两边可能同时抢热键。
