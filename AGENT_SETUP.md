# AGENT_SETUP.md — Edge Multi-Account Hub 自动化部署指南

本文档面向任意 AI Agent（Claude Code、Codex、Antigravity、Cursor、Gemini CLI 等）。按以下步骤即可在用户 Windows 电脑上完成编译、验证、初始化与交付。

---

## 1. 环境与前置检查

运行以下命令确认环境满足要求（Windows 10/11 x64 + 已安装 Microsoft Edge + .NET Framework 4.x）：

```powershell
Test-Path "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Get-Item "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" -ErrorAction SilentlyContinue
```

- 无需安装 Visual Studio 或 .NET SDK。
- 如果 `msedge.exe` 安装在其他路径，请提示用户在工作台内手动指定或确认 Edge 安装。

---

## 2. 需要向用户确认的参数

- 安装目录（建议放在用户常用便携软件目录，例如 `D:\Tools\EdgeHub` 或 `O:\Apps\EdgeHub`）。
- 是否需要创建桌面快捷方式（调用 `创建桌面快捷方式.ps1`）。
- **严禁**把用户隐私代理密码或个人账号信息写回 Git 仓库。

---

## 3. 逐步构建与初始化

```powershell
# 1) 进入仓库目录
cd <REPO_DIR>

# 2) 初始化配置（若不存在）
if (-not (Test-Path .\config.json)) {
    Copy-Item .\config.example.json .\config.json
}

# 3) 编译 EdgeHub.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1

# 4) 运行内置自检（必须全部 PASS）
.\EdgeHub.exe --self-test
Get-Content .\self-test.log -Tail 20
```

预期：`build.ps1` 输出 `Build succeeded`，`--self-test` 退出码为 `0` 且 5 项测试全部 PASS。

---

## 4. 已知坑点与避坑指南（重要）

1. **Windows 11 智能应用控制（Smart App Control / SAC）拦截**：
   - 本地 `csc.exe` 刚编译出的未签名 EXE 在开启了强制模式 SAC 的机器上可能被拦截；若用户机器启用了 SAC，不要试图关闭系统安全策略，应提示用户在本地信任环境或签名流程下处理。
2. **宿主子窗口最小化恢复黑屏 & 侧边栏遮挡**：
   - `WindowHost.cs` 与 `MainForm.cs` 已经处理了最小化恢复时重算 `SetWindowPos`、模态弹窗挂起引用计数（`SuspendHosting`/`ResumeHosting`）以及侧边栏 Z-order 置顶，**修改 UI 布局时不要移除这些钩子**。
3. **子浏览器任务栏图标残留**：
   - `WindowHost.cs` 使用 COM 接口 `ITaskbarList.DeleteTab` 将嵌入后的 Edge 子窗口从任务栏移除，仅保留主工作台一个任务栏图标。
4. **独立 Profile 路径不要放进 Git 仓库**：
   - `IsolatedProfiles/` 和 `config.json` 已加入 `.gitignore`，切勿强制 `git add -f`。
