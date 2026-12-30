param(
    [switch]$AllowMissingDisplay,
    [string]$OutFile = ""
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$assets = Join-Path $root 'assets'
$src = Join-Path $root 'src'
$build = Join-Path $root 'build'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $build, $dist | Out-Null

$displayEfi = Join-Path $assets 'display\BOOTX64.EFI'
$placeholderMarker = $displayEfi + '.placeholder'
$isPlaceholder = $false
if (Test-Path -LiteralPath $placeholderMarker) {
    if (-not $AllowMissingDisplay) {
        throw "Display EFI is only a placeholder. Replace assets\display\BOOTX64.EFI with the real binary and delete the .placeholder marker."
    }
    $isPlaceholder = $true
}
elseif (-not (Test-Path -LiteralPath $displayEfi)) {
    if (-not $AllowMissingDisplay) {
        throw "Missing assets\display\BOOTX64.EFI (display unlock EFI). Obtain it before building."
    }
    Write-Warning "display EFI missing; creating placeholder build (NOT RELEASABLE)"
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $displayEfi) | Out-Null
    [IO.File]::WriteAllBytes($displayEfi, (New-Object byte[] 544768))
    [IO.File]::WriteAllText($placeholderMarker, 'placeholder')
    $isPlaceholder = $true
}

$assetsZip = Join-Path $build 'assets.zip'
if (Test-Path -LiteralPath $assetsZip) { Remove-Item -LiteralPath $assetsZip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($assets, $assetsZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Write-Output ("assets.zip: " + (Get-Item $assetsZip).Length + " bytes")

if (-not $OutFile) {
    $name = if ($isPlaceholder) { 'CMP30HX-Unlocker-AllInOne-dev.exe' } else { 'CMP30HX-Unlocker-AllInOne.exe' }
    $OutFile = Join-Path $dist $name
}
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw "csc.exe not found: $csc" }

$sourceFiles = Get-ChildItem -LiteralPath $src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/codepage:65001',
    ('/win32manifest:' + (Join-Path $root 'app.manifest')),
    ('/win32icon:' + (Join-Path $assets 'app.ico')),
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Drawing.dll',
    '/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll',
    ('/resource:' + $assetsZip + ',CMP30HX.assets.zip'),
    ('/out:' + $OutFile)
) + $sourceFiles
& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { throw "csc failed: exit $LASTEXITCODE" }
Write-Output ("built: " + $OutFile + " (" + (Get-Item $OutFile).Length + " bytes)")
Write-Output ("sha256: " + (Get-FileHash -LiteralPath $OutFile -Algorithm SHA256).Hash)
