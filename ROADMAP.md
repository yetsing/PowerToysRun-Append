# PowerToysRun-Append ROADMAP

> 本项目进度快照源；同一事项只留一个当前状态，历史「下一步」不构成授权。

## 当前阶段

`v1.0.0` 核心功能实现与自动化验证已完成，待本机 PowerToys 实机部署试用。

## 进行中

- 无

## 待办

- 手动执行 `Community.PowerToys.Run.Plugin.Append/debug.ps1` 部署至本机 PowerToys，在 PowerToys Run 界面完成端到端交互验证。
- 按需配置 Git 远程仓库、推送代码并发布 `v1.0.0`（可配合 `Community.PowerToys.Run.Plugin.Append/release.ps1` 打包 `x64` / `ARM64` 产物）。

## 阻塞与待确认

- 无

## 最近完成

- 2026-12-24 21:45：补齐项目根目录标准文档（新增 `AGENTS.md`、`ROADMAP.md`，更新 `README.md` 运行前提与文档入口链接）。
- 2026-12-24 21:44：初始化 Git 仓库并完成首次提交 `f0c3a98`（包含插件主体工程、配置与查询解析、`FileAppender`、右键菜单、双主题图标、调试/打包脚本与 29 项单元/集成测试）。

## 最近验证

- 2026-12-24 21:40：解决方案构建 -- 执行 `dotnet build PowerToysRun-Append.sln -c Debug/Release -p:Platform=x64`，结果均为 0 警告 0 错误，Release 目录包含 `.dll`、`.deps.json`、`plugin.json` 与双主题 PNG 图标。
- 2026-12-24 21:40：单元与集成测试 -- 执行 `dotnet test Community.PowerToys.Run.Plugin.Append.Tests/Community.PowerToys.Run.Plugin.Append.Tests.csproj -c Release -p:Platform=x64 --no-build`，29/29 通过（覆盖 `\r` 分隔与 `\0` 非法字符拦截、查询排序边界、UTF-8 无 BOM / CRLF 与 LF 保留 / 时间戳 / 反斜杠 / 文件锁、`Main` 端到端行为）；限制：未覆盖 GUI 实机交互。
- 2026-12-24 21:41：本机兼容性反射检查 -- 使用 PowerShell 加载 Release DLL 对接本机 PowerToys `0.100.0` 程序集，确认 6 个插件接口、4 项原生设置项及 `Main.PluginID` 与 `plugin.json` 一致性均通过。
- 2026-12-24 21:37：图标视觉检查 -- 读取 `Community.PowerToys.Run.Plugin.Append/Images/Append.dark.png` 与 `Append.light.png` 复检，修正左下角圆角弧向后图形清晰对称。
- 2026-12-24 21:45：实机部署限制 -- 尚未执行 `debug.ps1` 重启本机 PowerToys，GUI 设置页渲染、热更新及按键关闭窗口行为待用户确认部署后验证。
