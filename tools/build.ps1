# build.ps1: compiles every file in src\ plus project\AssemblyInfo.cs into the mod's DLL.
#
#   .\tools\build.ps1 -Game "C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2"
#
# -Game     the Slay the Spire 2 folder (the one with SlayTheSpire2.exe in it). Version 0.72.35 builds against game v0.115.0.
# -BaseLib  BaseLib.dll. Left out: looked for in the game's mods folder, then in the Steam Workshop folder.
#           A DLL needs at least the BaseLib version it was built with, so build with the oldest one you want to support (3.4.9).
# -Csc      the C# compiler, csc.exe. Left out: the one in Visual Studio or its Build Tools (2022 or newer).
#
# Writes build\Vegeta.dll and build\errors.txt. The assembly is named VegetaMod; the game loads it as Vegeta.dll.
param([Parameter(Mandatory = $true)][string]$Game, [string]$BaseLib = '', [string]$Csc = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root 'build'

$data = Join-Path $Game 'data_sts2_windows_x86_64'
if (-not (Test-Path (Join-Path $data 'sts2.dll'))) { throw "sts2.dll was not found in $data. Is -Game the Slay the Spire 2 folder?" }

if (-not $BaseLib) {
  $BaseLib = @((Join-Path $Game 'mods\BaseLib\BaseLib.dll'), (Join-Path $Game '..\..\workshop\content\2868840\3737335127\BaseLib.dll')) |
    Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $BaseLib -or -not (Test-Path $BaseLib)) { throw 'BaseLib.dll was not found. Install BaseLib, or give its path with -BaseLib.' }

if (-not $Csc) {
  $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
  if (Test-Path $vswhere) { $Csc = & $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1 }
}
if (-not $Csc -or -not (Test-Path $Csc)) { throw 'csc.exe was not found. Install the Visual Studio Build Tools, or give its path with -Csc.' }

[void][IO.Directory]::CreateDirectory($build)
# every managed library the game ships (its .NET runtime included), without the native ones the compiler cannot read
$refs = @(Get-ChildItem $data -Filter *.dll |
  Where-Object { $_.Name -notmatch '^(fmod|libGodot|libsentry|libspine|D3D|dxil|crashpad|mono|openxr|steam_api|sentry)' -and $_.Length -gt 0 } |
  ForEach-Object { $_.FullName }) + (Resolve-Path $BaseLib).Path
$sources = @(Join-Path $root 'project\AssemblyInfo.cs') + @(Get-ChildItem (Join-Path $root 'src') -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
$out = Join-Path $build 'VegetaMod.dll'
$lines = @('/nologo', '/noconfig', '/nostdlib+', '/target:library', '/langversion:latest', '/nullable:disable', '/unsafe+', '/optimize+',
  '/deterministic+', '/debug:portable', "`"/pathmap:$root=VegetaMod`"", '/nowarn:CS1701,CS1702,CS0162,CS0168,CS0219,CS0414,CS0649,CS0169,CS8632',
  "/out:`"$out`"") + ($refs | ForEach-Object { "/r:`"$_`"" }) + ($sources | ForEach-Object { "`"$_`"" })
$rsp = Join-Path $build 'csc.rsp'

$ErrorActionPreference = 'Continue'   # the compiler's messages are read below, they must not stop the script
[IO.File]::WriteAllLines($rsp, [string[]]$lines)
$log = @(& $Csc "@$rsp" 2>&1 | ForEach-Object { "$_" })
# a native DLL that slipped through: leave it out and try once more
$native = @($log | Select-String -Pattern "error CS0009: Metadata file '([^']+)'" | ForEach-Object { $_.Matches[0].Groups[1].Value })
if ($native.Count) {
  [IO.File]::WriteAllLines($rsp, [string[]]@($lines | Where-Object { $l = $_; -not ($native | Where-Object { $l -like "*$_*" }) }))
  $log = @(& $Csc "@$rsp" 2>&1 | ForEach-Object { "$_" })
}
$failed = $LASTEXITCODE -ne 0
$ErrorActionPreference = 'Stop'

[IO.File]::WriteAllLines((Join-Path $build 'errors.txt'), [string[]]$log)
$errors = @($log | Where-Object { $_ -match 'error CS' })
if ($failed) { $errors | Select-Object -First 20; throw "The build failed with $($errors.Count) error(s). All messages are in build\errors.txt." }
Copy-Item $out (Join-Path $build 'Vegeta.dll') -Force
"Built build\Vegeta.dll with 0 errors, using $BaseLib"
