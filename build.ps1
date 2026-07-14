param(
    [switch]$SkipTests,
    [switch]$SkipInstaller
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$publish = Join-Path $root 'artifacts\publish'
$installerOutput = Join-Path $root 'artifacts\installer'

if (-not $SkipTests) {
    dotnet test (Join-Path $root 'AccountManager.slnx') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}

dotnet publish (Join-Path $root 'src\AccountManager\AccountManager.csproj') `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $publish
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

if ($SkipInstaller) {
    Write-Host "Published app: $publish"
    return
}

$iscc = Get-Command 'iscc.exe' -ErrorAction SilentlyContinue
if (-not $iscc) {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
    )
    $isccPath = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
} else {
    $isccPath = $iscc.Source
}

if (-not $isccPath) {
    throw 'Inno Setup 6 is required to build the installer. Install JRSoftware.InnoSetup with winget, then run this script again.'
}

New-Item -ItemType Directory -Force -Path $installerOutput | Out-Null
& $isccPath (Join-Path $root 'installer\AccountManager.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
Write-Host "Installer: $installerOutput\AccountManager-Setup.exe"
