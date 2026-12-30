#requires -Version 5.1
<#
.Build 503token Workstation Status Widget from source.
Requires: Python 3 with requirements.txt installed, and Windows .NET Framework 4.x.
#>
[CmdletBinding()]
param(
    [string]$Python = "python"
)

$ErrorActionPreference = "Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
    & $Python .\make_logo.py
    if ($LASTEXITCODE -ne 0) { throw "make_logo.py failed with exit code $LASTEXITCODE" }

    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (-not (Test-Path -LiteralPath $csc)) {
        $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
    }
    if (-not (Test-Path -LiteralPath $csc)) { throw "csc.exe (.NET Framework 4.x) was not found." }

    New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot "build") | Out-Null
    $outExe = Join-Path $PSScriptRoot "build\503token-status-widget.exe"
    & $csc /nologo /target:winexe /codepage:65001 /optimize+ /debug- /platform:anycpu `
        "/out:$outExe" `
        "/win32manifest:$PSScriptRoot\app.manifest" `
        "/win32icon:$PSScriptRoot\app.ico" `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
        "$PSScriptRoot\StatusWidget.cs"
    if ($LASTEXITCODE -ne 0) { throw "csc.exe failed with exit code $LASTEXITCODE" }
    Write-Host "Built: $outExe"
}
finally {
    Pop-Location
}
