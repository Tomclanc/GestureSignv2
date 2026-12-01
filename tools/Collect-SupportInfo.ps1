[CmdletBinding()]
param([string]$OutputDirectory = [IO.Path]::GetTempPath())
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $OutputDirectory ('GestureSign-support-' + (Get-Date -Format 'yyyyMMdd-HHmmssfff') + '.zip')
$workingZip = $zip + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
$logRoot = Join-Path $env:LOCALAPPDATA 'GestureSign V2'
# Snapshot request is read-only: never sends RecoverInput or changes capture mode.
$requestUtc = [DateTimeOffset]::UtcNow
$healthStatus = 'Not acknowledged (older build, stopped daemon, or unresponsive input thread)'
try {
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $pipe = [IO.Pipes.NamedPipeClientStream]::new('.', "GestureSignDaemon-$sid", [IO.Pipes.PipeDirection]::Out)
    try { $pipe.Connect(1500); $pipe.WriteByte(15); $pipe.Flush() } finally { $pipe.Dispose() }
    for ($attempt=0; $attempt -lt 20; $attempt++) {
        Start-Sleep -Milliseconds 100
        try {
            $health = Get-Content (Join-Path $logRoot 'Input-health.json') -Raw -ErrorAction Stop | ConvertFrom-Json
            if ($health.Reason -eq 'SupportRequest' -and ([DateTimeOffset]$health.RecordedUtc) -ge $requestUtc) {
                $healthStatus = 'Acknowledged by input owner thread'; break
            }
        } catch { }
    }
} catch { $healthStatus = 'Snapshot request failed: ' + $_.Exception.Message }
$info = [ordered]@{
    InputHealthRequest = $healthStatus
    CollectedAt = (Get-Date).ToString('o')
    Windows = [Environment]::OSVersion.VersionString
    OSArchitecture = $env:PROCESSOR_ARCHITECTURE
    ShellArchitecture = $env:PROCESSOR_ARCHITEW6432
    PackageDirectory = $PSScriptRoot
    Processes = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -in @('GestureSignV2.WinUI','GestureSignV2Daemon','GestureSignV2.PieMenu','GestureSignV2.IntentDlc','GestureSignV2','GestureSign','GestureSign.WinUI') } | ForEach-Object {
        [ordered]@{ Id=$_.Id; Name=$_.ProcessName; Path=$_.Path }
    })
}
function Write-SupportEntry($archive, [string]$name, [string]$value) {
    $writer = [IO.StreamWriter]::new($archive.CreateEntry($name).Open())
    try { $writer.Write($value) } finally { $writer.Dispose() }
}

$null = [IO.Directory]::CreateDirectory($OutputDirectory)
try {
    $archive = [IO.Compression.ZipFile]::Open($workingZip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        Write-SupportEntry $archive 'Input-health-request.txt' $healthStatus
        Write-SupportEntry $archive 'Support-info.json' ($info | ConvertTo-Json -Depth 5)
        $buffer = [byte[]]::new(65536)
        foreach ($name in @('GestureSign.log','GestureSign.WinUI.log','Input-health.json')) {
            $path = Join-Path $logRoot $name
            if (!(Test-Path -LiteralPath $path -PathType Leaf)) { continue }
            try {
                $inputFile = [IO.File]::Open($path, [IO.FileMode]::Open, [IO.FileAccess]::Read,
                    ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
                try {
                    $remaining = [Math]::Min($inputFile.Length, 1MB)
                    $null = $inputFile.Seek(-$remaining, [IO.SeekOrigin]::End)
                    $outputFile = $archive.CreateEntry($name).Open()
                    try {
                        while ($remaining -gt 0) {
                            $count = $inputFile.Read($buffer, 0, [int][Math]::Min($buffer.Length, $remaining))
                            if ($count -eq 0) { break }
                            $outputFile.Write($buffer, 0, $count)
                            $remaining -= $count
                        }
                    } finally { $outputFile.Dispose() }
                } finally { $inputFile.Dispose() }
            } catch {
                Write-SupportEntry $archive ($name + '.error.txt') $_.Exception.Message
            }
        }
    } finally { $archive.Dispose() }
    [IO.File]::Move($workingZip, $zip)
} finally {
    if ([IO.File]::Exists($workingZip)) { [IO.File]::Delete($workingZip) }
}
if (!$PSBoundParameters.ContainsKey('OutputDirectory')) {
    $older = Get-ChildItem -LiteralPath $OutputDirectory -File -Filter 'GestureSign-support-*.zip' -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^GestureSign-support-\d{8}-\d{6}(?:\d{3})?\.zip$' -and $_.Name -ne [IO.Path]::GetFileName($zip) } |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -Skip 2
    foreach ($file in $older) {
        try { [IO.File]::Delete($file.FullName) }
        catch [IO.IOException] { }
        catch [UnauthorizedAccessException] { }
    }
}
Write-Output "Support package: $zip"
Write-Output 'Contains recent application logs and process/OS information, not gesture configuration files.'
