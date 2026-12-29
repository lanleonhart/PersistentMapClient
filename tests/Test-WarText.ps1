# Run after building the solution in Release. All dependencies come from that build.
$ErrorActionPreference = 'Stop'
$bin = (Resolve-Path (Join-Path $PSScriptRoot '..\GNWarsClient\PersistentMapClient\bin\Release')).Path
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$runner = Join-Path $bin 'WarTextTests.exe'
& $compiler /nologo /codepage:65001 /warnaserror+ "/out:$runner" `
    "/r:$bin\Assembly-CSharp.dll" "/r:$bin\UnityEngine.CoreModule.dll" `
    "/r:$bin\PersistentMapAPI.dll" "/r:$bin\PersistentMapClient.dll" "$PSScriptRoot\WarTextTests.cs"
if ($LASTEXITCODE) { throw 'Failed to compile the war text tests.' }
& $runner
if ($LASTEXITCODE) { throw 'War text tests failed.' }
