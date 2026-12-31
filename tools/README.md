# PathDrop 更新签发

在 Windows PowerShell 5.1 或 PowerShell 7 中，从仓库根目录执行。每个版本都需要用原签发账户签名。

## 每次发布

1. 同步更新 `src/PathDrop.cs`、`src/PathDrop.manifest` 和 `plugins/pathdrop/.codex-plugin/plugin.json` 的版本。成品的 `ProductName` 必须为 `PathDrop`，`FileVersion` 必须为 `X.Y.Z.0`，插件版本为 `X.Y.Z`。每次发布都递增版本号。
2. 构建并签发最终的 x64 程序。若另有程序签名步骤，应在生成更新清单前完成。脚本会覆盖输出目录里的同名文件。

   ```powershell
   .\src\build.ps1
   .\tools\Sign-Update.ps1 -Exe .\src\PathDrop.exe -OutDir .\release
   Copy-Item .\release\PathDrop.exe .\plugins\pathdrop\bin\PathDrop.exe -Force
   $hash = (Get-FileHash .\release\PathDrop.exe -Algorithm SHA256).Hash.ToLowerInvariant()
   [IO.File]::WriteAllText((Join-Path $PWD 'SHA256SUMS'), "$hash  plugins/pathdrop/bin/PathDrop.exe`n", [Text.UTF8Encoding]::new($false))
   ```

3. 提交构建结果和校验文件，使用与清单版本一致的 Git 标签 `vX.Y.Z` 创建 GitHub Release 草稿。将同一次签发生成的 **PathDrop.exe 和 PathDrop.update** 以原文件名上传到该版本，同时提供含插件目录和市场清单的 Windows ZIP 和 `SHA256SUMS.txt`。核对附件后发布为最新正式版。程序有任何变化都要重新签发，不能混用不同构建的文件。

清单为 UTF-8 无 BOM 文本，使用 LF 换行。第一行是 `PathDrop-windows-x64|X.Y.Z|SHA256`，其中 SHA256 为下载用 EXE 的 64 位小写十六进制摘要。第二行是仅对第一行字节（不含换行）生成的 RSA-3072 / SHA-256 / PKCS#1 v1.5 签名，采用 Base64 编码。

## 仅首次建立签发身份

仅在项目首次启用签名且尚无受信公钥时执行。已有 `src/UpdateKey.xml` 的项目直接使用上面的发布流程。

```powershell
$keyFile = Join-Path $PWD 'src\UpdateKey.xml'
if (Test-Path -LiteralPath $keyFile) { throw 'UpdateKey.xml already exists.' }
$publicKey = .\tools\Sign-Update.ps1 -Initialize
if ($publicKey) {
    [IO.File]::WriteAllText($keyFile, $publicKey, [Text.UTF8Encoding]::new($false))
}
```

将公钥文件纳入版本控制，确保客户端构建时使用这份公钥。`-Initialize` 使用当前 Windows 用户的 CSP 容器 `baiye24.PathDrop.Release.v1`，存在时复用，只向标准输出写入公钥 XML。常规签发只打开已有密钥，并核对仓库中的公钥。找不到密钥或公钥不匹配时，先检查签发电脑和 Windows 用户配置文件，勿随意重新初始化。

私钥不可导出。保留原签发环境，并限制对该账户的访问。若私钥丢失，旧客户端无法自动信任新密钥。需通过可信渠道分发内置新公钥的安装版本，由用户手动迁移后才能恢复自动更新。
