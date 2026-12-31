[CmdletBinding(DefaultParameterSetName = 'Sign')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Initialize')]
    [switch]$Initialize,

    [Parameter(Mandatory, ParameterSetName = 'Sign')]
    [ValidateNotNullOrEmpty()]
    [string]$Exe,

    [Parameter(Mandatory, ParameterSetName = 'Sign')]
    [ValidateNotNullOrEmpty()]
    [string]$OutDir
)

$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false)
$csp = [Security.Cryptography.CspParameters]::new(24)
$csp.KeyContainerName = 'baiye24.PathDrop.Release.v1'
# Current user's store. UseExistingKey and UseNonExportableKey are mutually exclusive.
$csp.Flags = [Security.Cryptography.CspProviderFlags]::NoPrompt
if ($Initialize) {
    $csp.Flags = $csp.Flags -bor [Security.Cryptography.CspProviderFlags]::UseNonExportableKey
} else {
    $csp.Flags = $csp.Flags -bor [Security.Cryptography.CspProviderFlags]::UseExistingKey
}

# The CSP reopens a named key if present. Never delete or replace that key.
$rsa = [Security.Cryptography.RSACryptoServiceProvider]::new(3072, $csp)
try {
    if ($rsa.KeySize -ne 3072 -or $rsa.PublicOnly -or $rsa.CspKeyContainerInfo.Exportable) {
        throw 'Expected a non-exportable 3072-bit RSA private key in the release container.'
    }
    $publicKey = $rsa.ToXmlString($false)
    if ($Initialize) {
        $publicKey
        return
    }

    $keyFile = Join-Path $PSScriptRoot '..\src\UpdateKey.xml'
    if ([IO.File]::ReadAllText($keyFile).Trim() -cne $publicKey) {
        throw 'Release key mismatch. Check the Windows account and src\UpdateKey.xml.'
    }

    $source = Get-Item -LiteralPath $Exe
    if ($source -isnot [IO.FileInfo] -or $source.Name -ine 'PathDrop.exe') {
        throw 'Specify the built PathDrop.exe.'
    }
    # Keep the file stable while reading both its version resource and its contents.
    $stream = [IO.File]::OpenRead($source.FullName)
    try {
        $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($source.FullName)
        if ($info.ProductName -cne 'PathDrop' -or
            $info.FileVersion -cnotmatch '\A((?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2})\.0\z') {
            throw 'Expected ProductName PathDrop and FileVersion X.Y.Z.0.'
        }
        $version = $Matches[1]
        $bytes = [IO.File]::ReadAllBytes($source.FullName)
    } finally {
        $stream.Dispose()
    }

    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $hash = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '').ToLowerInvariant()
    } finally {
        $sha.Dispose()
    }
    $line = "PathDrop-windows-x64|$version|$hash"
    $signature = $rsa.SignData($utf8.GetBytes($line), 'SHA256') # RSA PKCS#1 v1.5
    $manifest = $line + [char]10 + [Convert]::ToBase64String($signature) + [char]10

    $directory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
    [void][IO.Directory]::CreateDirectory($directory)
    $binaryPath = Join-Path $directory 'PathDrop.exe'
    $manifestPath = Join-Path $directory 'PathDrop.update'
    if ($source.FullName -ine $binaryPath) {
        [IO.File]::WriteAllBytes($binaryPath, $bytes)
    }
    [IO.File]::WriteAllText($manifestPath, $manifest, $utf8)
    Get-Item -LiteralPath $binaryPath, $manifestPath
} finally {
    $rsa.Dispose()
}
