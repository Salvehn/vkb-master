param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$OutDir,
    [string]$ProtectedKeyFile
)
$ErrorActionPreference='Stop'
if ($Version -notmatch '^(0|[1-9][0-9]{0,4})(\.(0|[1-9][0-9]{0,4})){2}$') { throw 'Invalid version' }
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -cne "v$Version") {throw 'Tag and assembly versions differ'}
function Get-ReleaseMetadata([string]$Kind) {
    $fileName="VKB-Master-x64-$Kind.exe"
    $file=Get-Item -LiteralPath (Join-Path $OutDir $fileName)
    if ($file.Length -le 0 -or $file.Length -gt 256MB) {throw 'Invalid artifact size'}
    if ($Kind -eq 'portable' -and [Reflection.AssemblyName]::GetAssemblyName($file.FullName).Version.ToString(3) -ne $Version) {throw 'Invalid application version'}
    if ($Kind -eq 'setup' -and [Diagnostics.FileVersionInfo]::GetVersionInfo($file.FullName).FileVersion -cne $Version) {throw 'Invalid installer version'}
    return [ordered]@{
        name=$fileName
        url="https://github.com/Salvehn/vkb-master/releases/download/v$Version/$fileName"
        size=$file.Length
        sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}
$body=[ordered]@{schema=1;version=$Version;installer=(Get-ReleaseMetadata 'setup');portable=(Get-ReleaseMetadata 'portable')}
$payload=[Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $body -Depth 4 -Compress))
$signer=[Security.Cryptography.RSA]::Create()
$verify=[Security.Cryptography.RSA]::Create()
try {
    if($ProtectedKeyFile) {
        $raw=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($ProtectedKeyFile),$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
        $signer.FromXmlString([Text.Encoding]::UTF8.GetString($raw))
        [Array]::Clear($raw,0,$raw.Length)
    } elseif ($env:TRUDDER_SIGNING_KEY) {
        $signer.FromXmlString($env:TRUDDER_SIGNING_KEY.Trim())
    } else {throw 'Release signing key is not configured'}
    $verify.FromXmlString([IO.File]::ReadAllText("$PSScriptRoot\..\assets\updates.xml"))
    $sha=[Security.Cryptography.HashAlgorithmName]::SHA256
    $pad=[Security.Cryptography.RSASignaturePadding]::Pkcs1
    $signature=$signer.SignData($payload,$sha,$pad)
    if (!$verify.VerifyData($payload,$signature,$sha,$pad)) {throw 'Release key mismatch'}
    $manifest=[ordered]@{payload=[Convert]::ToBase64String($payload);signature=[Convert]::ToBase64String($signature)}
    [IO.File]::WriteAllText((Join-Path $OutDir 'trudder-update.json'),($manifest | ConvertTo-Json),[Text.UTF8Encoding]::new($false))
    Write-Output "Signed release manifest $Version"
} finally { $signer.Dispose();$verify.Dispose() }
