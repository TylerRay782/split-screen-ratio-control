# 当前工作状态

新会话先读本文件，再按需查看代码。本文件与代码冲突时，以当前代码和运行结果为准。

- 当前目标：当前最新版本已提交并推送。提交 `6305378`，远程分支 `origin/cursor/snap-ratio-probe`。
- 进行中的任务编号：无
- 已完成：
  - 任务 6：产品改为无设置窗口的后台热键程序。固定 `Ctrl+Alt`。检查并入 `src/SplitRatio/`。删除 SnapProbe、`shelved/`、`docs/`。
  - 任务 6b：热键注册失败时提示用户。托盘退出时释放图标和菜单。
  - 任务 8：写下 `EXECUTION.md`。
  - 任务 9：单实例；热键失败和找不到窗口改为托盘通知；托盘菜单增加「用法」；本地版本改为 0.1.3；README 写明对外仍是 v0.1.2。
  - 主管复跑：Release 构建、`--check-choice`、`--self-test`、`--check-behavior` 均通过。第二次启动时第二进程退出，第一进程仍在，没有出现标题为 `Split-screen ratio` 的对话框。
  - 用户要求后，已提交并推送当前工作区。
- 未完成：未发新版本。用户尚未完成真实使用测试。
- 下一步：用户按真实使用路径测试。发新版本必须先征求同意。
- 相关文件：`src/SplitRatio/`、`EXECUTION.md`、`README.md`、`README.zh-CN.md`、`.github/workflows/ci.yml`、`.cursor/skills/verify-split-choice/SKILL.md`
- 关键决定：
  - 核心功能：`Ctrl+Alt` 加顶排键移动分割线。`6` 在正中。不移动置顶窗口。
  - 保留托盘。菜单为「用法」「退出」。
  - 反馈按苹果 HIG：成功保持安静；失败和冲突用托盘通知，不用对话框。
- 工程师版本：v0
- 阻塞与风险：
  - 对外发布的 v0.1.2 仍是带设置窗口的旧行为。
  - 本机已安装的仍是 2026-12-04 的旧版 `SplitRatio.exe`。
  - 代码签名、对外发布必须先征求用户同意。
  - GitHub 默认分支仍是 `cursor/snap-ratio-probe`。
- 待用户确认：真实使用测试结果；是否发新版本。
