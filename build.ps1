param(
    [string]$OutPath = (Join-Path $PSScriptRoot "dist\LiteMouseBat.exe")
)

$ErrorActionPreference = "Stop"

$cscCandidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw "Cannot find .NET Framework 4.x csc.exe on this machine."
}

$srcFile = Join-Path $PSScriptRoot "src\LiteMouseBat.cs"
$icoFile = Join-Path $PSScriptRoot "assets\LiteMouseBat.ico"
$outDir = Split-Path -Parent $OutPath
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

Write-Host "Building LiteMouseBat using $csc ..." -ForegroundColor Cyan

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /utf8output `
    /win32icon:"$icoFile" `
    /out:"$OutPath" `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    "$srcFile"

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$fi = Get-Item $OutPath
$hash = (Get-FileHash -Algorithm SHA256 $OutPath).Hash.ToLower()
Write-Host ("Built successfully: {0} ({1:N0} bytes)" -f $fi.FullName, $fi.Length) -ForegroundColor Green
Write-Host ("SHA-256: {0}" -f $hash) -ForegroundColor DarkGray
