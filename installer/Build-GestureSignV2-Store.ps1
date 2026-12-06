[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('x64','ARM64')][string]$Architecture,
    [Parameter(Mandatory)][string]$RuntimeRoot,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [ValidatePattern('^11\.0\.\d+$')][string]$RuntimeVersion = '11.0.0'
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$runtimeSource = (Resolve-Path -LiteralPath $RuntimeRoot).Path
$output = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $output) {
    throw "Use a new output directory: $output"
}
$rid = "win-$($Architecture.ToLowerInvariant())"
$assertArchitecture = Join-Path $repo 'tools\Assert-PeArchitecture.ps1'
foreach ($file in @('dotnet.exe', "host\fxr\$RuntimeVersion\hostfxr.dll",
        "shared\Microsoft.NETCore.App\$RuntimeVersion\coreclr.dll")) {
    & $assertArchitecture -Path (Join-Path $runtimeSource $file) -Architecture $Architecture
}
$desktopFramework = "shared\Microsoft.WindowsDesktop.App\$RuntimeVersion"
if (!(Test-Path -LiteralPath (Join-Path $runtimeSource "$desktopFramework\System.Windows.Forms.dll"))) {
    throw "Missing the $Architecture .NET Desktop Runtime $RuntimeVersion in $runtimeSource"
}

$runtime = Join-Path $output 'runtime'
$null = New-Item -ItemType Directory -Path $runtime
foreach ($folder in @("host\fxr\$RuntimeVersion", "shared\Microsoft.NETCore.App\$RuntimeVersion", $desktopFramework)) {
    $destination = Join-Path $runtime $folder
    $null = New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force
    Copy-Item -LiteralPath (Join-Path $runtimeSource $folder) -Destination $destination -Recurse
}
foreach ($file in 'dotnet.exe', 'LICENSE.txt', 'ThirdPartyNotices.txt') {
    Copy-Item -LiteralPath (Join-Path $runtimeSource $file) -Destination $runtime
}

$build = @('-c', 'Release', '-r', $rid, '--self-contained', 'false',
    "-p:Platform=$Architecture", "-p:PlatformTarget=$Architecture", '-m:1', '-nr:false')
$backend = Join-Path $output 'backend'
$daemonProject = Join-Path $repo 'GestureSign.Daemon\GestureSign.Daemon.csproj'
& dotnet publish $daemonProject @build -o $backend '-p:AppHostDotNetSearch=AppRelative' '-p:AppHostRelativeDotNet=../DotNet'
if ($LASTEXITCODE -ne 0) { throw "Store backend publish failed ($LASTEXITCODE)." }
& (Join-Path $repo 'tools\Test-BackendArchitecture.ps1') -PackagePath $backend -Architecture $Architecture

$packageDirectory = (Join-Path $output 'packages') + '/'
$pack = @("-p:StoreDotNetRuntimeDir=$runtime", "-p:BackendSourceDir=$backend", "-p:AppxPackageDir=$packageDirectory",
    '-p:StorePackage=true', '-p:GenerateAppxPackageOnBuild=true', '-p:AppxBundle=Never', '-p:UapAppxPackageBuildMode=SideloadOnly')
$winUiProject = Join-Path $repo 'GestureSign.WinUI\GestureSign.WinUI.csproj'
& dotnet publish $winUiProject @build @pack
if ($LASTEXITCODE -ne 0) { throw "Store package build failed ($LASTEXITCODE)." }

$packages = @(Get-ChildItem -LiteralPath $packageDirectory -Recurse -File -Filter 'GestureSign.WinUI_*.msix')
if ($packages.Count -ne 1) { throw "Expected one $Architecture application MSIX in $packageDirectory." }
$archive = [IO.Compression.ZipFile]::OpenRead($packages[0].FullName)
try {
    $required = @('GestureSignV2.WinUI.exe', 'Backend/GestureSignV2Daemon.exe', 'DotNet/dotnet.exe',
        "DotNet/host/fxr/$RuntimeVersion/hostfxr.dll",
        "DotNet/shared/Microsoft.NETCore.App/$RuntimeVersion/coreclr.dll",
        "DotNet/shared/Microsoft.WindowsDesktop.App/$RuntimeVersion/System.Windows.Forms.dll")
    foreach ($path in $required) {
        if (!$archive.GetEntry($path)) { throw "MSIX is missing $path." }
    }
}
finally {
    $archive.Dispose()
}
$packages[0]
