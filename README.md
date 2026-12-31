<p align="center">
  <img src="docs/pathdrop.png" alt="PathDrop" width="80">
</p>

# PathDrop · 拖入文件，只引用路径

在 Windows 资源管理器里选中文件或文件夹，拖到 Codex 桌面端输入框。看到蓝色 **「只传路径」** 后松手，PathDrop 会把本地路径作为文字引用插入草稿。你可以接着输入需求，自己决定何时发送。

[下载 Windows x64 版](https://github.com/baiye24/PathDrop/releases/download/v2.2.1/PathDrop-v2.2.1-windows-x64.zip) · [AI 自动安装](#ai-自动安装) · [手动安装](#手动安装) · [更新和卸载](#更新和卸载)

> [!IMPORTANT]
> 如果只看到客户端的「松开即可添加」，请按 **Esc** 取消。此时 PathDrop 可能没有接管拖放，松开鼠标可能添加原始附件。首次使用建议用一个无敏感内容的文件确认效果。

## AI 自动安装

把下面整段复制给能操作本机的 Codex。需要 Windows 11 x64、本地 Codex 桌面端以及支持 `codex plugin` 的 CLI。Git 安装需要本机能访问 GitHub。

```text
请在我的 Windows 电脑上安装 https://github.com/baiye24/PathDrop 的 v2.2.1 版。
先检查是否已装 PathDrop 或已有同名插件市场，避免重复安装、替换其他来源或覆盖已有自启副本。
优先使用 Codex 桌面端自带的 codex.exe。按仓库 README 运行以下命令。
codex plugin marketplace add https://github.com/baiye24/PathDrop.git --ref v2.2.1
codex plugin add pathdrop@baiye24-pathdrop --json
codex plugin list --marketplace baiye24-pathdrop --json
没有 Git 时用该版本 Release 的 Windows ZIP，校验 SHA256SUMS.txt 后按 README 本地安装。
确认版本、启用状态及安装路径，核对 bin\PathDrop.exe 的 SHA-256 和 hooks/hooks.json。
校验通过后，如未运行，请用已安装的 PathDrop.exe --session 启动当前会话，不自动开启登录自启。
不要代我信任 Hook，不改安全策略、代理或其他插件。告诉我如何审核 Hook、打开控制面板及确认成功接管。
```

如果 Codex 提示审核启动命令，请在 **设置 → Hooks** 中查看 PathDrop 的 `SessionStart`，确认它只启动插件目录内的程序后自行决定是否信任。插件升级后可能再次要求审核。[官方 Hooks 说明](https://learn.chatgpt.com/docs/hooks)

## 使用效果

例如，拖入 `D:\项目资料\年度报告.pdf` 后，支持本地引用的编辑器可以只显示文件名。若客户端不接受富文本，草稿中可能出现下面的文字。

```text
🔹[年度报告.pdf](<D:/项目资料/年度报告.pdf>) 请帮我核对第三页的数据。
```

| 功能 | 使用方式 |
| --- | --- |
| 文件和文件夹 | 支持多选、中文和带空格的本地路径。文件夹只传目录路径，不展开内容。 |
| 引用显示 | 优先插入富文本本地引用。具体颜色、标签和图标由客户端决定。 |
| 暂停和恢复 | 打开 PathDrop 控制面板后可暂停接收，临时使用原生附件入口。完成后记得恢复。 |
| 后台运行 | 无托盘图标。同一 Windows 登录会话仅运行一个实例，关闭面板后继续接收。 |
| 窗口重建 | 客户端隐藏或重开后，后台程序重新查找可用窗口。 |
| 可选登录启动 | 在控制面板勾选「随 Windows 登录启动」。适合需要在第一条消息就拖入文件的人。 |

## 手动安装

### 方法一 · 安装 Codex 插件

在 PowerShell 中运行以下命令。安装结果的 `installedPath` 指向插件目录。

```powershell
codex plugin marketplace add https://github.com/baiye24/PathDrop.git --ref v2.2.1
codex plugin add pathdrop@baiye24-pathdrop --json
codex plugin list --marketplace baiye24-pathdrop --json
```

若找不到 `codex`，或 PATH 中的 CLI 不支持插件，可用下面的 PowerShell 命令定位微软商店版自带的 CLI。将上面每行开头的 `codex` 换成 `& $cli`。

```powershell
$cli = Join-Path (Get-AppxPackage -Name OpenAI.Codex).InstallLocation 'app\resources\codex.exe'
& $cli plugin --help
```

在插件目录中双击 `bin\PathDrop.exe` 打开控制面板。会话启动钩子在新建、恢复或派生会话时尝试静默运行程序，可能晚于第一次拖动。手动启动或选择登录自启可以提前接收。

### 方法二 · 下载 ZIP

1. 在 [v2.2.1 发布页](https://github.com/baiye24/PathDrop/releases/tag/v2.2.1) 下载 `PathDrop-v2.2.1-windows-x64.zip` 和 `SHA256SUMS.txt`。用 `Get-FileHash .\PathDrop-v2.2.1-windows-x64.zip -Algorithm SHA256` 对照校验文件。
2. 将 ZIP 解压到固定的个人目录。若只想使用拖放功能，核对程序后直接打开 `plugins\pathdrop\bin\PathDrop.exe`。
3. 没有 Git 也能装成插件。在解压后含 `.agents` 的目录中运行下列命令，并保留该目录。两个安装方法任选其一。

```powershell
codex plugin marketplace add .
codex plugin add pathdrop@baiye24-pathdrop --json
codex plugin list --marketplace baiye24-pathdrop --json
```

### 验证和排查

- 在控制面板看到「已就绪」后，从资源管理器拖一个本地文件。在蓝色「只传路径」出现后，把鼠标放在输入文字的位置松开，等引用出现再移动鼠标。确认草稿中没有新增原生附件。
- 若只看到原生提示，按 Esc，检查 PathDrop 是否正在运行、是否已暂停。若面板提示等待窗口，恢复客户端窗口，并检查两个程序是否以相同权限运行。
- 如果已接管却没有插入引用，请在实际可打字的区域再试。无法识别输入区时，程序会放弃插入。也可以在资源管理器中用 Ctrl + Shift + C 复制路径，粘贴为普通文字。
- 历史本地版 `pathdrop@pathdrop-local` 与本仓库不同名。已经在用旧市场时，先决定是否迁移，避免两套会话启动钩子并存。

## 隐私与适用范围

PathDrop 是社区开发的 Windows 本地工具。Codex 插件负责启动，桌面程序负责拖放。它会按进程名和窗口类型识别 Codex、ChatGPT 桌面窗口，可能同时覆盖多个对话和其他编辑区。请只在目标输入框松手。网页版、macOS、Linux 和远程文件拖放不在本版支持范围内。

- 成功接管时，程序只向 Windows 请求文件路径列表，重新构造 HTML 和纯文字，不转交原始文件对象。它不读取被拖文件的内容，不访问剪贴板，不记录拖入路径，不发起网络请求，也不会按下发送键。
- 程序使用 Windows 辅助功能接口识别输入区域。富文本投递失败时，可能将焦点移到已确认的编辑区，在松手位置模拟点击并输入路径文字。
- **路径本身会随消息发送**，其中可能包含用户名或项目名。你要求 AI 读取本地文件时，后续读取的内容可能进入会话。云端或远程环境不一定能访问本机路径。
- 登录自启由用户主动勾选。程序会复制自身到 `%LOCALAPPDATA%\Programs\PathDrop\PathDrop.exe`，并写入当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `PathDrop` 项。取消勾选会移除该项。

## 更新和卸载

1. 再次打开程序，在控制面板取消登录自启，然后点「退出程序」。仅关闭面板不会退出。
2. 如果安装了插件，用安装时的 CLI 执行以下命令。只使用独立程序的用户跳过此步。
3. 如果曾使用登录自启，确认退出后可移除上文所列的独立副本。更新时从新版本打开程序并重新勾选，旧自启副本不会随插件升级。

```powershell
codex plugin remove pathdrop@baiye24-pathdrop
codex plugin marketplace remove baiye24-pathdrop
```

## 源码与校验

- [插件清单](plugins/pathdrop/.codex-plugin/plugin.json) · [启动命令](plugins/pathdrop/hooks/hooks.json) · [拖放实现](src/PathDrop.cs) · [程序校验值](SHA256SUMS)
- 预编译程序适用于 Windows x64，使用 .NET Framework 4.8 和 WPF。程序未做商业代码签名。校验值用于核对版本和下载完整性。
- 在仓库根目录执行 `.\src\build.ps1`，生成 `src\PathDrop.exe`。构建脚本使用 Windows 自带的 .NET Framework 64 位 C# 编译器。仓库内已包含图标，生成图标的源码见 [Build-PathDropIcon.ps1](src/Build-PathDropIcon.ps1)。
- 本仓库分发的 v2.2.1 程序 SHA-256 为 `BD743116EF304743DFE16C2454A88449A7DC3DF7FCFA2CE585CE0871D0D0396C`。本地重编译的文件可能因构建时间等因素产生不同的校验值。
