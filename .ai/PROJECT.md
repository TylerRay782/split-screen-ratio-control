# 项目长期记忆

只记录不经常变化、且已经确认的事实。猜测必须标明“待确认”。

## 项目是什么

- 目标：给已经用 Windows 贴靠分屏的人，用顶排一个键调整分割线位置。面向触控板用户。
- 使用者：Windows 上需要快速改左右（或上下）分屏比例的人。
- 当前阶段：接手已有项目。当前发布版本是 0.1.2。

## 技术事实

- 技术栈：C#、.NET 11、Windows Forms。产品项目目标框架是 `net11.0-windows`。探针项目 `SnapProbe` 目标框架是 `net11.0`。
- 如何安装：运行 GitHub Release 里的 `SplitRatio-Setup-windows.exe`。安装到 `%LOCALAPPDATA%\SplitRatio`，开始菜单快捷方式名为 Split-screen ratio。也可直接运行便携包 `SplitRatio-windows.exe`。
- 如何运行：启动设置窗口，或从托盘使用。默认修饰键是 `Ctrl+Alt`，再按顶排 `1` 到 `0` 和横线键。`6` 在正中。`Ctrl+Alt+Left` / `Ctrl+Alt+Right` 每次把分割线移动工作区的十分之一。设置窗口可改这些组合。设置保存在 `%APPDATA%\SplitRatio\settings.json`。
- 如何测试：
  - `dotnet run --project src/SnapProbe/SnapProbe.csproj -c Release -- --check-choice`
  - `dotnet run --project src/SnapProbe/SnapProbe.csproj -c Release -- --self-test`
  - `dotnet run --project src/SplitRatio/SplitRatio.csproj -c Release -- --check-behavior`
  - 发布后的产品可执行文件可跑 `--motion-check`
  - 改 `NumberRow`、`SnapChoice`、`Pairing`、`Arrange` 或顶排热键时，按 `.cursor/skills/verify-split-choice/SKILL.md` 执行
  - 本地已加 `.github/workflows/ci.yml`。远程 Actions 要等推送后才会跑。
- 关键目录：
  - `src/SplitRatio/`：产品
  - `src/SnapProbe/`：比例、配对和窗口选择，以及检查程序
  - `packaging/`：安装脚本和发布打包
  - `shelved/`：已从产品拿掉的功能，不参与编译
  - `docs/`：录屏和宣传材料
- 仓库：`https://github.com/TylerRay782/split-screen-ratio-control`。本地当前分支是 `main`，跟踪远程 `origin/cursor/snap-ratio-probe`。
- 许可证：MIT。

## 约束

- 必须遵守：数字 6 对应工作区正中。选窗和改比例时不移动置顶窗口。至少保留一个修饰键。
- 明确不做：自定义区域形状（交给 FancyZones）。不替代 `Win+Z` 贴靠布局。不移动置顶窗口。自定义比例编辑页已放到 `shelved/ui-custom-layout/`，当前产品仍用顶排固定比例。

## 重要决定

- 结论：发布包文件名带 `windows` 后缀，即 `SplitRatio-Setup-windows.exe` 和 `SplitRatio-windows.exe`。原因：标明系统。代价：旧的无后缀文件名不再作为当前下载名。日期：2026-12。
- 结论：自定义比例编辑从产品中拿掉，源码留在 `shelved/`。原因：当时决定取消该 UI。代价：用户不能在设置里改每个数字对应的线。日期：待确认具体日期，事实以 `shelved/ui-custom-layout/README.md` 为准。
- 结论：安装包和便携包目前没有代码签名。原因：尚未办理签名。代价：Windows 可能拦截下载。日期：以当前 README 为准。

## 已知且仍有效的问题

- 发布文件没有代码签名，Windows 可能拦住下载。
- GitHub 默认分支名仍是 `cursor/snap-ratio-probe`。
- `--check-behavior` 已覆盖热键注册、700 ms 再按、铺满还原、竖向配对、改键持久化和左右移动。竖向实机改比例、动画路径和真人按键仍未覆盖。
