param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [switch]$ShareHostAssemblies,
    [switch]$FormalRelease
)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot
$project=Join-Path $repo 'GestureSign.PieMenu/GestureSign.PieMenu.csproj'
$version=([xml](Get-Content -LiteralPath $project -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText.Trim()
$output=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $output | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem

. (Join-Path $PSScriptRoot 'Compress-HostAssemblies.ps1')

$artifacts = foreach($arch in @('x64','arm64')) {
    $platform = if($arch -eq 'arm64') { 'ARM64' } else { 'x64' }
    $payload=Join-Path $output "payload-$arch"
    $variant = if ($FormalRelease) { '' } elseif ($ShareHostAssemblies) { '-shared-preview' } else { '-preview' }
    $zip=Join-Path $output "GestureSign-PieMenu-${version}${variant}-win-$arch.zip"
    if ((Test-Path -LiteralPath $payload) -or (Test-Path -LiteralPath $zip)) {
        throw "Use a fresh output directory: $output"
    }
    $share = $ShareHostAssemblies.IsPresent.ToString().ToLowerInvariant()
    & dotnet publish $project -c Release -r "win-$arch" -p:Platform=$platform -p:PlatformTarget=$platform -p:ShareHostAssemblies=$share --self-contained false -o $payload | Out-Host
    if ($LASTEXITCODE) { throw "Pie Menu publish failed: $arch" }
    Get-ChildItem -LiteralPath $payload -File -Include '*.pdb','Microsoft.Web.WebView2.Core.xml' -Recurse | Remove-Item
    Copy-Item -LiteralPath "$repo/GestureSign.PieMenu/README.md","$repo/LICENSE" -Destination $payload
    foreach($name in @('GestureSignV2.PieMenu.exe','GestureSignV2.PieMenu.dll','App.xbf','GestureSignV2.PieMenu.pri','WindowsInput.dll','KandoWeb/renderer.js','KandoWeb/catalog.json','KandoWeb/locales/en/translation.json','KandoWeb/windows-key-codes.json','KandoWeb/native-icons.zip','EditorAssets/PieMenu.ico','EditorAssets/PieMenu.png','EditorAssets/editor-strings.json')) {
        if (!(Test-Path -LiteralPath (Join-Path $payload $name))) { throw "$arch package missing $name" }
    }
    $runtime = (Get-Content -LiteralPath (Join-Path $payload 'GestureSignV2.PieMenu.runtimeconfig.json') -Raw | ConvertFrom-Json).runtimeOptions
    $coreRuntime = @($runtime.framework) + @($runtime.frameworks) | Where-Object name -eq 'Microsoft.NETCore.App'
    if ($runtime.tfm -ne 'net11.0' -or !$coreRuntime -or ([version]$coreRuntime.version).Major -ne 11) {
        throw "$arch Pie Menu must use the shared .NET 11 runtime."
    }
    if ($ShareHostAssemblies) {
        # WinRT.Runtime is required by the module initializer before Main.
        Compress-ShareableAssemblies $payload 'GestureSignV2.PieMenu.deps.json' @(
            'Microsoft.Windows.SDK.NET.dll', 'Microsoft.WinUI.dll', 'GestureSign.Foundation.dll',
            'Microsoft.InteractiveExperiences.Projection.dll'
        )
    }
    $inventory = Get-ChildItem -LiteralPath $payload -Recurse -File -Force | ForEach-Object {
        $_.FullName.Substring($payload.Length + 1).Replace('\', '/')
    } | Sort-Object
    [IO.File]::WriteAllLines((Join-Path $payload 'payload-files.txt'), [string[]]$inventory)
    [IO.Compression.ZipFile]::CreateFromDirectory($payload,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
    (Get-FileHash -LiteralPath $zip).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($zip)
}
$artifacts | Set-Content -LiteralPath (Join-Path $output 'SHA256SUMS.txt') -Encoding ascii
$artifacts
