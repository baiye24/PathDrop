param([string]$Destination = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$references = 'WindowsBase','PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes' |
    ForEach-Object { '/r:' + (Join-Path $framework "WPF\$_.dll") }
$out = Join-Path $Destination 'PathDrop.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    & (Join-Path $framework 'csc.exe') /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 /win32manifest:PathDrop.manifest /win32icon:PathDrop.ico /resource:UpdateKey.xml,PathDrop.UpdateKey.xml /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll @references "/out:$out" PathDrop.cs Updates.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    Get-Item -LiteralPath $out
} finally {
    Pop-Location
}
