<p align="center">
  <img src="docs/pathdrop.png" alt="PathDrop" width="80">
</p>

# PathDrop · 在 Codex 和 Antigravity 中拖入本地路径

在 Windows 资源管理器里选中文件或文件夹，拖到 Codex 或 Antigravity 桌面端的消息输入框。看到蓝色 **「只传路径」** 后松手，PathDrop 会把本地路径作为文字引用插入草稿。你可以接着输入需求，自己决定何时发送。

[下载最新正式版](https://github.com/baiye24/PathDrop/releases/latest) · [AI 自动安装](#ai-自动安装) · [在 Antigravity 中使用](#在-antigravity-中使用) · [手动安装](#手动安装) · [更新和卸载](#更新和卸载)

**新装首次运行默认开启「随 Windows 登录启动」**。安装后即可使用，下次登录也无需先打开对话。想关闭时，双击 `PathDrop.exe`，取消勾选即可。升级保留现有选择。

**已经装过 PathDrop？** 双击原来的 `PathDrop.exe` 打开控制面板。两个客户端共用同一个后台程序，升级后无需再装 Antigravity 扩展。

| 控制面板显示 | 如何获得 Antigravity 支持 |
| --- | --- |
| 已勾选自动更新 | 保持程序运行，关闭面板。下次检查到新版后，等拖放结束就会自动切换。 |
| 有「立即检查」按钮 | 想马上更新就点它。即使关闭了自动更新，也可以手动安装新版。 |
| 没有「立即检查」按钮 | 这类旧版没有更新器。用下方提示词完成[一次性升级](#旧版一次性升级)，之后即可自动更新。 |

> [!IMPORTANT]
> **没有看到蓝色「只传路径」就按 Esc 取消。** 如果只看到客户端的「松开即可添加」等原生提示，松开鼠标可能添加原始附件。首次使用建议用一个无敏感内容的文件确认效果。

## AI 自动安装

把下面这段话发给能操作本机的 AI 助手。首次安装和旧版升级都适用。新装默认开启登录自启和自动更新，两项均可在控制面板单独关闭。

```text
请在我的 Windows 电脑上安装或更新 PathDrop，让 Codex 和 Antigravity 桌面端拖入文件时只引用本地路径。
仓库 https://github.com/baiye24/PathDrop
按 README 检查现有安装和实际运行版本。已有更新器就优先用它，否则从 GitHub Releases 获取最新正式版，校验后安装。已是最新版就跳过。
两个客户端共用一个后台程序。仅使用 Antigravity 时安装独立程序即可，无需安装 Codex 或额外扩展。
校验后立即启动 PathDrop。新装默认随当前 Windows 用户登录启动，升级保留原有自启和自动更新偏好。核对运行版本及自启状态，告诉我如何关闭自启和验证拖放。如需审核 Hook，请由我自行审核。
```

**给安装助手的说明**　先检查已有插件、市场来源、运行版本及自启副本。新装按[手动安装](#手动安装)执行，已有版本见[更新和卸载](#更新和卸载)。新装的程序、插件和校验值应来自同一正式版。核对 `SHA256SUMS.txt` 后，若程序尚未运行，请执行已校验的 `PathDrop.exe --session`。仅安装插件或解压文件还不会创建启动项。首次运行由程序登记当前用户的登录启动项，安装助手无需额外创建快捷方式或计划任务。

如果 Codex 提示审核启动命令，请在 **设置 → Hooks** 中查看 PathDrop 的 `SessionStart`，确认它只启动插件目录内的程序后自行决定是否信任。插件升级后可能再次要求审核。[官方 Hooks 说明](https://learn.chatgpt.com/docs/hooks)

## 使用效果

例如，拖入 `D:\项目资料\年度报告.pdf` 后，支持本地引用的编辑器可以只显示文件名。若客户端不接受富文本，草稿中可能出现下面的文字。

```text
🔹[年度报告.pdf](<D:/项目资料/年度报告.pdf>) 请帮我核对第三页的数据。
```

| 功能 | 使用方式 |
| --- | --- |
| 文件和文件夹 | 支持多选、中文和带空格的本地路径。文件夹只传目录路径，不展开内容。 |
| 引用显示 | Codex 优先插入富文本引用。Antigravity 直接显示带 🔹 的文件名和完整路径。 |
| 暂停和恢复 | 打开 PathDrop 控制面板后可暂停接收，临时使用原生附件入口。完成后记得恢复。 |
| 后台运行 | 无托盘图标。同一 Windows 登录会话仅运行一个实例，关闭面板后继续接收。 |
| 窗口重建 | 客户端隐藏或重开后，后台程序重新查找可用窗口。 |
| 登录自启 | 新装首次启动默认开启。手动关闭后，重开程序或自动升级都会保留关闭状态。 |

### 在 Antigravity 中使用

只使用 Antigravity 时，按下方[独立运行说明](#独立运行或下载-zip)启动独立程序即可，无需安装 Git 或 Codex。首次运行后，默认在当前用户登录时自动启动。

看到蓝色「只传路径」后，在消息框里可打字的那一行松手。PathDrop 检查当前窗口、控件及焦点后，按上面的示例写入带 🔹 的文件名和完整路径。不会向 Antigravity 转交拖放对象。支持多选，搜索框、模型选择器等其他控件不会收到路径。要使用客户端原生拖放，请先在 PathDrop 控制面板暂停接收。

已在 Windows 桌面版 Antigravity 2.43.1 中文界面的新对话草稿验证。其他语言和版本的控件名称可能不同。若无法识别消息输入框，程序会取消插入。客户端内部文件树、浏览器及跨客户端拖动不在验证范围内。

## 手动安装

### 方法一 · 安装 Codex 插件

适用于 Windows 11 x64。首次安装需要 Git 和支持 `codex plugin` 的 CLI。以下 PowerShell 命令会查询 [GitHub 最新正式版](https://github.com/baiye24/PathDrop/releases/latest)，并在本次安装中固定到该发布标签。安装结果的 `installedPath` 指向插件目录。

```powershell
$release = Invoke-RestMethod 'https://api.github.com/repos/baiye24/PathDrop/releases/latest' -ErrorAction Stop
$tag = $release.tag_name
if (-not $tag -or $release.draft -or $release.prerelease) { throw 'No stable release found' }
codex plugin marketplace add https://github.com/baiye24/PathDrop.git --ref "$tag"
if ($LASTEXITCODE -ne 0) { throw 'Could not add the marketplace' }
$install = codex plugin add pathdrop@baiye24-pathdrop --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$install.installedPath) { throw 'Could not install PathDrop' }
$exe = Join-Path $install.installedPath 'bin\PathDrop.exe'
$asset = $release.assets | Where-Object { $_.name -eq 'PathDrop.exe' }
$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256 -ErrorAction Stop).Hash
if ($asset.digest -ne "sha256:$hash") { throw 'Release checksum mismatch' }
Start-Process -FilePath $exe -ArgumentList '--session' -WindowStyle Hidden
codex plugin list --marketplace baiye24-pathdrop --json
```

若找不到 `codex`，或 PATH 中的 CLI 不支持插件，可用下面的 PowerShell 命令定位微软商店版自带的 CLI。将上面三处作为命令使用的 `codex` 替换为 `& $cli`，包括 `$install =` 后面的那一处。

```powershell
$cli = Join-Path (Get-AppxPackage -Name OpenAI.Codex).InstallLocation 'app\resources\codex.exe'
& $cli plugin --help
```

上面的命令会校验程序、立即启动并触发首次配置。双击插件目录中的 `bin\PathDrop.exe` 可打开控制面板。登录自启和 Codex 的会话启动钩子相互独立。即使关闭登录自启，已启用的会话钩子仍可在新建或恢复会话时启动程序。

### 独立运行或下载 ZIP

**独立运行**　从[最新正式版](https://github.com/baiye24/PathDrop/releases/latest)下载 `PathDrop.exe` 和 `SHA256SUMS.txt`，将程序保存到固定的个人目录。在该目录运行 `Get-FileHash -LiteralPath .\PathDrop.exe -Algorithm SHA256`，与校验文件中名称为 `PathDrop.exe` 的一行核对。匹配后双击程序，关闭面板即可在后台运行。无需手动下载更新清单。

**完整插件包**　如果需要本地插件市场或源码，可以选择 ZIP。

1. 打开[最新正式版](https://github.com/baiye24/PathDrop/releases/latest)，在 Assets 中下载 Windows x64 插件 ZIP 和同一版本的校验文件。用 PowerShell 命令 `Get-FileHash -LiteralPath "下载的 ZIP 路径" -Algorithm SHA256` 对照校验值。不要选 GitHub 自动生成的 Source code 压缩包。
2. 将 ZIP 解压到固定的个人目录。核对程序后，双击运行一次 `plugins\pathdrop\bin\PathDrop.exe`。
3. 需要注册为 Codex 插件时，在解压后含 `.agents` 的目录中运行下列命令，并保留该目录。仅使用 Antigravity 的用户跳过此步。

```powershell
codex plugin marketplace add .
codex plugin add pathdrop@baiye24-pathdrop --json
codex plugin list --marketplace baiye24-pathdrop --json
```

### 验证和排查

- 在控制面板看到「已就绪」后，从资源管理器拖一个本地文件。在蓝色「只传路径」出现后，把鼠标放在输入文字的位置松开，等引用出现再移动鼠标。确认草稿中没有新增原生附件。
- 登录后未自动启动时，检查面板的「随 Windows 登录启动」及任务管理器「启动应用」中的 PathDrop 状态。程序不会绕过 Windows 的禁用设置。
- 若只看到原生提示，按 Esc，检查 PathDrop 是否正在运行、是否已暂停。若面板提示等待窗口，恢复客户端窗口，并检查两个程序是否以相同权限运行。
- 如果已接管却没有插入引用，请在实际可打字的区域再试。无法识别输入区时，程序会放弃插入。也可以在资源管理器中用 Ctrl + Shift + C 复制路径，粘贴为普通文字。
- 历史本地版 `pathdrop@pathdrop-local` 与本仓库不同名。已经在用旧市场时，先决定是否迁移，避免两套会话启动钩子并存。

## 隐私与适用范围

PathDrop 是社区开发的 Windows 本地工具。Codex 插件负责启动，桌面程序负责拖放。它会按进程名和窗口类型识别 Codex、ChatGPT 和 Antigravity 桌面窗口，可能同时覆盖多个对话和其他编辑区。请只在目标输入框松手。网页版、macOS、Linux 和远程文件拖放不在本版支持范围内。

- 成功接管时，程序只向 Windows 请求文件路径列表，重新构造 HTML 和纯文字，不转交原始文件对象。它不读取被拖文件的内容，不访问剪贴板，不记录拖入路径，也不会按下发送键。
- PathDrop 仅在检查和下载更新时联网。向 GitHub 发出的请求包含程序版本，不包含拖入的路径或文件内容。关闭自动更新后，只有点击「立即检查」才会发起新的更新检查。
- 程序使用 Windows 辅助功能接口识别输入区域。在 Antigravity 中或其他客户端富文本投递失败时，可能将焦点移到已确认的编辑区，在松手位置模拟点击并输入路径文字。
- **路径本身会随消息发送**，其中可能包含用户名或项目名。你要求 AI 读取本地文件时，后续读取的内容可能进入会话。云端或远程环境不一定能访问本机路径。
- 新装首次运行默认随当前 Windows 用户登录启动。程序会复制自身到 `%LOCALAPPDATA%\Programs\PathDrop\PathDrop.exe`，并写入当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `PathDrop` 项。取消勾选会移除该项。程序只初始化一次，不会反复写回已移除的启动项。自动升级沿用现状。手动换版时，如果旧版没有留下设置、自启副本或启动项，程序会按新装处理。

## 更新和卸载

### 自动更新

双击原来的 `PathDrop.exe` 打开控制面板。取消勾选 **「自动检查并安装 GitHub 正式版」** 即可关闭自动更新。即使关闭，也可点 **「立即检查」** 手动检查并安装新版。

- 默认在启动约 30 秒后检查。距上次成功检查不足 24 小时则跳过。联网失败时当前版本继续运行，约 4 小时后重试。
- 程序从本仓库 [GitHub 最新正式版](https://github.com/baiye24/PathDrop/releases/latest) 获取 `PathDrop.update`，先用内置公钥验证 RSA-3072 签名，再下载指定版本的 `PathDrop.exe` 并核对 SHA-256 和文件版本。校验失败则保留当前版本。
- 新版缓存在 `%LOCALAPPDATA%\PathDrop\updates\<版本>\PathDrop.exe`。自动更新会等控制面板关闭、拖放和路径插入结束后再切换，保留配置和暂停状态。以后从原入口启动时会优先运行已验证的新版，无需修改登录自启命令或 Hook。
- **实际运行版本以控制面板标题为准。** 客户端缓存的插件清单可能仍显示初装版本。自动更新只更新桌面程序，插件包或 Hook 变更仍需手动安装并审核。

### 旧版一次性升级

若控制面板里没有「立即检查」，请再发一次[安装提示词](#ai-自动安装)，或按以下步骤升级一次。已带更新器的版本可直接通过[自动更新](#自动更新)获得 Antigravity 支持，不需要卸载插件或重设自启。

1. 先下载并校验新版，保留旧版用于回退。记下原有配置和登录自启状态，在旧版控制面板点「退出程序」。仅关闭面板不会退出。
2. 插件用户确认市场来自本仓库后，用下方卸载命令移除旧插件和专用市场，再按[手动安装](#手动安装)安装最新正式版。独立程序用户直接打开已解压的新版。保留原有配置，不移除其他来源的同名市场。
3. 若之前已开启登录自启，在新版面板中取消勾选后重新勾选一次，替换旧自启副本。原先未开启的请确认仍为关闭状态。核对面板标题和自启状态。

### 卸载

在控制面板取消登录自启并点「退出程序」。从本仓库安装插件的用户执行以下命令，独立程序用户跳过。

```powershell
codex plugin remove pathdrop@baiye24-pathdrop
codex plugin marketplace remove baiye24-pathdrop
```

确认退出后，可删除解压目录、自启副本 `%LOCALAPPDATA%\Programs\PathDrop\PathDrop.exe` 和缓存目录 `%LOCALAPPDATA%\PathDrop\updates`。若要完全重置偏好，删除注册表 `HKCU\Software\PathDrop` 下的 `AutoUpdate`、`LastCheckUtc`、`ActiveRelease` 和 `LoginStartInitialized` 四个值。重新全新安装后将再次默认开启登录自启。

## 源码与校验

- [插件清单](plugins/pathdrop/.codex-plugin/plugin.json) · [启动命令](plugins/pathdrop/hooks/hooks.json) · [拖放实现](src/PathDrop.cs) · [更新实现](src/Updates.cs) · [更新签发说明](tools/README.md) · [程序校验值](SHA256SUMS)
- 预编译程序适用于 Windows x64，使用 .NET Framework 4.8 和 WPF。程序未做商业代码签名。校验值用于核对版本和下载完整性。
- 在仓库根目录执行 `.\src\build.ps1`，生成 `src\PathDrop.exe`。构建脚本使用 Windows 自带的 .NET Framework 64 位 C# 编译器。仓库内已包含图标，生成图标的源码见 [Build-PathDropIcon.ps1](src/Build-PathDropIcon.ps1)。
- 使用 `Get-FileHash -LiteralPath "程序路径" -Algorithm SHA256`，对照所安装发布标签下的 `SHA256SUMS` 或同版发布页的校验文件。自行编译的文件可能因构建时间等因素产生不同的校验值。
