param([switch]$Tests,[switch]$Quick,[switch]$Package)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$net=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $net 'csc.exe'
$flags=@('/nologo','/platform:x64','/optimize+','/codepage:65001','/r:System.Web.Extensions.dll','/r:System.Xaml.dll','/r:System.Net.Http.dll')
foreach($assembly in @('PresentationCore','PresentationFramework','WindowsBase')){
    $flags+="/r:$net\WPF\$assembly.dll"
}
$driver="$root\vJoySetup_v2.2.2.0_Win10_Win11.exe"
if(!(Test-Path -LiteralPath $driver)){
    Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/BrunnerInnovation/vJoy/releases/download/v2.2.2.0/vJoySetup_v2.2.2.0_Win10_Win11.exe' -OutFile $driver
}
if((Get-FileHash $driver).Hash -ne 'EF569A3105CD301B89580F18F60C66B339E95296ACF2C0DFCAF4B4BBF8AB68FE'){throw 'Unexpected driver file'}
$flags+="/resource:$root\src\Theme.xaml,theme.xaml"
$flags+="/resource:$root\assets\updates.xml,updates.xml"
foreach($pedals in 'pedals','pedals5'){
    foreach($n in 0..32){
        $slot=$n.ToString('00')
        $poses=@(Get-ChildItem "$root\assets" -Filter "$pedals-$slot-*.png")
        if ($poses.Count -ne 1) {throw "Expected one pose for $pedals-$slot"}
        $flags+="/resource:$($poses[0].FullName),$pedals-$slot.png"
    }
}
foreach($family in 'pedals','pedals5','gladiator','gunfighter','stecs','gnx','sem','fsm'){
    foreach($suffix in '','_a','_b'){
        if($family -in 'pedals','pedals5' -and !$suffix){continue}
        $key=$family+$suffix
        $files=@(Get-ChildItem "$root\assets" -Filter "vkb-$key-*.png")
        if ($files.Count -ne 1) {throw "Expected one model render for $key"}
        $flags+="/resource:$($files[0].FullName),vkb-$key.png"
    }
}
$flags+="/resource:$driver,vjoy.exe"
$flags+="/resource:$root\vjoy-license.txt,vjoy-license.txt"
$src=(Get-ChildItem -LiteralPath "$root\src" -Filter '*.cs').FullName
if(!$Quick) {
    $icon= & "$root\Icon.ps1"
    & $compiler @flags /target:winexe "/win32icon:$icon" "/win32manifest:$root\src\manifest.xml" "/out:$root\TRudderControl.exe" @src
    if($LASTEXITCODE){throw 'Compilation failed'}
}
if($Tests){
    if(!(Test-Path -LiteralPath "$root\work")) { New-Item -ItemType Directory -Path "$root\work" | Out-Null }
    $testFiles=(Get-ChildItem -LiteralPath "$root\tests" -Filter '*.cs').FullName
    & $compiler @flags /target:exe /main:Rudder.Check "/out:$root\Check.exe" @src @testFiles
    if($LASTEXITCODE){throw 'Test compilation failed'}
    Push-Location "$root\work"
    try { & "$root\Check.exe"; if($LASTEXITCODE){throw 'Tests failed'} } finally {Pop-Location}
}
if($Package){
    if($Quick){throw 'Use -Package without -Quick'}
    $version=[Reflection.AssemblyName]::GetAssemblyName("$root\TRudderControl.exe").Version.ToString(3)
    $dist=[IO.Directory]::CreateDirectory("$root\dist").FullName
    Copy-Item -LiteralPath "$root\TRudderControl.exe" -Destination "$dist\VKB-Master-x64-portable.exe" -Force
    & "$root\installer\BuildInstaller.ps1" -App "$root\TRudderControl.exe" -Version $version -OutDir $dist -Icon $icon
}
