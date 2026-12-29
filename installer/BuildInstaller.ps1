[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$App,
    [Parameter(Mandatory)][ValidatePattern('^\d{1,5}\.\d{1,5}\.\d{1,5}$')][string]$Version,
    [Parameter(Mandatory)][string]$OutDir,
    [string]$Icon
)

$ErrorActionPreference = 'Stop'
foreach ($number in $Version.Split('.')) {
    if ([int]$number -gt 65535) { throw 'Version fields must be in the range 0..65535.' }
}
$App = (Get-Item -LiteralPath $App -ErrorAction Stop).FullName
if (-not (Test-Path -LiteralPath $App -PathType Leaf)) { throw "Missing application: $App" }
if ([Reflection.AssemblyName]::GetAssemblyName($App).Version.ToString(3) -cne $Version) { throw 'Application and installer versions differ.' }
if ($Icon) { $Icon = (Get-Item -LiteralPath $Icon -ErrorAction Stop).FullName }
$OutDir = [IO.Directory]::CreateDirectory($OutDir).FullName
$destination = Join-Path $OutDir 'VKB-Master-x64-setup.exe'
if ($destination -eq $App) { throw 'Installer path conflicts with application path.' }

function Find-NSISCompiler {
    $fromPath = Get-Command makensis.exe -CommandType Application -ErrorAction SilentlyContinue
    $candidates = @(
        $(if ($fromPath) { $fromPath[0].Source }),
        "$env:ProgramFiles\NSIS\makensis.exe",
        "${env:ProgramFiles(x86)}\NSIS\makensis.exe"
    )
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf)) {
            # /HDRINFO also identifies 3.x builds with a nonnumeric /VERSION.
            $info = & $candidate /HDRINFO 2>$null
            if ($LASTEXITCODE -eq 0 -and $info -match 'NSIS_PACKEDVERSION=0x03') { return $candidate }
        }
    }
}

$originalNSISDir = $env:NSISDIR
$scratch = $null
try {
    $compiler = Find-NSISCompiler
    if (-not $compiler) {
        # Official release asset of electron-userland/electron-builder-binaries.
        # Verify the entire archive before extracting any executable or plug-in.
        $uri = 'https://github.com/electron-userland/electron-builder-binaries/releases/download/nsis%402.0.4/nsis-bundle-3.13.tar.gz'
        $pin = 'C18E9AD9684CF4C5BBD7B768CBF1B056D40771D7BD9AE1B513346452DECF89D2'
        $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
        $leaf = 'TRudder-NSIS-' + [Guid]::NewGuid().ToString('N')
        $scratch = [IO.Directory]::CreateDirectory((Join-Path $tempRoot $leaf)).FullName
        $archive = Join-Path $scratch 'nsis-bundle.tar.gz'
        Invoke-WebRequest -UseBasicParsing -Uri $uri -OutFile $archive
        if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $pin) {
            throw 'Unexpected NSIS archive hash. Build stopped.'
        }
        & "$env:SystemRoot\System32\tar.exe" -xzf $archive -C $scratch nsis-bundle/windows
        if ($LASTEXITCODE -ne 0) { throw 'Unable to extract the NSIS compiler.' }
        $env:NSISDIR = Join-Path $scratch 'nsis-bundle\windows'
        $compiler = Join-Path $env:NSISDIR 'makensis.exe'
    }
    $options = @('/NOCONFIG','/V2','/WX','/INPUTCHARSET','UTF8',
                 "/DAPP_FILE=$App", "/DAPP_VERSION=$Version", "/DSETUP_FILE=$destination")
    if ($Icon) { $options += "/DAPP_ICON=$Icon" }
    & $compiler @options (Join-Path $PSScriptRoot 'installer.nsi')
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $destination -PathType Leaf)) {
        throw 'NSIS compilation failed.'
    }
    Write-Output $destination
}
finally {
    $env:NSISDIR = $originalNSISDir
    if ($scratch -and (Test-Path -LiteralPath $scratch)) {
        $resolved = (Resolve-Path -LiteralPath $scratch).ProviderPath
        if ($resolved -eq [IO.Path]::GetFullPath((Join-Path $tempRoot $leaf)) -and
            (Split-Path -Leaf $resolved) -match '^TRudder-NSIS-[a-f0-9]{32}$' -and
            -not ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
