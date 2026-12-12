param(
    [string]$Version = "1.0.0",
    [switch]$SelfContained,
    [string]$InstallerSuffix = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "SunloginHelper\SunloginHelper.csproj"
$publishDir = Join-Path $root "publish"
$outputDir = Join-Path $root "setup"

New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null

Write-Host "Cleaning previous build outputs..."
dotnet clean $project -c Release --nologo | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "dotnet clean failed with exit code $LASTEXITCODE"
}

if ($SelfContained) {
    Write-Host "Publishing WPF app (self-contained single file)..."
    dotnet publish $project -c Release -r win-x64 --self-contained true `
        -p:Version=$Version `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $publishDir
} else {
    Write-Host "Publishing WPF app (framework-dependent single file)..."
    dotnet publish $project -c Release -r win-x64 --self-contained false `
        -p:Version=$Version `
        -p:PublishSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $publishDir
}
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$iscc = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    $found = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($found) { $iscc = $found.Source }
}
if (-not $iscc) {
    throw "Inno Setup 6 ISCC.exe not found."
}

$iss = Join-Path $root "Installer\SunloginHelper.iss"
Write-Host "Building installer with Inno Setup..."
& $iscc $iss "/DAppVersion=$Version" "/DAppNameSuffix=$InstallerSuffix" "/DPublishDir=$publishDir" "/DOutputDir=$outputDir"
if ($LASTEXITCODE -ne 0) {
    throw "ISCC.exe failed with exit code $LASTEXITCODE"
}

Get-ChildItem -Path $outputDir -Filter "*.exe" | ForEach-Object {
    Write-Host "Installer: $($_.FullName)"
}
