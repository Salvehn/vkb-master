param([switch]$Live,[string]$Directory)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /platform:x64 /codepage:65001 "/r:$root\TRudderControl.exe" "/out:$root\ReleaseProbe.exe" "$PSScriptRoot\ReleaseProbe.cs"
if ($LASTEXITCODE) {throw 'Failed to build release checker'}
if ($Live) {
    if (!$Directory) { $Directory=Join-Path $root ('work\live-'+[guid]::NewGuid().ToString('N')) }
    & "$root\ReleaseProbe.exe" --live $Directory
} else {
    if (!$Directory) {$Directory=Join-Path $root 'dist'}
    & "$root\ReleaseProbe.exe" $Directory
}
if ($LASTEXITCODE) { throw 'Release verification failed' }
