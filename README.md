# PowerToys Run - Append

基于 [8LWXpg/PowerToysRun-PluginTemplate](https://github.com/8LWXpg/PowerToysRun-PluginTemplate) 实现的 PowerToys Run 插件，用于将输入内容快速追加到指定文件末尾，支持多前缀映射与可选默认文件。

## 功能特性

- 默认触发关键字 `>>`（可在 PowerToys 设置中修改），默认非全局模式。
- 通过 `MultilineTextbox` 配置多组 `前缀=文件路径`（支持空行、`#` 注释、双引号、`%ENV%` 与 `~` 展开；重复前缀以后者为准，错误行安全跳过）。
- 可选配置「默认文件路径」，输入未命中前缀时回退写入该文件；未配置时仅提示未匹配。
- 纯文本原样追加（不转义 `\n` 等反斜杠），可选全局时间戳（格式 `yyyy-MM-dd HH:mm:ss {content}`）。
- 统一 UTF-8 无 BOM 编码；已有文件非空且末尾无换行时自动先补换行，并保留原有 CRLF/LF 换行风格（新文件默认 CRLF）。
- 追加成功后直接关闭 PowerToys Run 窗口；写入失败时弹窗提示并保留输入内容。
- 右键菜单提供：打开文件（`Ctrl+O`）、在资源管理器中显示（`Ctrl+Shift+O`）、复制文件路径（`Ctrl+C`）。

## 运行与开发前提

- Windows 10/11，已安装 Microsoft PowerToys 并启用 PowerToys Run。
- 本地构建与测试需安装 .NET 9 SDK（`net9.0-windows`）。

## 配置示例

打开 `PowerToys 设置 -> PowerToys Run -> Append`：

- **前缀与文件映射**：

```text
# 工作与笔记
todo=%USERPROFILE%\notes\todo.md
log="~/notes/work log.md"
```

- **默认文件路径（可选）**：`%USERPROFILE%\notes\inbox.md`
- **在行首附带时间戳**：关闭时写入原文；开启时写入 `2026-12-24 21:30:45 原文`
- **自动创建缺失的文件和父目录**：默认开启

## 使用示例

- `>>`：列出已配置的所有前缀，回车补全为 `>> <前缀> `。
- `>> to`：前缀子串补全排在前面，若已配置默认文件则在下方显示「追加到默认文件」。
- `>> todo 买牛奶`：向 `todo` 对应文件末尾追加 `买牛奶` 并关闭窗口。
- `>> todo`：仅提示输入内容或打开文件，不会写入空行。
- `>> 随手记一条`：未命中前缀时，若已配置默认文件则追加到默认文件；否则提示未匹配。

## 构建、测试与本地调试

```powershell
# 构建 Debug / Release (x64)
dotnet build PowerToysRun-Append.sln -c Debug -p:Platform=x64
dotnet build PowerToysRun-Append.sln -c Release -p:Platform=x64

# 运行测试
dotnet test Community.PowerToys.Run.Plugin.Append.Tests/Community.PowerToys.Run.Plugin.Append.Tests.csproj -c Release -p:Platform=x64

# 部署到本机 PowerToys 并重启（会结束并重启 PowerToys 进程，请先保存手头编辑）
.\Community.PowerToys.Run.Plugin.Append\debug.ps1 -Configuration Release -Platform x64
```

打包 `x64` 与 `ARM64` Release 压缩包可运行 `.\Community.PowerToys.Run.Plugin.Append\release.ps1`。

## 相关文档

- [项目进度与验证](ROADMAP.md)
- [项目工程规范](AGENTS.md)
