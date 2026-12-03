$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$sources = Get-ChildItem (Join-Path $root "src") -Filter "*.cs" | ForEach-Object { $_.FullName }
if (-not $sources -or $sources.Count -eq 0) {
    throw "No C# source files found under src\"
}

$outExe = Join-Path $root "EdgeHub.exe"
$manifest = Join-Path $root "app.manifest"
$iconFile = Join-Path $root "app.ico"

$args = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/utf8output",
    "/win32manifest:$manifest",
    "/win32icon:$iconFile",
    "/out:$outExe",
    "/reference:$fx\System.Windows.Forms.dll",
    "/reference:$fx\System.Drawing.dll",
    "/reference:$fx\System.Web.Extensions.dll",
    "/reference:$fx\System.Core.dll",
    "/reference:$fx\System.dll"
) + $sources

Write-Host "Compiling EdgeHub.exe..."
& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $outExe"
