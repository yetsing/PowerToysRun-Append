# PowerToysRun-Append 项目规范

## 项目定位与核心功能

基于 `8LWXpg/PowerToysRun-PluginTemplate` 实现的 PowerToys Run 插件 `Append`（C# / WPF / `net9.0-windows` / `Community.PowerToys.Run.Plugin.Dependencies 0.97.0`），支持 `x64` 与 `ARM64` 平台构建。

- 支持通过 PowerToys 原生设置配置多组 `前缀=文件路径` 映射与可选默认文件，默认触发关键字 `>>`、非全局模式。
- 纯文本原样追加（可选全局时间戳 `yyyy-MM-dd HH:mm:ss {content}`），统一 UTF-8 无 BOM 编码并保留目标文件原有换行风格。
- 提供右键菜单（打开文件、资源管理器定位、复制路径），追加成功后直接关闭 PowerToys Run 窗口。

## 核心目录结构

```text
PowerToysRun-Append/
├── Community.PowerToys.Run.Plugin.Append/         # 插件主体工程（配置解析、查询路由、文件追加、入口与脚本）
│   ├── Images/                                    # 深/浅双主题 PNG 图标资源
│   └── Properties/                                # ResX 资源文件与手工同步的 Designer 代码
└── Community.PowerToys.Run.Plugin.Append.Tests/   # xUnit 单元与集成测试工程
```

## 文档入口

- 项目说明与使用手册：`README.md`
- 当前进度与验证快照：`ROADMAP.md`

## 约定与注意事项

- 标识与版本一致性：`Community.PowerToys.Run.Plugin.Append/plugin.json` 的 `ID` 与 `Main.PluginID` 须保持相同的 32 位大写无连字符十六进制字符串；`Version` 需保持 `"Version": "x.y.z"` 格式，供 `.csproj` 的 MSBuild 正则提取。
- 资源文件同步：CLI 环境下 `dotnet build` 不会执行 Visual Studio 的 `ResXFileCodeGenerator`，修改 `Properties/Resources.resx` 后必须手工同步 `Properties/Resources.Designer.cs`（顶部保留 `#nullable enable`）。
- PowerToys 多行配置雷区：`MultilineTextbox` 的 `TextValue` 默认以 `\r` 分隔行，解析配置时须同时按 `\r\n`、`\r`、`\n` 拆分，并在 `TextValue` 为空时回退读取 `TextValueAsMultilineList`。
- 路径校验雷区：.NET 9 在 Windows 下 `Environment.ExpandEnvironmentVariables` 会静默截断 `\0` 字符，规范化路径前后均须检查 `Path.GetInvalidPathChars()`。
- 依赖边界：`Testably.Abstractions.FileSystem.Interface`（`9.0.0`）仅用于满足测试宿主运行时加载 `Wox.Plugin.dll` 的依赖，只能放在测试项目 `.csproj`，不得引入主插件工程。

## 项目红线

- 调试脚本 `Community.PowerToys.Run.Plugin.Append/debug.ps1` 会强制结束并重启本机 `PowerToys*` 进程，未经明确要求不得自动执行。
- 写入用户目标文件须保持 UTF-8 无 BOM、原样纯文本（不转义 `\n` 等反斜杠）并保留原有换行风格，严禁清空或覆盖原有内容。

## 常用命令与验证

构建 Debug 与 Release（`x64`）：

```powershell
dotnet build PowerToysRun-Append.sln -c Debug -p:Platform=x64
dotnet build PowerToysRun-Append.sln -c Release -p:Platform=x64
```

定向或全量运行单元测试：

```powershell
dotnet test Community.PowerToys.Run.Plugin.Append.Tests/Community.PowerToys.Run.Plugin.Append.Tests.csproj -c Release -p:Platform=x64 --no-build
dotnet test Community.PowerToys.Run.Plugin.Append.Tests/Community.PowerToys.Run.Plugin.Append.Tests.csproj -c Release -p:Platform=x64 --filter "FullyQualifiedName~FileAppenderTests"
```

手动部署到本地 PowerToys 或打包双架构 Release（仅在明确需要时执行）：

```powershell
.\Community.PowerToys.Run.Plugin.Append\debug.ps1 -Configuration Release -Platform x64
.\Community.PowerToys.Run.Plugin.Append\release.ps1
```
