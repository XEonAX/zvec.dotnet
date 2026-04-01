# native/build.ps1 — Build the zvec native shared library on Windows.
# Usage: ./native/build.ps1 [-Debug] [-InstallPrefix <path>]
param(
    [switch]$Debug,
    [string]$InstallPrefix = ""
)

$ErrorActionPreference = "Stop"

$ScriptDir    = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot     = Split-Path -Parent $ScriptDir
$ZvecSource   = Join-Path (Split-Path -Parent $RepoRoot) "zvec"

if ($env:ZVEC_SOURCE_OVERRIDE) { $ZvecSource = $env:ZVEC_SOURCE_OVERRIDE }

if (-not (Test-Path $ZvecSource)) {
    Write-Error "Cannot find zvec source at '$ZvecSource'. Clone the zvec repository alongside zvec.dotnet, or set ZVEC_SOURCE_OVERRIDE."
    exit 1
}

$BuildType    = if ($Debug) { "Debug" } else { "Release" }
if (-not $InstallPrefix) { $InstallPrefix = Join-Path $ScriptDir "output" }

$Arch      = if ([System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture -eq "Arm64") { "arm64" } else { "x64" }
$BuildDir  = Join-Path $ScriptDir "build-win-$Arch-$BuildType"

Write-Host "==> Configuring zvec ($BuildType) ..."
cmake -S $ZvecSource `
      -B $BuildDir `
      -DCMAKE_BUILD_TYPE=$BuildType `
      -DCMAKE_INSTALL_PREFIX=$InstallPrefix `
      -DZVEC_BUILD_SHARED=ON `
      -DZVEC_BUILD_TESTS=OFF `
      -DZVEC_BUILD_EXAMPLES=OFF

Write-Host "==> Building ..."
cmake --build $BuildDir --config $BuildType --parallel

Write-Host "==> Installing to $InstallPrefix ..."
cmake --install $BuildDir --config $BuildType

# Copy the DLL to runtimes/ folder
$Rid          = "win-$Arch"
$RuntimesDir  = Join-Path $RepoRoot "src/ZVec.Native/runtimes/$Rid/native"
New-Item -ItemType Directory -Force -Path $RuntimesDir | Out-Null

Get-ChildItem (Join-Path $InstallPrefix "bin") -Filter "zvec*.dll" | ForEach-Object {
    Write-Host "Copying $($_.FullName) -> $RuntimesDir"
    Copy-Item $_.FullName $RuntimesDir
}

Write-Host ""
Write-Host "==> Done.  Library installed to: $RuntimesDir"
