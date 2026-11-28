# Local x64 test build. Output: artifacts\x64-test (GUI + ImageMap-cmd)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root "src\ImageMap.WinForms\ImageMap.WinForms.csproj"
$cli = Join-Path $root "src\ImageMap.Cli\ImageMap.Cli.csproj"
$out = Join-Path $root "src\ImageMap.WinForms\bin\x64\Release\net472"
$cliOut = Join-Path $root "src\ImageMap.Cli\bin\x64\Release\net472"
$dest = Join-Path $root "artifacts\x64-test"

dotnet build $proj -c Release -p:Platform=x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet build $cli -c Release -p:Platform=x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item (Join-Path $out "*") $dest -Recurse -Force
Copy-Item (Join-Path $cliOut "ImageMap-cmd.exe") $dest -Force
Get-ChildItem $cliOut -File | Where-Object { $_.Extension -in ".pdb", ".config" -and $_.Name -like "ImageMap-cmd*" } |
    Copy-Item -Destination $dest -Force
Write-Host "Built: $(Join-Path $dest 'ImageMap.exe')"
Write-Host "Built: $(Join-Path $dest 'ImageMap-cmd.exe')"
Write-Host "Crash log will be written next to the exe as crash.log"
