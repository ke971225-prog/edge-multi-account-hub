# Edge Multi-Account Hub (Edge 多账号隔离工作台)

一个基于 Windows WinForms + Microsoft Edge 独立 `--user-data-dir` 的轻量级多开浏览器工作台。  
将多个完全隔离的 Edge 账号窗口统一收纳到一个带左侧分组栏的主窗口中，支持独立代理配置、书签管理、窗口嵌套切换、恢复防黑屏，以及子浏览器任务栏图标隐藏。

> **如果你是 AI Agent**：请直接阅读 [`AGENT_SETUP.md`](./AGENT_SETUP.md)，其中包含零依赖编译、自检命令与所有已知坑点。

## 核心特性

- **真正隔离的多账号环境**：每个账号使用独立的 `--user-data-dir`（默认存放在同目录 `IsolatedProfiles/` 下），Cookie、LocalStorage、扩展完全隔离，支持一键扫描导入本机已有 Edge Profile。
- **单窗口收纳 + 独立任务栏清理**：通过 Win32 `SetParent` + `ITaskbarList.DeleteTab` 将各子浏览器窗口嵌入主工作台并从 Windows 任务栏隐藏，避免任务栏被几十个浏览器窗口挤爆。
- **独立代理管理**：支持为不同账号分配 HTTP / SOCKS5 代理（带代理管理弹窗）。
- **零外部依赖编译**：仅依赖 Windows 自带 `.NET Framework 4.x (csc.exe)`，无需安装 Visual Studio 或 .NET SDK。
- **完整去敏设计**：本仓库不包含任何个人 `config.json`、`IsolatedProfiles/` 或预编译二进制。

## 快速开始（人类用户）

1. 克隆本仓库到本地任意英文或中文目录：
   ```powershell
   git clone https://github.com/ke971225-prog/edge-multi-account-hub.git
   cd edge-multi-account-hub
   ```
2. 复制示例配置（可选，首次运行也会自动生成空白配置）：
   ```powershell
   Copy-Item config.example.json config.json
   ```
3. 一键编译并运行自检：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
   .\EdgeHub.exe --self-test
   ```
4. 运行 `.\EdgeHub.exe`（或运行 `.\创建桌面快捷方式.ps1` 生成桌面快捷方式）。

## 目录结构

- `src/`：全部 C# 源码（`Program.cs`、`MainForm.cs`、`WindowHost.cs`、`EdgeScanner.cs`、`ProxyManagerDialog.cs` 等）
- `build.ps1`：使用 Windows 内置 `csc.exe` 编译 `EdgeHub.exe`
- `app.ico` / `app.manifest`：应用图标与 DPI/清单配置
- `config.example.json`：脱敏后的配置模板
- `AGENT_SETUP.md`：面向任意 AI Agent 的自动化部署与排错指南
