$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Get-ChildItem -LiteralPath 'C:\Program Files (x86)\Microsoft Visual Studio' -Filter cl.exe -Recurse | Where-Object FullName -like '*\Hostx64\x64\cl.exe' | Select-Object -First 1
    & $compiler.FullName /nologo /LD /GS- Fixture.c /link /NOENTRY /NODEFAULTLIB /out:vJoyInterface.dll
    if ($LASTEXITCODE -ne 0) { throw 'Fixture compile error' }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /out:TestOutput.exe ..\src\Language.cs ..\src\VirtualOutput.cs Tests.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test compile error' }
    & .\TestOutput.exe
    if ($LASTEXITCODE -ne 0) { throw 'Test failure' }
} finally {
    Pop-Location
}
